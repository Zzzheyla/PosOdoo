using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PosOdoo.Application.Gateways;
using PosOdoo.Domain.Customers;
using PosOdoo.Domain.Products;

namespace PosOdoo.Infrastructure.Odoo;

/// <summary>
/// Adaptador (Gateway) entre el contrato IPosErpGateway y el POS de Odoo 20 Community.
/// Mecanismo validado: pos.order/sync_from_ui por JSON-2 (ver docs/evidencias/bloque-b).
/// </summary>
public class OdooPosGateway(OdooJson2Client client, IOptions<OdooOptions> options) : IPosErpGateway
{
    static readonly string[] ProductFields =
        ["id", "name", "default_code", "barcode", "lst_price", "taxes_id", "available_in_pos", "sale_ok", "qty_available", "is_storable"];

    static readonly string[] OrderFields =
        ["id", "name", "pos_reference", "uuid", "state", "date_order", "amount_tax", "amount_total", "amount_paid",
         "amount_return", "session_id", "user_id", "partner_id", "config_id", "account_move"];

    static readonly string[] PartnerFields = ["id", "name", "vat", "email"];

    /// <summary>Con 3 o más caracteres se usa el índice trigram de Odoo sobre el nombre; con menos, solo código exacto.</summary>
    public const int MinTextForPartialSearch = 3;

    public async Task<IReadOnlyList<CatalogProduct>> SearchProducts(ProductQuery query, int limit, CancellationToken ct = default)
    {
        List<object> filters = [new object[] { "available_in_pos", "=", true }, new object[] { "sale_ok", "=", true }];
        if (query.CategoryId is int categoryId)
            filters.Add(new object[] { "pos_categ_ids", "in", new[] { categoryId } });

        // Cada campo es un filtro aparte y se combinan con "Y". Con 3 o más caracteres el nombre (ignorando tildes) y el
        // código buscan coincidencias parciales (índice trigram); con menos, por prefijo. El código de barras es por prefijo.
        if (query.Name is string name)
            filters.AddRange(name.Length >= MinTextForPartialSearch
                ? AccentVariants.NameDomain(name)
                : [new object[] { "name", "=ilike", Prefix(name) }]);
        if (query.Code is string code)
            filters.Add(code.Length >= MinTextForPartialSearch
                ? new object[] { "default_code", "ilike", code }
                : new object[] { "default_code", "=ilike", Prefix(code) });
        if (query.Barcode is string barcode)
            filters.Add(new object[] { "barcode", "=ilike", Prefix(barcode) });

        // Ordenar por código usa el índice de Odoo: ordenar un millón de nombres tarda segundos.
        return await ReadProducts(filters, limit, ct, order: "default_code asc, id asc");
    }

    /// <summary>Patrón "empieza por" para =ilike, escapando los comodines de SQL.</summary>
    static string Prefix(string text) => text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

    public async Task<IReadOnlyList<PosCategoryInfo>> GetPosCategories(CancellationToken ct = default)
    {
        var rows = await client.Call("pos.category", "search_read", new
        {
            domain = Array.Empty<object>(),
            fields = new[] { "id", "name" },
            order = "sequence asc, name asc"
        }, ct);
        return rows.EnumerateArray().Select(r => new PosCategoryInfo(r.GetInt("id"), r.GetText("name") ?? "")).ToList();
    }

    public async Task<IReadOnlyList<ProductStock>> GetProductStock(IEnumerable<int> ids, CancellationToken ct = default)
    {
        var rows = await client.Call("product.product", "read", new
        {
            ids = ids.ToArray(),
            fields = new[] { "id", "qty_available", "is_storable" }
        }, ct);
        return rows.EnumerateArray()
            .Select(r => new ProductStock(r.GetInt("id"), r.GetBool("is_storable"), r.GetNullableDecimal("qty_available") ?? 0m))
            .ToList();
    }

    public async Task<IReadOnlyList<CatalogProduct>> GetProductsByIds(IEnumerable<int> ids, CancellationToken ct = default)
    {
        // Sin filtrar por available_in_pos: así el caso de uso puede decir POR QUÉ no se vende (P04).
        object[] domain = [new object[] { "id", "in", ids.ToArray() }];
        return await ReadProducts(domain, limit: 0, ct);
    }

    async Task<IReadOnlyList<CatalogProduct>> ReadProducts(IEnumerable<object> domain, int limit, CancellationToken ct,
        string order = "name asc")
    {
        var args = new Dictionary<string, object> { ["domain"] = domain, ["fields"] = ProductFields, ["order"] = order };
        if (limit > 0) args["limit"] = limit;

        var rows = (await client.Call("product.product", "search_read", args, ct)).EnumerateArray().ToList();
        var taxRates = await GetTaxRates(rows.SelectMany(r => r.GetIds("taxes_id")).Distinct().ToArray(), ct);

        return rows.Select(r =>
        {
            var taxIds = r.GetIds("taxes_id");
            return new CatalogProduct(
                r.GetInt("id"),
                r.GetText("name") ?? "",
                r.GetText("default_code"),
                r.GetText("barcode"),
                r.GetDecimal("lst_price"),
                taxIds,
                taxIds.Sum(id => taxRates.GetValueOrDefault(id)),
                r.GetBool("available_in_pos"),
                r.GetBool("sale_ok"),
                r.GetNullableDecimal("qty_available"),
                r.GetBool("is_storable"));
        }).ToList();
    }

    /// <summary>Porcentaje de cada impuesto. Solo se suman impuestos porcentuales no incluidos en el precio,
    /// que es la configuración verificada (IVA 15 % (411, B)).</summary>
    async Task<Dictionary<int, decimal>> GetTaxRates(int[] taxIds, CancellationToken ct)
    {
        if (taxIds.Length == 0) return [];
        var rows = await client.Call("account.tax", "search_read", new
        {
            domain = new object[] { new object[] { "id", "in", taxIds } },
            fields = new[] { "id", "amount", "amount_type", "price_include" }
        }, ct);

        return rows.EnumerateArray()
            .Where(t => t.GetText("amount_type") == "percent" && !t.GetBool("price_include"))
            .ToDictionary(t => t.GetInt("id"), t => t.GetDecimal("amount"));
    }

    /// <summary>Caja asignada al usuario: el administrador lo agrega en "Cajeros asignados" de la caja (campo x_cajero_ids).</summary>
    public async Task<CashRegisterInfo?> GetCashRegister(int userId, CancellationToken ct = default)
    {
        var rows = await client.Call("pos.config", "search_read", new
        {
            domain = new object[] { new object[] { "x_cajero_ids", "in", new[] { userId } } },
            fields = new[] { "id", "name" },
            order = "id",
            limit = 1
        }, ct);
        var row = rows.EnumerateArray().FirstOrDefault();
        return row.ValueKind == JsonValueKind.Object ? new CashRegisterInfo(row.GetInt("id"), row.GetText("name") ?? "") : null;
    }

    public async Task<PosSessionInfo?> GetActiveSession(int configId, CancellationToken ct = default)
    {
        var sessions = await client.Call("pos.session", "search_read", new
        {
            domain = new object[] { new object[] { "state", "=", "opened" }, new object[] { "config_id", "=", configId } },
            fields = new[] { "id", "name", "state", "config_id" },
            limit = 1
        }, ct);

        var session = sessions.EnumerateArray().FirstOrDefault();
        if (session.ValueKind != JsonValueKind.Object) return null;

        var config = (await client.Call("pos.config", "search_read", new
        {
            domain = new object[] { new object[] { "id", "=", configId } },
            fields = new[] { "id", "name", "payment_method_ids" }
        }, ct)).EnumerateArray().First();

        var methods = await client.Call("pos.payment.method", "search_read", new
        {
            domain = new object[] { new object[] { "id", "in", config.GetIds("payment_method_ids").ToArray() } },
            fields = new[] { "id", "name", "type" }
        }, ct);

        return new PosSessionInfo(
            session.GetInt("id"),
            session.GetText("name") ?? "",
            session.GetText("state") ?? "",
            configId,
            config.GetText("name") ?? "",
            methods.EnumerateArray()
                .Select(m => new PaymentMethodInfo(m.GetInt("id"), m.GetText("name") ?? "", m.GetText("type") ?? ""))
                .ToList());
    }

    public async Task<ErpSaleRecord?> FindSaleByKey(string idempotencyKey, CancellationToken ct = default)
    {
        var rows = await client.Call("pos.order", "search_read", new
        {
            domain = new object[] { new object[] { "uuid", "=", idempotencyKey } },
            fields = OrderFields,
            limit = 1
        }, ct);
        var row = rows.EnumerateArray().FirstOrDefault();
        return row.ValueKind == JsonValueKind.Object ? MapOrder(row) : null;
    }

    public async Task<ErpSaleRecord> RegisterSale(SaleRegistration registration, CancellationToken ct = default)
    {
        var sale = registration.Sale;
        var order = new Dictionary<string, object>
        {
            // El uuid de Odoo es la clave de idempotencia: Odoo ignora un segundo envío con el mismo uuid.
            ["uuid"] = sale.IdempotencyKey,
            ["session_id"] = registration.SessionId,
            // Cajero y cliente: la venta queda en Odoo a nombre de quien la hizo y de quien compró.
            ["user_id"] = sale.CashierUserId!.Value,
            ["partner_id"] = sale.CustomerPartnerId!.Value,
            ["state"] = "paid",
            ["lines"] = sale.Lines.Select(l => new object[]
            {
                0, 0, new Dictionary<string, object>
                {
                    ["uuid"] = Guid.NewGuid().ToString(),
                    ["product_id"] = l.ProductId,
                    ["qty"] = l.Quantity,
                    ["price_unit"] = l.UnitPrice,
                    ["discount"] = l.DiscountPercent,
                    ["price_subtotal"] = l.Subtotal,
                    ["price_subtotal_incl"] = l.Total,
                    ["tax_ids"] = new object[] { new object[] { 6, 0, l.TaxIds.ToArray() } }
                }
            }).ToArray(),
            ["payment_ids"] = new object[]
            {
                new object[] { 0, 0, new Dictionary<string, object>
                {
                    ["uuid"] = Guid.NewGuid().ToString(),
                    ["payment_method_id"] = registration.PaymentMethodId,
                    // En efectivo se registra lo que entregó el cliente...
                    ["amount"] = sale.Payment!.AmountReceived
                } }
            },
            ["amount_tax"] = sale.Tax,
            ["amount_total"] = sale.Total,
            ["amount_paid"] = sale.Payment.AmountReceived,
            // ...y el cambio va NEGATIVO: Odoo crea la línea de vuelto (is_change) y la orden queda pagada
            // por el total. Mismo criterio que el POS web de Odoo 20 (verificado en docs/evidencias).
            ["amount_return"] = -sale.Payment.Change
        };

        await client.Call("pos.order", "sync_from_ui", new { orders = new[] { order } }, ct);

        // Verificación: se lee la orden real en Odoo en lugar de confiar en la respuesta de sincronización (RF-12).
        ErpSaleRecord? saved;
        try
        {
            saved = await FindSaleByKey(sale.IdempotencyKey, ct);
        }
        catch (ErpRejectedException ex)
        {
            throw new ErpUnavailableException("No se pudo verificar la venta en Odoo.", requestMayHaveBeenProcessed: true, ex);
        }
        return saved ?? throw new ErpUnavailableException(
            "Odoo aceptó la petición pero la venta no aparece registrada.", requestMayHaveBeenProcessed: true);
    }

    /// <summary>Guarda la venta como orden en borrador (sin pago). Odoo la reconoce luego por su uuid.</summary>
    public async Task<ErpSaleRecord> SavePendingSale(PendingSaleRegistration registration, CancellationToken ct = default)
    {
        var sale = registration.Sale;
        var order = new Dictionary<string, object>
        {
            ["uuid"] = registration.Uuid,
            ["session_id"] = registration.SessionId,
            ["user_id"] = sale.CashierUserId!.Value,
            ["partner_id"] = sale.CustomerPartnerId!.Value,
            ["state"] = "draft",
            ["lines"] = sale.Lines.Select(l => new object[]
            {
                0, 0, new Dictionary<string, object>
                {
                    ["uuid"] = Guid.NewGuid().ToString(),
                    ["product_id"] = l.ProductId,
                    ["qty"] = l.Quantity,
                    ["price_unit"] = l.UnitPrice,
                    ["discount"] = l.DiscountPercent,
                    ["price_subtotal"] = l.Subtotal,
                    ["price_subtotal_incl"] = l.Total,
                    ["tax_ids"] = new object[] { new object[] { 6, 0, l.TaxIds.ToArray() } }
                }
            }).ToArray(),
            ["amount_tax"] = sale.Tax,
            ["amount_total"] = sale.Total,
            ["amount_paid"] = 0m,
            ["amount_return"] = 0m
        };
        await client.Call("pos.order", "sync_from_ui", new { orders = new[] { order } }, ct);
        return await FindSaleByKey(registration.Uuid, ct)
            ?? throw new ErpRejectedException("Odoo aceptó la petición pero la venta pendiente no aparece registrada.");
    }

    /// <summary>Cobra la orden en borrador: se vuelve a sincronizar con el mismo uuid, ahora con su pago (así lo hace el POS de Odoo).</summary>
    public async Task<ErpSaleRecord> PayPendingSale(PendingSalePayment payment, CancellationToken ct = default)
    {
        var order = new Dictionary<string, object>
        {
            ["uuid"] = payment.Uuid,
            ["session_id"] = payment.SessionId,
            ["state"] = "paid",
            // Las líneas ya están en la orden en borrador; Odoo igual espera la clave (vacía = no se tocan).
            ["lines"] = Array.Empty<object>(),
            ["payment_ids"] = new object[]
            {
                new object[] { 0, 0, new Dictionary<string, object>
                {
                    ["uuid"] = Guid.NewGuid().ToString(),
                    ["payment_method_id"] = payment.PaymentMethodId,
                    ["amount"] = payment.AmountReceived
                } }
            },
            ["amount_tax"] = payment.Tax,
            ["amount_total"] = payment.Total,
            ["amount_paid"] = payment.AmountReceived,
            ["amount_return"] = -payment.Change
        };
        await client.Call("pos.order", "sync_from_ui", new { orders = new[] { order } }, ct);
        return await FindSaleByKey(payment.Uuid, ct)
            ?? throw new ErpRejectedException("Odoo aceptó el cobro pero la venta no aparece registrada.");
    }

    /// <summary>Cancela una orden en borrador. Odoo no permite cancelar una ya pagada (devuelve error).</summary>
    static readonly string[] InvoiceFields = ["name", "state", "payment_state"];

    public async Task<ErpInvoice?> GetInvoice(int orderId, CancellationToken ct = default)
    {
        var rows = await client.Call("pos.order", "read", new { ids = new[] { orderId }, fields = new[] { "account_move", "session_id" } }, ct);
        var order = rows.EnumerateArray().FirstOrDefault();
        int moveId = order.GetMany2One("account_move").Id;
        if (moveId <= 0) return null;
        // Odoo no deja restablecer a borrador una factura del POS mientras la sesión de su caja siga abierta.
        var sessions = await client.Call("pos.session", "read", new { ids = new[] { order.GetMany2One("session_id").Id }, fields = new[] { "state" } }, ct);
        bool closed = sessions.EnumerateArray().FirstOrDefault().GetText("state") == "closed";
        return (await ReadInvoice(moveId, ct)) with { SessionClosed = closed };
    }

    async Task<ErpInvoice> ReadInvoice(int moveId, CancellationToken ct)
    {
        var rows = await client.Call("account.move", "read", new { ids = new[] { moveId }, fields = InvoiceFields }, ct);
        var m = rows.EnumerateArray().First();
        return new ErpInvoice(moveId, m.GetText("name") ?? "", m.GetText("state") ?? "", m.GetText("payment_state") ?? "");
    }

    public async Task<ErpInvoice> ChangeInvoiceState(int invoiceId, string action, CancellationToken ct = default)
    {
        string method = action switch { "post" => "action_post", "draft" => "button_draft", "cancel" => "button_cancel", _ => throw new ArgumentException(action) };
        await client.Call("account.move", method, new { ids = new[] { invoiceId } }, ct, TimeSpan.FromSeconds(60));
        return await ReadInvoice(invoiceId, ct);
    }

    public async Task<string?> InvoiceSale(int orderId, CancellationToken ct = default)
    {
        await client.Call("pos.order", "action_pos_order_invoice", new { ids = new[] { orderId } }, ct, TimeSpan.FromSeconds(60));
        var rows = await client.Call("pos.order", "read", new { ids = new[] { orderId }, fields = new[] { "account_move" } }, ct);
        var move = rows.EnumerateArray().FirstOrDefault().GetMany2One("account_move");
        // Odoo devuelve "POSS/2026/00003 (Customer invoice from …)": se deja solo el número.
        return move.Id > 0 ? move.Name.Split(" (")[0].Trim() : null;
    }

    public async Task<string> CancelPendingSale(int orderId, CancellationToken ct = default)
    {
        await client.Call("pos.order", "write", new { ids = new[] { orderId }, vals = new { state = "cancel" } }, ct);
        var rows = await client.Call("pos.order", "read", new { ids = new[] { orderId }, fields = new[] { "state" } }, ct);
        return rows.EnumerateArray().FirstOrDefault().GetText("state") ?? "";
    }

    /// <summary>
    /// Tope del conteo cuando se filtra por cliente: contar 600 000 coincidencias de un nombre muy común
    /// tardaría más de 1 s; se cuenta hasta este número y la vista muestra "más de 10.000".
    /// </summary>
    public const int CustomerFilterCountCap = 10_000;

    static int[]? configIds;
    static DateTime configIdsExpire;

    /// <summary>Ids de todas las cajas (se guardan 1 minuto: cambian muy rara vez).</summary>
    async Task<int[]> GetConfigIds(CancellationToken ct)
    {
        if (configIds is { } cached && DateTime.UtcNow < configIdsExpire) return cached;
        var rows = await client.Call("pos.config", "search_read", new
        {
            domain = Array.Empty<object>(), fields = new[] { "id" }, context = new { active_test = false }
        }, ct);
        var ids = rows.EnumerateArray().Select(r => r.GetInt("id")).ToArray();
        configIds = ids; configIdsExpire = DateTime.UtcNow.AddMinutes(1);
        return ids;
    }

    public async Task<SalesPage> SearchSales(int offset, int limit, SalesQuery query, CancellationToken ct = default)
    {
        // Cada filtro usa un índice (ver odoo/setup/carga_masiva.py): config_id + user_id/state + date_order,
        // trigram en el número de orden y en el nombre y la identificación del cliente.
        // Todas las cajas: el administrador ve las órdenes de cada una y el cajero solo las suyas (user_id).
        List<object> domain = query.RegisterId is int register
            ? [new object[] { "config_id", "=", register }]
            : [new object[] { "config_id", "in", await GetConfigIds(ct) }];
        if (query.CashierUserId is int cashier)
            domain.Add(new object[] { "user_id", "=", cashier });
        // En Odoo 20 facturar NO cambia state a "invoiced": solo enlaza la factura (account_move). Por eso "Facturada" se deriva de ese campo.
        if (query.State is string state)
        {
            if (state == "invoiced")
            {
                domain.Add(new object[] { "account_move", "!=", false });
                domain.Add(new object[] { "state", "!=", "cancel" });
            }
            else
            {
                domain.Add(new object[] { "state", "=", state });
                if (state is "paid" or "done") domain.Add(new object[] { "account_move", "=", false });
            }
        }
        if (query.FromUtc is DateTime from)
            domain.Add(new object[] { "date_order", ">=", from.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) });

        // Filtros segmentados: cada columna es un filtro independiente y se combinan con Y.
        if (query.OrderNumber is string number)
            domain.Add(new object[] { "name", Operator(number), number });
        if (query.CustomerName is string customer)
            domain.AddRange(customer.Length >= MinTextForPartialSearch
                ? AccentVariants.NameDomain(customer, "partner_id.name")
                : [new object[] { "partner_id.name", "=", customer }]);
        if (query.CustomerIdentification is string identification)
            domain.Add(new object[] { "partner_id.vat", Operator(identification), identification });

        bool capCount = query.CustomerName is not null || query.CustomerIdentification is not null;
        var rows = client.Call("pos.order", "search_read", new
        {
            domain,
            fields = OrderFields,
            order = "date_order desc, id desc",
            offset,
            limit
        }, ct);
        var count = capCount
            ? client.Call("pos.order", "search_count", new { domain, limit = CustomerFilterCountCap + 1 }, ct)
            : client.Call("pos.order", "search_count", new { domain }, ct);
        await Task.WhenAll(rows, count);

        int total = count.Result.GetInt32();
        bool capped = capCount && total > CustomerFilterCountCap;
        return new SalesPage(rows.Result.EnumerateArray().Select(MapOrder).ToList(), capped ? CustomerFilterCountCap : total, capped);
    }

    /// <summary>Con 3 o más caracteres busca "contiene" (usa el índice trigram); con menos, el valor exacto.</summary>
    static string Operator(string text) => text.Length >= MinTextForPartialSearch ? "ilike" : "=";

    public async Task<ErpSaleDetail?> GetSaleDetail(int id, CancellationToken ct = default)
    {
        var rows = await client.Call("pos.order", "search_read", new
        {
            domain = new object[] { new object[] { "id", "=", id } },
            fields = OrderFields
        }, ct);
        var row = rows.EnumerateArray().FirstOrDefault();
        if (row.ValueKind != JsonValueKind.Object) return null;

        var lines = await client.Call("pos.order.line", "search_read", new
        {
            domain = new object[] { new object[] { "order_id", "=", id } },
            fields = new[] { "product_id", "full_product_name", "qty", "price_unit", "discount", "price_subtotal", "price_subtotal_incl" }
        }, ct);

        var payments = await client.Call("pos.payment", "search_read", new
        {
            domain = new object[] { new object[] { "pos_order_id", "=", id } },
            fields = new[] { "payment_method_id", "amount", "is_change" },
            order = "id asc"
        }, ct);

        var header = MapOrder(row);
        string? identification = null;
        if (header.CustomerPartnerId > 0)
        {
            var partner = (await client.Call("res.partner", "search_read", new
            {
                domain = new object[] { new object[] { "id", "=", header.CustomerPartnerId } },
                fields = PartnerFields
            }, ct)).EnumerateArray().FirstOrDefault();
            if (partner.ValueKind == JsonValueKind.Object) identification = partner.GetText("vat");
        }

        return new ErpSaleDetail(
            header,
            identification,
            lines.EnumerateArray().Select(l =>
            {
                var product = l.GetMany2One("product_id");
                return new ErpSaleLine(product.Id, l.GetText("full_product_name") ?? product.Name,
                    l.GetDecimal("qty"), l.GetDecimal("price_unit"), l.GetDecimal("discount"),
                    l.GetDecimal("price_subtotal"), l.GetDecimal("price_subtotal_incl"));
            }).ToList(),
            payments.EnumerateArray()
                .Select(p => new ErpPayment(p.GetMany2One("payment_method_id").Name, p.GetDecimal("amount"), p.GetBool("is_change")))
                .ToList());
    }

    public async Task<ErpCustomer> GetFinalConsumer(CancellationToken ct = default) =>
        await FindCustomer(CustomerIdentification.FinalConsumerNumber, ct)
        ?? throw new ErpRejectedException(
            "No existe el cliente \"Consumidor final\" (RUC 9999999999999) en Odoo. Revise la localización de Ecuador.");

    public async Task<ErpCustomer?> FindCustomer(string identification, CancellationToken ct = default)
    {
        var rows = await client.Call("res.partner", "search_read", new
        {
            domain = new object[] { new object[] { "vat", "=", identification } },
            fields = PartnerFields,
            order = "id asc",
            limit = 1
        }, ct);
        var row = rows.EnumerateArray().FirstOrDefault();
        return row.ValueKind == JsonValueKind.Object ? MapPartner(row) : null;
    }

    public async Task<ErpCustomer> CreateCustomer(NewCustomer customer, CancellationToken ct = default)
    {
        var values = new Dictionary<string, object>
        {
            ["name"] = customer.Name,
            ["vat"] = customer.Identification.Number,
            ["is_company"] = customer.Identification.IsCompany,
            ["customer_rank"] = 1
        };
        if (!string.IsNullOrWhiteSpace(customer.Email)) values["email"] = customer.Email;
        if (await GetCountryId("EC", ct) is int ecuador && customer.Identification.Type != IdentificationType.Pasaporte)
            values["country_id"] = ecuador;

        var ids = await client.Call("res.partner", "create", new { vals_list = new[] { values } }, ct);
        int id = ids.EnumerateArray().First().GetInt32();
        return new ErpCustomer(id, customer.Name, customer.Identification.Number, customer.Email);
    }

    async Task<int?> GetCountryId(string code, CancellationToken ct)
    {
        var row = (await client.Call("res.country", "search_read", new
        {
            domain = new object[] { new object[] { "code", "=", code } },
            fields = new[] { "id" },
            limit = 1
        }, ct)).EnumerateArray().FirstOrDefault();
        return row.ValueKind == JsonValueKind.Object ? row.GetInt("id") : null;
    }

    static ErpCustomer MapPartner(JsonElement p) =>
        new(p.GetInt("id"), p.GetText("name") ?? "", p.GetText("vat"), p.GetText("email"));

    /// <summary>Estado que ve el usuario: una orden no cancelada con factura es "invoiced".</summary>
    internal static string DisplayState(string state, bool hasInvoice) =>
        hasInvoice && state is "paid" or "done" ? "invoiced" : state;

    /// <summary>Odoo nombra "/" a la orden hasta que se cobra: mientras tanto se muestra su referencia.</summary>
    internal static string OrderName(string? name, string? reference, string? state) =>
        !string.IsNullOrWhiteSpace(name) && name != "/" ? name
        : state == "draft" ? $"Pendiente {reference}".Trim() : reference ?? "";

    static ErpSaleRecord MapOrder(JsonElement o)
    {
        var cashier = o.GetMany2One("user_id");
        var customer = o.GetMany2One("partner_id");
        return new(
            o.GetInt("id"),
            OrderName(o.GetText("name"), o.GetText("pos_reference"), o.GetText("state")),
            o.GetText("pos_reference") ?? "",
            o.GetText("uuid") ?? "",
            DisplayState(o.GetText("state") ?? "", o.GetMany2One("account_move").Id > 0),
            o.GetUtcDate("date_order"),
            o.GetDecimal("amount_tax"),
            o.GetDecimal("amount_total"),
            o.GetDecimal("amount_paid"),
            o.GetDecimal("amount_return"),
            o.GetMany2One("session_id").Name,
            cashier.Id,
            cashier.Name,
            customer.Id,
            customer.Id > 0 ? customer.Name : "Consumidor final",
            o.GetMany2One("config_id").Name);
    }
}
