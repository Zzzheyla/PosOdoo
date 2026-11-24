using PosOdoo.Application.Admin;

namespace PosOdoo.UnitTests.Fakes;

public class FakeProductAdminGateway : IProductAdminGateway
{
    public HashSet<string> Codes { get; } = ["PROD-001"];
    public HashSet<string> Barcodes { get; } = ["7861000000011"];
    public Dictionary<int, int> Stock { get; } = new() { [1] = 10 };
    public List<string> Calls { get; } = [];

    public Task<IReadOnlyList<AdminProductDto>> Search(string text, int limit, CancellationToken ct = default)
    {
        Calls.Add($"search:{text}");
        return Task.FromResult<IReadOnlyList<AdminProductDto>>([]);
    }
    public Task<bool> CodeExists(string code, int? exceptProductId = null, CancellationToken ct = default) =>
        Task.FromResult(Codes.Contains(code) && exceptProductId != 1);
    public Task<bool> BarcodeExists(string barcode, int? exceptProductId = null, CancellationToken ct = default) =>
        Task.FromResult(Barcodes.Contains(barcode) && exceptProductId != 1);
    public bool RejectDelete { get; set; }
    public Task Update(int productId, string name, string code, string? barcode, decimal price, int? categoryId, CancellationToken ct = default)
    {
        Calls.Add($"update:{productId}:{name}:{code}:{barcode}");
        return Task.CompletedTask;
    }
    public Task Delete(int productId, CancellationToken ct = default)
    {
        if (RejectDelete) throw new PosOdoo.Application.Gateways.ErpRejectedException("no");
        Calls.Add($"delete:{productId}");
        return Task.CompletedTask;
    }
    public Task<bool> CategoryExists(int categoryId, CancellationToken ct = default) => Task.FromResult(categoryId == 1);
    public Task<int> Create(string name, string code, string? barcode, decimal price, int? categoryId, CancellationToken ct = default)
    {
        Calls.Add($"create:{name}:{code}:{barcode}:{price.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        return Task.FromResult(2);
    }
    public Task SetStock(int productId, int quantity, CancellationToken ct = default)
    {
        Calls.Add($"stock:{productId}:{quantity}");
        Stock[productId] = quantity;
        return Task.CompletedTask;
    }
    public Task<AdminProductDto?> Get(int productId, CancellationToken ct = default) =>
        Task.FromResult<AdminProductDto?>(productId is 1 or 2
            ? new AdminProductDto(productId, "Producto", "X", null, 1m, Stock.GetValueOrDefault(productId), true) : null);
}
