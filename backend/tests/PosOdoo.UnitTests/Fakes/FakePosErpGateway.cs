using PosOdoo.Application.Gateways;
using PosOdoo.Domain.Customers;
using PosOdoo.Domain.Products;

namespace PosOdoo.UnitTests.Fakes;

/// <summary>
/// Doble de prueba del contrato IPosErpGateway: simula a Odoo en memoria
/// y permite provocar sesión cerrada, timeout, rechazo, etc.
/// </summary>
public class FakePosErpGateway : IPosErpGateway
{
    public List<CatalogProduct> Products { get; } = [TestData.Cuaderno, TestData.Boligrafo, TestData.ServiceFee, TestData.NoHabilitado];

    public PosSessionInfo? Session { get; set; } = new(2, "My Company/00001", "opened", 1, "My Company",
        [new(1, "Efectivo", "cash"), new(2, "Tarjeta", "bank"), new(3, "Cuenta de cliente", "pay_later")]);

    public static readonly ErpCustomer FinalConsumer = new(7, "Consumidor final", CustomerIdentification.FinalConsumerNumber, null);
    public List<ErpCustomer> Customers { get; } = [FinalConsumer, new(13, "Cliente Prueba API", "1710034065", null)];
    public int CreatedCustomers { get; private set; }

    /// <summary>Excepción a lanzar al registrar (simula timeout o rechazo).</summary>
    public Exception? RegisterFailure { get; set; }
    /// <summary>Si es true, la venta queda guardada aunque se lance RegisterFailure (timeout tras procesar).</summary>
    public bool PersistBeforeFailure { get; set; }
    public string StateToReturn { get; set; } = "paid";

    public int RegisterCalls { get; private set; }
    public SaleRegistration? LastRegistration { get; private set; }
    public Dictionary<string, ErpSaleRecord> Saved { get; } = [];
    public int? LastCashierFilter => LastSalesQuery?.CashierUserId;
    public SalesQuery? LastSalesQuery { get; private set; }
    public ProductQuery? LastProductQuery { get; private set; }
    public List<PosCategoryInfo> Categories { get; } = [new(1, "Cuadernos"), new(2, "Escritura")];

    public Task<IReadOnlyList<CatalogProduct>> SearchProducts(ProductQuery query, int limit, CancellationToken ct = default)
    {
        LastProductQuery = query;
        return Task.FromResult<IReadOnlyList<CatalogProduct>>(Products
            .Where(p => p.AvailableInPos && (query.Name is null || p.Name.Contains(query.Name, StringComparison.OrdinalIgnoreCase))
                && (query.Code is null || (p.Code ?? "").Contains(query.Code, StringComparison.OrdinalIgnoreCase))
                && (query.Barcode is null || (p.Barcode ?? "").StartsWith(query.Barcode, StringComparison.OrdinalIgnoreCase)))
            .Take(limit).ToList());
    }

    public Task<IReadOnlyList<PosCategoryInfo>> GetPosCategories(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<PosCategoryInfo>>(Categories);

    public Task<IReadOnlyList<ProductStock>> GetProductStock(IEnumerable<int> ids, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ProductStock>>(Products.Where(p => ids.Contains(p.Id))
            .Select(p => new ProductStock(p.Id, p.TracksStock, p.QuantityAvailable ?? 0m)).ToList());

    public Task<IReadOnlyList<CatalogProduct>> GetProductsByIds(IEnumerable<int> ids, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<CatalogProduct>>(Products.Where(p => ids.Contains(p.Id)).ToList());

    /// <summary>Caja asignada a cada usuario (por defecto todos tienen la "Caja 1"). null = sin caja asignada.</summary>
    public Dictionary<int, CashRegisterInfo?> Registers { get; } = [];
    public CashRegisterInfo? DefaultRegister { get; set; } = new(1, "Caja 1");

    public Task<CashRegisterInfo?> GetCashRegister(int userId, CancellationToken ct = default) =>
        Task.FromResult(Registers.TryGetValue(userId, out var register) ? register : DefaultRegister);

    public Task<PosSessionInfo?> GetActiveSession(int configId, CancellationToken ct = default) => Task.FromResult(Session);

    public Task<ErpSaleRecord?> FindSaleByKey(string key, CancellationToken ct = default) =>
        Task.FromResult(Saved.GetValueOrDefault(key));

    public Task<ErpSaleRecord> RegisterSale(SaleRegistration registration, CancellationToken ct = default)
    {
        RegisterCalls++;
        LastRegistration = registration;
        var sale = registration.Sale;
        var customer = Customers.First(c => c.PartnerId == sale.CustomerPartnerId);
        var record = new ErpSaleRecord(Saved.Count + 1, $"My Company - {Saved.Count + 1:000000}", "260-1-000001",
            sale.IdempotencyKey, StateToReturn, DateTime.UtcNow, sale.Tax, sale.Total, sale.Total, sale.Payment!.Change,
            Session?.Name, sale.CashierUserId!.Value, $"Usuario {sale.CashierUserId}", customer.PartnerId, customer.Name);

        if (RegisterFailure is not null)
        {
            if (PersistBeforeFailure) Saved[sale.IdempotencyKey] = record;
            throw RegisterFailure;
        }

        // Igual que Odoo: un uuid repetido no crea otra orden.
        if (!Saved.ContainsKey(sale.IdempotencyKey)) Saved[sale.IdempotencyKey] = record;
        return Task.FromResult(Saved[sale.IdempotencyKey]);
    }

    public Task<ErpSaleRecord> SavePendingSale(PendingSaleRegistration registration, CancellationToken ct = default)
    {
        var sale = registration.Sale;
        var customer = Customers.First(c => c.PartnerId == sale.CustomerPartnerId);
        var record = new ErpSaleRecord(Saved.Count + 1, $"My Company - {Saved.Count + 1:000000}", "260-1-000001",
            registration.Uuid, "draft", DateTime.UtcNow, sale.Tax, sale.Total, 0m, 0m,
            Session?.Name, sale.CashierUserId!.Value, $"Usuario {sale.CashierUserId}", customer.PartnerId, customer.Name);
        Saved[registration.Uuid] = record;
        return Task.FromResult(record);
    }

    public PendingSalePayment? LastPendingPayment { get; private set; }

    public Task<ErpSaleRecord> PayPendingSale(PendingSalePayment payment, CancellationToken ct = default)
    {
        LastPendingPayment = payment;
        var current = Saved[payment.Uuid];
        return Task.FromResult(Saved[payment.Uuid] = current with { State = "paid", AmountPaid = payment.AmountReceived - payment.Change, AmountReturn = payment.Change });
    }

    public List<int> Invoiced { get; } = [];
    public Dictionary<int, ErpInvoice> Invoices { get; } = [];
    public Task<ErpInvoice?> GetInvoice(int orderId, CancellationToken ct = default) =>
        Task.FromResult(Invoices.GetValueOrDefault(orderId));
    public Task<ErpInvoice> ChangeInvoiceState(int invoiceId, string action, CancellationToken ct = default)
    {
        var pair = Invoices.First(i => i.Value.Id == invoiceId); int orderId = pair.Key; var current = pair.Value;
        var next = current with { State = action switch { "post" => "posted", "draft" => "draft", _ => "cancel" } };
        Invoices[orderId] = next;
        return Task.FromResult(next);
    }
    public Task<string?> InvoiceSale(int orderId, CancellationToken ct = default)
    {
        var current = Saved.Values.First(s => s.Id == orderId);
        Invoiced.Add(orderId);
        Invoices[orderId] = new ErpInvoice(100 + orderId, "POSS/2026/00001", "posted", "paid");
        Saved[current.Uuid] = current with { State = "invoiced" };
        return Task.FromResult<string?>("POSS/2026/00001");
    }

    public Task<string> CancelPendingSale(int orderId, CancellationToken ct = default)
    {
        var current = Saved.Values.First(s => s.Id == orderId);
        Saved[current.Uuid] = current with { State = "cancel" };
        return Task.FromResult("cancel");
    }

    public Task<SalesPage> SearchSales(int offset, int limit, SalesQuery query, CancellationToken ct = default)
    {
        LastSalesQuery = query;
        var all = Saved.Values
            .Where(s => query.CashierUserId is null || s.CashierUserId == query.CashierUserId)
            .Where(s => query.State is null || s.State == query.State)
            .Where(s => query.FromUtc is null || s.DateUtc >= query.FromUtc)
            .Where(s => query.OrderNumber is null || s.Name.Contains(query.OrderNumber))
            .Where(s => query.CustomerName is null || s.CustomerName.Contains(query.CustomerName, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return Task.FromResult(new SalesPage(all.Skip(offset).Take(limit).ToList(), all.Count));
    }

    public Task<ErpSaleDetail?> GetSaleDetail(int id, CancellationToken ct = default)
    {
        var header = Saved.Values.FirstOrDefault(s => s.Id == id);
        return Task.FromResult(header is null ? null : new ErpSaleDetail(header, null, [], []));
    }

    public Task<ErpCustomer> GetFinalConsumer(CancellationToken ct = default) => Task.FromResult(FinalConsumer);

    public Task<ErpCustomer?> FindCustomer(string identification, CancellationToken ct = default) =>
        Task.FromResult(Customers.FirstOrDefault(c => c.Identification == identification));

    public Task<ErpCustomer> CreateCustomer(NewCustomer customer, CancellationToken ct = default)
    {
        CreatedCustomers++;
        var created = new ErpCustomer(100 + CreatedCustomers, customer.Name, customer.Identification.Number, customer.Email);
        Customers.Add(created);
        return Task.FromResult(created);
    }
}
