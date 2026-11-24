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
    /// <summary>Caja que el administrador asignó al usuario en Odoo; null si no tiene ninguna.</summary>
    Task<CashRegisterInfo?> GetCashRegister(int userId, CancellationToken ct = default);
    /// <summary>Sesión abierta de esa caja con sus métodos de pago; null si la caja está cerrada.</summary>
    Task<PosSessionInfo?> GetActiveSession(int configId, CancellationToken ct = default);
    Task<ErpSaleRecord?> FindSaleByKey(string idempotencyKey, CancellationToken ct = default);
    Task<ErpSaleRecord> RegisterSale(SaleRegistration registration, CancellationToken ct = default);
    /// <summary>Crea la orden en borrador (sin pago) y la devuelve leída desde Odoo.</summary>
    Task<ErpSaleRecord> SavePendingSale(PendingSaleRegistration registration, CancellationToken ct = default);
    /// <summary>Cobra una orden en borrador existente y devuelve la orden leída desde Odoo.</summary>
    Task<ErpSaleRecord> PayPendingSale(PendingSalePayment payment, CancellationToken ct = default);
    /// <summary>Cancela una orden en borrador y devuelve su estado real en Odoo.</summary>
    /// <summary>Genera la factura de una orden cobrada; devuelve el número de la factura (null si Odoo no la creó).</summary>
    Task<ErpInvoice?> GetInvoice(int orderId, CancellationToken ct = default);
    /// <summary>Cambia el estado de la factura con la acción de Odoo: "post", "draft" o "cancel".</summary>
    Task<ErpInvoice> ChangeInvoiceState(int invoiceId, string action, CancellationToken ct = default);
    Task<string?> InvoiceSale(int orderId, CancellationToken ct = default);
    Task<string> CancelPendingSale(int orderId, CancellationToken ct = default);
    Task<SalesPage> SearchSales(int offset, int limit, SalesQuery query, CancellationToken ct = default);
    Task<ErpSaleDetail?> GetSaleDetail(int id, CancellationToken ct = default);

    /// <summary>Cliente genérico "Consumidor Final" (RUC 9999999999999) de la localización de Ecuador.</summary>
    Task<ErpCustomer> GetFinalConsumer(CancellationToken ct = default);
    Task<ErpCustomer?> FindCustomer(string identification, CancellationToken ct = default);
    Task<ErpCustomer> CreateCustomer(NewCustomer customer, CancellationToken ct = default);
}
