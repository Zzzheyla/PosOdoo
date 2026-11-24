namespace PosOdoo.Application.Admin;

/// <summary>Puerto hacia Odoo para que el administrador cree productos y ajuste su stock.</summary>
public interface IProductAdminGateway
{
    Task<IReadOnlyList<AdminProductDto>> Search(string text, int limit, CancellationToken ct = default);
    Task<bool> CodeExists(string code, CancellationToken ct = default);
    Task<bool> BarcodeExists(string barcode, CancellationToken ct = default);
    Task<bool> CategoryExists(int categoryId, CancellationToken ct = default);
    Task<int> Create(string name, string code, string? barcode, decimal price, int? categoryId, CancellationToken ct = default);
    /// <summary>Deja el stock del producto en la cantidad indicada (crea el movimiento de inventario en Odoo).</summary>
    Task SetStock(int productId, int quantity, CancellationToken ct = default);
    /// <summary>null si el producto no existe.</summary>
    Task<AdminProductDto?> Get(int productId, CancellationToken ct = default);
}
