namespace PosOdoo.Application.Gateways;

/// <summary>
/// Puerto de salida hacia el ERP (patrón Gateway, Fowler). Application solo conoce este contrato;
/// la implementación con Odoo JSON-2 vive en Infrastructure. Así los casos de uso se prueban
/// con dobles de prueba y el mecanismo de integración puede cambiar sin tocarlos (P10).
/// </summary>
public interface IPosErpGateway
{
    Task<IReadOnlyList<CatalogProduct>> SearchProducts(string? search, int limit, CancellationToken ct = default);
    Task<IReadOnlyList<CatalogProduct>> GetProductsByIds(IEnumerable<int> ids, CancellationToken ct = default);
    Task<PosSessionInfo?> GetActiveSession(CancellationToken ct = default);
    Task<ErpSaleRecord?> FindSaleByKey(string idempotencyKey, CancellationToken ct = default);
    Task<ErpSaleRecord> RegisterSale(SaleRegistration registration, CancellationToken ct = default);
    Task<(IReadOnlyList<ErpSaleRecord> Items, int TotalCount)> SearchSales(int offset, int limit, CancellationToken ct = default);
    Task<ErpSaleDetail?> GetSaleDetail(int id, CancellationToken ct = default);
}
