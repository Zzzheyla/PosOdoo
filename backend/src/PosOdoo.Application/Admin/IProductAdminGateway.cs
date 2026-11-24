namespace PosOdoo.Application.Admin;

/// <summary>Puerto hacia Odoo para que el administrador cree productos y ajuste su stock.</summary>
public interface IProductAdminGateway
{
    Task<IReadOnlyList<AdminProductDto>> Search(string text, int limit, CancellationToken ct = default);
    Task<bool> CodeExists(string code, int? exceptProductId = null, CancellationToken ct = default);
    Task<bool> BarcodeExists(string barcode, int? exceptProductId = null, CancellationToken ct = default);
    Task<bool> CategoryExists(int categoryId, CancellationToken ct = default);
    Task<int> Create(string name, string code, string? barcode, decimal price, int? categoryId, CancellationToken ct = default);
    Task Update(int productId, string name, string code, string? barcode, decimal price, int? categoryId, CancellationToken ct = default);
    /// <summary>Retira el producto de la venta y lo archiva en Odoo (las ventas ya hechas se conservan).</summary>
    Task Delete(int productId, CancellationToken ct = default);
    /// <summary>Deja el stock del producto en la cantidad indicada (crea el movimiento de inventario en Odoo).</summary>
    Task SetStock(int productId, int quantity, CancellationToken ct = default);
    /// <summary>null si el producto no existe.</summary>
    Task<AdminProductDto?> Get(int productId, CancellationToken ct = default);
}
