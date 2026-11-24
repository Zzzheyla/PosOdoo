namespace PosOdoo.Application.Gateways;

public record PaymentMethodInfo(int Id, string Name, string Type)
{
    /// <summary>Tipos que el POS de esta API puede registrar: efectivo y banco.
    /// "pay_later" (cuenta de cliente) requiere un cliente y queda fuera del alcance.</summary>
    public bool IsSupported => Type is "cash" or "bank";
}

/// <summary>Caja registradora (pos.config) a la que el administrador asignó al usuario en Odoo.</summary>
public record CashRegisterInfo(int Id, string Name);

public record PosSessionInfo(
    int Id,
    string Name,
    string State,
    int ConfigId,
    string ConfigName,
    IReadOnlyList<PaymentMethodInfo> PaymentMethods)
{
    public bool IsOpened => State == "opened";
}

public record ErpSaleRecord(
    int Id,
    string Name,
    string Reference,
    string Uuid,
    string State,
    DateTime DateUtc,
    decimal AmountTax,
    decimal AmountTotal,
    decimal AmountPaid,
    decimal AmountReturn,
    string? SessionName,
    int CashierUserId,
    string CashierName,
    int CustomerPartnerId,
    string CustomerName,
    string? RegisterName = null)
{
    /// <summary>Estados de Odoo que significan venta pagada y cerrada.</summary>
    public bool IsPaid => State is "paid" or "done" or "invoiced";
}

public record ErpSaleLine(
    int ProductId,
    string ProductName,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountPercent,
    decimal Subtotal,
    decimal Total);

/// <summary>Factura (account.move) enlazada a una orden: estado y estado de pago tal como los guarda Odoo.</summary>
public record ErpInvoice(int Id, string Name, string State, string PaymentState, bool SessionClosed = true);

public record ErpPayment(string PaymentMethod, decimal Amount, bool IsChange);

public record ErpSaleDetail(
    ErpSaleRecord Header,
    string? CustomerIdentification,
    IReadOnlyList<ErpSaleLine> Lines,
    IReadOnlyList<ErpPayment> Payments);

/// <summary>Cliente (res.partner) en el ERP.</summary>
public record ErpCustomer(int PartnerId, string Name, string? Identification, string? Email);

/// <summary>Datos para crear un cliente nuevo en el ERP.</summary>
public record NewCustomer(CustomerIdentification Identification, string Name, string? Email);

/// <summary>Datos que necesita el gateway para registrar una venta confirmada
/// (el agregado ya lleva cajero, cliente y pago).</summary>
public record SaleRegistration(SaleAggregate Sale, int SessionId, int PaymentMethodId);

/// <summary>Venta guardada sin cobrar: queda como orden en borrador (estado "draft") hasta que se cobre o se cancele.</summary>
public record PendingSaleRegistration(SaleAggregate Sale, int SessionId, string Uuid);

/// <summary>Cobro de una orden en borrador: mismos montos que una venta normal (el cambio va aparte).</summary>
public record PendingSalePayment(
    int OrderId, string Uuid, int SessionId, int PaymentMethodId,
    decimal Total, decimal Tax, decimal AmountReceived, decimal Change);

/// <summary>Búsqueda en el catálogo: texto (nombre, código o código de barras) y categoría del POS, ambos opcionales.</summary>
/// <summary>Filtros del catálogo: cada campo se busca por separado y se combinan con "Y".</summary>
/// <summary>Stock de un producto según Odoo. TracksStock = false: no controla inventario (sin límite).</summary>
public record ProductStock(int Id, bool TracksStock, decimal QuantityAvailable);

public record ProductQuery(string? Name, string? Code, string? Barcode, int? CategoryId);

/// <summary>Categoría del Punto de venta (pos.category): son los segmentos del filtro del catálogo.</summary>
public record PosCategoryInfo(int Id, string Name);

/// <summary>Filtros segmentados del historial: uno por columna. Todos son opcionales y se combinan (Y).</summary>
/// <param name="State">Estado de Odoo: paid, done, invoiced o cancel.</param>
/// <param name="FromUtc">Solo ventas desde esta fecha (por ejemplo, el inicio de hoy).</param>
/// <param name="OrderNumber">Parte del número de orden (por ejemplo, 000123).</param>
/// <param name="CustomerName">Parte del nombre del cliente.</param>
/// <param name="CustomerIdentification">Parte de la cédula, RUC o pasaporte del cliente.</param>
public record SalesQuery(
    int? CashierUserId = null,
    string? State = null,
    DateTime? FromUtc = null,
    string? OrderNumber = null,
    string? CustomerName = null,
    string? CustomerIdentification = null,
    int? RegisterId = null);

/// <summary>Una página del historial. TotalIsCapped = true cuando el conteo se cortó en el máximo (hay más ventas).</summary>
public record SalesPage(IReadOnlyList<ErpSaleRecord> Items, int TotalCount, bool TotalIsCapped = false);
