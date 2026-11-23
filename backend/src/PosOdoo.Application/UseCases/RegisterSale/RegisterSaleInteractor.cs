using System.Text.Json;
using PosOdoo.Application.Discounts;
using PosOdoo.Application.Idempotency;

namespace PosOdoo.Application.UseCases.RegisterSale;

/// <summary>
/// Caso de uso central: confirmar una venta y registrarla con su pago en Odoo
/// (RF-09 a RF-12, RF-15 a RF-17, RN-01 a RN-08), a nombre del cajero autenticado
/// y del cliente (Consumidor Final o identificado con cédula, RUC o pasaporte).
/// </summary>
internal class RegisterSaleInteractor(
    IPosErpGateway gateway,
    IIdempotencyStore idempotencyStore,
    DiscountPolicyCatalog discountCatalog,
    RegisterSaleValidator validator,
    ICurrentUser currentUser,
    IRegisterSaleOutputPort outputPort) : IRegisterSaleInputPort
{
    public async Task Handle(RegisterSaleDto dto, string? idempotencyKey, CancellationToken ct = default)
    {
        // 1. Validaciones que no necesitan al ERP (RN-01, RN-02, formato de la identificación).
        string key = ValidateKey(idempotencyKey);
        var errors = validator.Validate(dto);
        if (errors.Count > 0) throw new ValidationException(errors);

        string fingerprint = Fingerprint(dto, currentUser.UserId);

        // 2. Exclusión mutua por clave: dos clics simultáneos no generan dos ventas (RN-08).
        await using var _ = await idempotencyStore.Lock(key, ct);

        var entry = await idempotencyStore.Get(key, ct);
        if (entry is not null && entry.RequestFingerprint != fingerprint)
            throw new IdempotencyConflictException(key);

        if (entry is { Status: IdempotencyStatus.Completed, Result: not null })
        {
            await outputPort.Handle(entry.Result with { Replayed = true });
            return;
        }

        // 3. ¿Ya existe en Odoo? Cubre un intento anterior incierto o un reinicio de la API.
        var existing = await FindExisting(key, ct);
        if (existing is not null)
        {
            var replay = ToResult(key, existing, discountCode: "", replayed: true);
            await idempotencyStore.Save(new(key, fingerprint, IdempotencyStatus.Completed, replay), ct);
            await outputPort.Handle(replay);
            return;
        }

        // 4. Comprobar contra el ERP: sesión, método de pago y productos.
        var session = await gateway.GetActiveSession(ct);
        if (session is null || !session.IsOpened)
            throw new PosSessionUnavailableException(
                "No hay una sesión de punto de venta abierta en Odoo. La venta no se envió.");

        var paymentMethod = session.PaymentMethods.FirstOrDefault(m => m.Id == dto.PaymentMethodId);
        if (paymentMethod is null || !paymentMethod.IsSupported)
            throw new ValidationException(nameof(dto.PaymentMethodId),
                "El método de pago no está configurado para esta caja o no está permitido.");

        var sale = await BuildSale(key, dto, paymentMethod, ct);

        // 5. Cliente: Consumidor Final o el cliente identificado (se crea en Odoo si no existe).
        var customer = await ResolveCustomer(dto.Customer, ct);
        sale.AssignCustomer(customer.PartnerId, customer.Name);
        sale.Confirm();

        // 6. Enviar a Odoo y verificar la respuesta. Nunca se informa éxito sin confirmación (RN-07).
        await idempotencyStore.Save(new(key, fingerprint, IdempotencyStatus.InProgress), ct);
        ErpSaleRecord record;
        try
        {
            record = await gateway.RegisterSale(new SaleRegistration(sale, session.Id, paymentMethod.Id), ct);
        }
        catch (ErpUnavailableException ex) when (ex.RequestMayHaveBeenProcessed)
        {
            sale.MarkUncertain();
            await idempotencyStore.Save(new(key, fingerprint, IdempotencyStatus.Uncertain), ct);
            throw new SaleResultUncertainException(key);
        }
        catch (ErpUnavailableException)
        {
            // La petición no salió: es seguro reintentar desde cero.
            await idempotencyStore.Remove(key, ct);
            throw;
        }
        catch (ErpRejectedException)
        {
            // Odoo rechazó y revirtió la transacción: no se creó la venta.
            await idempotencyStore.Remove(key, ct);
            throw;
        }

        if (!record.IsPaid)
        {
            await idempotencyStore.Save(new(key, fingerprint, IdempotencyStatus.Uncertain), ct);
            throw new SaleNotConfirmedException(
                $"Odoo registró la orden {record.Name} pero no la confirmó como pagada (estado: {record.State}).",
                record.Id);
        }

        if (!Money.AreEqual(record.AmountTotal, sale.Total))
        {
            await idempotencyStore.Save(new(key, fingerprint, IdempotencyStatus.Uncertain), ct);
            throw new SaleNotConfirmedException(
                $"El total registrado por Odoo (${record.AmountTotal:N2}) no coincide con el calculado " +
                $"(${sale.Total:N2}). Revise la orden {record.Name}.", record.Id);
        }

        sale.MarkRegistered(record.Id, record.Name);
        var result = ToResult(key, record, sale.DiscountCode, replayed: false);
        await idempotencyStore.Save(new(key, fingerprint, IdempotencyStatus.Completed, result), ct);
        await outputPort.Handle(result);
    }

    async Task<SaleAggregate> BuildSale(string key, RegisterSaleDto dto, PaymentMethodInfo paymentMethod, CancellationToken ct)
    {
        var lines = dto.Lines!;
        var products = (await gateway.GetProductsByIds(lines.Select(l => l.ProductId).Distinct(), ct))
            .ToDictionary(p => p.Id);

        List<ValidationError> errors = [];
        Dictionary<int, decimal> requested = [];
        var sale = new SaleAggregate(key);
        sale.AssignCashier(currentUser.UserId);

        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (!products.TryGetValue(line.ProductId, out var product))
            {
                errors.Add(new($"Lines[{i}].ProductId", $"El producto {line.ProductId} no existe en Odoo."));
                continue;
            }

            // RN-03: el precio lo decide Odoo; si el operador vio otro precio, se avisa.
            if (line.UnitPrice is decimal shown && !Money.AreEqual(shown, product.UnitPrice))
            {
                errors.Add(new($"Lines[{i}].UnitPrice",
                    $"El precio de \"{product.Name}\" cambió a ${product.UnitPrice:N2}. Actualice el carrito."));
                continue;
            }

            // Stock: no se vende más de lo que hay en Odoo (suma las líneas repetidas del mismo producto).
            requested[product.Id] = requested.GetValueOrDefault(product.Id) + line.Quantity;
            if (product.SellableStock is decimal stock && requested[product.Id] > stock)
            {
                errors.Add(new($"Lines[{i}].Quantity", stock <= 0
                    ? $"\"{product.Name}\" no tiene stock disponible."
                    : $"Stock insuficiente de \"{product.Name}\": hay {stock:N0} unidad(es) y se piden {requested[product.Id]}."));
                continue;
            }

            try { sale.AddLine(product, line.Quantity); }
            catch (DomainException ex) { errors.Add(new($"Lines[{i}].{ex.PropertyName}", ex.Message)); }
        }

        // P04: si algo falla aquí, la venta nunca se envía a Odoo.
        if (errors.Count > 0) throw new ValidationException(errors);

        var policy = discountCatalog.Find(dto.DiscountCode)
            ?? throw new ValidationException(nameof(dto.DiscountCode),
                $"El descuento \"{dto.DiscountCode}\" no existe o no está autorizado.");

        try
        {
            sale.ApplyDiscount(policy.Code, policy.Evaluate(sale));
            // El pago se calcula sobre el total final, ya con descuento.
            var kind = paymentMethod.Type == "cash" ? PaymentKind.Cash : PaymentKind.Exact;
            sale.SetPayment(kind, kind == PaymentKind.Cash ? dto.CashReceived : null);
        }
        catch (DomainException ex)
        {
            throw new ValidationException(ex.PropertyName == nameof(SalePayment.AmountReceived)
                ? nameof(dto.CashReceived) : ex.PropertyName, ex.Message);
        }
        return sale;
    }

    async Task<ErpCustomer> ResolveCustomer(SaleCustomerDto? data, CancellationToken ct)
    {
        if (data is null || string.IsNullOrWhiteSpace(data.Identification))
            return await gateway.GetFinalConsumer(ct);

        var identification = RegisterSaleValidator.ParseIdentification(data)!;
        if (identification.Number == CustomerIdentification.FinalConsumerNumber)
            return await gateway.GetFinalConsumer(ct);

        var found = await gateway.FindCustomer(identification.Number, ct);
        if (found is not null) return found;

        string name = (data.Name ?? "").Trim();
        if (name.Length < 3)
            throw new ValidationException("Customer.Name",
                "El cliente no está registrado: ingrese su nombre completo (al menos 3 caracteres).");

        return await gateway.CreateCustomer(new NewCustomer(identification, name, data.Email?.Trim()), ct);
    }

    async Task<ErpSaleRecord?> FindExisting(string key, CancellationToken ct)
    {
        try
        {
            return await gateway.FindSaleByKey(key, ct);
        }
        catch (ErpUnavailableException ex)
        {
            // Todavía no se ha enviado nada: es un fallo limpio.
            throw new ErpUnavailableException(ex.Message, requestMayHaveBeenProcessed: false, ex);
        }
    }

    static string ValidateKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key) || !Guid.TryParse(key, out var guid))
            throw new ValidationException("Idempotency-Key",
                "Falta el encabezado Idempotency-Key o no es un identificador (UUID) válido.");
        return guid.ToString("D");
    }

    static string Fingerprint(RegisterSaleDto dto, int cashierUserId) => JsonSerializer.Serialize(new
    {
        Lines = dto.Lines?.OrderBy(l => l.ProductId).Select(l => new { l.ProductId, l.Quantity }),
        dto.PaymentMethodId,
        Discount = (dto.DiscountCode ?? "").Trim().ToUpperInvariant(),
        dto.CashReceived,
        Customer = (dto.Customer?.Identification ?? "").Trim().ToUpperInvariant(),
        Cashier = cashierUserId
    });

    static RegisterSaleResultDto ToResult(string key, ErpSaleRecord record, string discountCode, bool replayed) =>
        new(key, record.Id, record.Name, record.Reference, record.State,
            record.AmountTotal - record.AmountTax, record.AmountTax, record.AmountTotal,
            record.AmountPaid + record.AmountReturn, record.AmountReturn,
            record.CashierName, record.CustomerName, discountCode, replayed);
}
