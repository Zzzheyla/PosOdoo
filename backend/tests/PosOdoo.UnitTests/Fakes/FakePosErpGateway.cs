using PosOdoo.Application.Gateways;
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

    /// <summary>Excepción a lanzar al registrar (simula timeout o rechazo).</summary>
    public Exception? RegisterFailure { get; set; }
    /// <summary>Si es true, la venta queda guardada aunque se lance RegisterFailure (timeout tras procesar).</summary>
    public bool PersistBeforeFailure { get; set; }
    public string StateToReturn { get; set; } = "paid";

    public int RegisterCalls { get; private set; }
    public Dictionary<string, ErpSaleRecord> Saved { get; } = [];

    public Task<IReadOnlyList<CatalogProduct>> SearchProducts(string? search, int limit, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<CatalogProduct>>(Products
            .Where(p => p.AvailableInPos && (search is null || p.Name.Contains(search, StringComparison.OrdinalIgnoreCase)))
            .ToList());

    public Task<IReadOnlyList<CatalogProduct>> GetProductsByIds(IEnumerable<int> ids, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<CatalogProduct>>(Products.Where(p => ids.Contains(p.Id)).ToList());

    public Task<PosSessionInfo?> GetActiveSession(CancellationToken ct = default) => Task.FromResult(Session);

    public Task<ErpSaleRecord?> FindSaleByKey(string key, CancellationToken ct = default) =>
        Task.FromResult(Saved.GetValueOrDefault(key));

    public Task<ErpSaleRecord> RegisterSale(SaleRegistration registration, CancellationToken ct = default)
    {
        RegisterCalls++;
        var sale = registration.Sale;
        var record = new ErpSaleRecord(Saved.Count + 1, $"My Company - {Saved.Count + 1:000000}", "260-1-000001",
            sale.IdempotencyKey, StateToReturn, DateTime.UtcNow, sale.Tax, sale.Total, sale.Total, Session?.Name);

        if (RegisterFailure is not null)
        {
            if (PersistBeforeFailure) Saved[sale.IdempotencyKey] = record;
            throw RegisterFailure;
        }

        // Igual que Odoo: un uuid repetido no crea otra orden.
        if (!Saved.ContainsKey(sale.IdempotencyKey)) Saved[sale.IdempotencyKey] = record;
        return Task.FromResult(Saved[sale.IdempotencyKey]);
    }

    public Task<(IReadOnlyList<ErpSaleRecord> Items, int TotalCount)> SearchSales(int offset, int limit, CancellationToken ct = default) =>
        Task.FromResult<(IReadOnlyList<ErpSaleRecord>, int)>((Saved.Values.Skip(offset).Take(limit).ToList(), Saved.Count));

    public Task<ErpSaleDetail?> GetSaleDetail(int id, CancellationToken ct = default) =>
        Task.FromResult<ErpSaleDetail?>(null);
}
