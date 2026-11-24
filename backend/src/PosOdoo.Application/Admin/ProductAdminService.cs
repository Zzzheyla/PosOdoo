using System.Text.RegularExpressions;
using PosOdoo.Application.Exceptions;
using PosOdoo.Application.Security;
using PosOdoo.Application.Validation;

namespace PosOdoo.Application.Admin;

/// <summary>
/// Productos que el administrador crea y ajusta desde el POS (antes solo en Odoo). Las reglas de texto son las mismas
/// que usa la búsqueda del cajero, para que todo producto creado se pueda encontrar luego.
/// </summary>
public partial class ProductAdminService(IProductAdminGateway gateway, ICurrentUser currentUser)
{
    public const int MaxNameLength = 60;
    public const int MaxCodeLength = 10;
    public const int MaxBarcodeLength = 20;
    public const int MaxSearchResults = 50;
    public const decimal MaxPrice = 100_000m;
    public const int MaxStock = 100_000;

    [GeneratedRegex(@"^[\p{L} ]+$")] private static partial Regex NameChars();
    [GeneratedRegex(@"^[A-Za-z0-9/_-]+$")] private static partial Regex CodeChars();
    [GeneratedRegex(@"^[0-9]+$")] private static partial Regex BarcodeChars();

    public async Task<IReadOnlyList<AdminProductDto>> Search(string? text, CancellationToken ct = default)
    {
        EnsureManager();
        string q = (text ?? "").Trim();
        if (q.Length > MaxNameLength) throw new ValidationException("text", $"La búsqueda admite como máximo {MaxNameLength} caracteres.");
        return await gateway.Search(q, MaxSearchResults, ct);
    }

    public async Task<int> Create(CreateProductRequest request, CancellationToken ct = default)
    {
        EnsureManager();
        var (name, code, barcode, price) = ValidateFields(request.Name, request.Code, request.Barcode, request.Price,
            request.InitialStock is int s && (s < 0 || s > MaxStock)
                ? new ValidationError("initialStock", $"El stock inicial debe estar entre 0 y {MaxStock}.") : null);
        await EnsureUnique(code, barcode, null, request.CategoryId, ct);

        int id = await gateway.Create(name, code, barcode, price, request.CategoryId, ct);
        if (request.InitialStock is > 0)
            await gateway.SetStock(id, request.InitialStock.Value, ct);
        return id;
    }

    public async Task<AdminProductDto> Update(int productId, UpdateProductRequest request, CancellationToken ct = default)
    {
        EnsureManager();
        var (name, code, barcode, price) = ValidateFields(request.Name, request.Code, request.Barcode, request.Price, null);
        if (await gateway.Get(productId, ct) is null)
            throw new NotFoundException("El producto no existe.");
        await EnsureUnique(code, barcode, productId, request.CategoryId, ct);
        await gateway.Update(productId, name, code, barcode, price, request.CategoryId, ct);
        return await gateway.Get(productId, ct) ?? throw new NotFoundException("El producto no existe.");
    }

    public async Task Delete(int productId, CancellationToken ct = default)
    {
        EnsureManager();
        if (await gateway.Get(productId, ct) is null)
            throw new NotFoundException("El producto no existe.");
        try
        {
            await gateway.Delete(productId, ct);
        }
        catch (Gateways.ErpRejectedException)
        {
            throw new ValidationException("id", "Odoo no permitió eliminar este producto (puede ser un producto especial del sistema).");
        }
    }

    static (string Name, string Code, string? Barcode, decimal Price) ValidateFields(
        string? rawName, string? rawCode, string? rawBarcode, decimal? rawPrice, ValidationError? extra)
    {
        List<ValidationError> errors = [];

        string name = Regex.Replace((rawName ?? "").Trim(), @"\s+", " ");
        if (name.Length < TextRules.PersonNameMinLength || name.Length > MaxNameLength || !NameChars().IsMatch(name)
            || TextRules.HasRepeatedRun(name, 4))
            errors.Add(new("name", $"El nombre debe tener entre {TextRules.PersonNameMinLength} y {MaxNameLength} caracteres: solo letras y espacios."));

        string code = (rawCode ?? "").Trim().ToUpperInvariant();
        if (code.Length == 0 || code.Length > MaxCodeLength || !CodeChars().IsMatch(code))
            errors.Add(new("code", $"El código debe tener entre 1 y {MaxCodeLength} caracteres: letras, números y / _ -."));

        string? barcode = string.IsNullOrWhiteSpace(rawBarcode) ? null : rawBarcode.Trim();
        if (barcode is not null && (barcode.Length > MaxBarcodeLength || !BarcodeChars().IsMatch(barcode)))
            errors.Add(new("barcode", $"El código de barras admite solo números, hasta {MaxBarcodeLength} dígitos."));

        decimal price = rawPrice ?? 0m;
        if (rawPrice is null || price <= 0 || price > MaxPrice || decimal.Round(price, 2) != price)
            errors.Add(new("price", $"El precio debe ser mayor que 0 y como máximo {MaxPrice:0}, con hasta 2 decimales."));

        if (extra is not null) errors.Add(extra);
        if (errors.Count > 0) throw new ValidationException(errors);
        return (name, code, barcode, price);
    }

    async Task EnsureUnique(string code, string? barcode, int? exceptProductId, int? categoryId, CancellationToken ct)
    {
        if (await gateway.CodeExists(code, exceptProductId, ct))
            throw new ValidationException("code", "Ya existe un producto con ese código.");
        if (barcode is not null && await gateway.BarcodeExists(barcode, exceptProductId, ct))
            throw new ValidationException("barcode", "Ya existe un producto con ese código de barras.");
        if (categoryId is int cat && !await gateway.CategoryExists(cat, ct))
            throw new ValidationException("categoryId", "La categoría elegida no existe.");
    }

    public async Task<AdminProductDto> SetStock(int productId, SetStockRequest request, CancellationToken ct = default)
    {
        EnsureManager();
        if (request.Quantity is not int q || q < 0 || q > MaxStock)
            throw new ValidationException("quantity", $"El stock debe ser un número entero entre 0 y {MaxStock}.");
        if (await gateway.Get(productId, ct) is null)
            throw new NotFoundException("El producto no existe.");
        await gateway.SetStock(productId, q, ct);
        return await gateway.Get(productId, ct) ?? throw new NotFoundException("El producto no existe.");
    }

    void EnsureManager()
    {
        if (!currentUser.IsManager)
            throw new ForbiddenException("Solo el administrador puede realizar esta operación.");
    }
}
