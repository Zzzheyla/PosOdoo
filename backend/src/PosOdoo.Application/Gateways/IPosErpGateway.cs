namespace PosOdoo.Application.Gateways;

/// <summary>
/// Puerto de salida hacia el ERP (patrón Gateway, Fowler). Application solo conoce este contrato;
/// la implementación con Odoo JSON-2 vive en Infrastructure. Así los casos de uso se prueban
/// con dobles de prueba y el mecanismo de integración puede cambiar sin tocarlos (P10).
/// </summary>
public interface IPosErpGateway
{
    Task<IReadOnlyList<CatalogProduct>> SearchProducts(ProductQuery query, int limit, CancellationToken ct = default);
    Task<IReadOnlyList<PosCategoryInfo>> GetPosCategories(CancellationToken ct = default);
    /// <summary>Solo el inventario (liviano): se consulta cada pocos segundos para los productos a la vista.</summary>
    Task<IReadOnlyList<ProductStock>> GetProductStock(IEnumerable<int> ids, CancellationToken ct = default);
    Task<IReadOnlyList<CatalogProduct>> GetProductsByIds(IEnumerable<int> ids, CancellationToken ct = default);
    Task<PosSessionInfo?> GetActiveSession(CancellationToken ct = default);
    Task<ErpSaleRecord?> FindSaleByKey(string idempotencyKey, CancellationToken ct = default);
    Task<ErpSaleRecord> RegisterSale(SaleRegistration registration, CancellationToken ct = default);
    Task<SalesPage> SearchSales(int offset, int limit, SalesQuery query, CancellationToken ct = default);
    Task<ErpSaleDetail?> GetSaleDetail(int id, CancellationToken ct = default);

    /// <summary>Cliente genérico "Consumidor Final" (RUC 9999999999999) de la localización de Ecuador.</summary>
    Task<ErpCustomer> GetFinalConsumer(CancellationToken ct = default);
    Task<ErpCustomer?> FindCustomer(string identification, CancellationToken ct = default);
    Task<ErpCustomer> CreateCustomer(NewCustomer customer, CancellationToken ct = default);
}
