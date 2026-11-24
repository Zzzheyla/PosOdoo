using PosOdoo.Application.Admin;

namespace PosOdoo.Infrastructure.Odoo;

/// <summary>Crear productos y ajustar stock en Odoo (JSON-2). Requiere los permisos que concede odoo/setup/cajas.py.</summary>
public class OdooProductAdminGateway(OdooJson2Client client) : IProductAdminGateway
{
    static readonly string[] Fields = ["id", "name", "default_code", "barcode", "lst_price", "qty_available", "is_storable", "pos_categ_ids"];

    public async Task<IReadOnlyList<AdminProductDto>> Search(string text, int limit, CancellationToken ct = default)
    {
        string prefix = text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
        // Sin texto: los primeros productos por nombre (lista inicial).
        object[] domain = text.Length == 0 ? [] : ["|", "|", new object[] { "name", "=ilike", prefix }, new object[] { "default_code", "=ilike", prefix }, new object[] { "barcode", "=ilike", prefix }];
        var rows = await client.Call("product.product", "search_read", new
        {
            domain,
            fields = Fields, order = "name asc", limit
        }, ct);
        return rows.EnumerateArray().Select(ToDto).ToList();
    }

    public async Task<AdminProductDto?> Get(int productId, CancellationToken ct = default)
    {
        var rows = await client.Call("product.product", "search_read", new
        {
            domain = new object[] { new object[] { "id", "=", productId } }, fields = Fields
        }, ct);
        var row = rows.EnumerateArray().FirstOrDefault();
        return row.ValueKind == System.Text.Json.JsonValueKind.Object ? ToDto(row) : null;
    }

    static AdminProductDto ToDto(System.Text.Json.JsonElement r) =>
        new(r.GetInt("id"), r.GetText("name") ?? "", r.GetText("default_code"), r.GetText("barcode"),
            r.GetDecimal("lst_price"), r.GetDecimal("qty_available"), r.GetBool("is_storable"),
            r.GetIds("pos_categ_ids").Cast<int?>().FirstOrDefault());

    public async Task<bool> CodeExists(string code, int? exceptProductId = null, CancellationToken ct = default) =>
        await Count("default_code", "=ilike", code, exceptProductId, ct) > 0;
    public async Task<bool> BarcodeExists(string barcode, int? exceptProductId = null, CancellationToken ct = default) =>
        await Count("barcode", "=", barcode, exceptProductId, ct) > 0;

    async Task<int> Count(string field, string op, string value, int? exceptProductId, CancellationToken ct)
    {
        List<object> domain = [new object[] { field, op, value }];
        if (exceptProductId is int id) domain.Add(new object[] { "id", "!=", id });
        return (await client.Call("product.product", "search_count", new { domain, context = new { active_test = false } }, ct)).GetInt32();
    }

    public async Task Update(int productId, string name, string code, string? barcode, decimal price, int? categoryId, CancellationToken ct = default) =>
        await client.Call("product.product", "write", new
        {
            ids = new[] { productId },
            vals = new Dictionary<string, object>
            {
                ["name"] = name, ["default_code"] = code, ["list_price"] = price,
                ["barcode"] = barcode is null ? false : barcode,
                ["pos_categ_ids"] = new object[] { new object[] { 6, 0, categoryId is int c ? new[] { c } : Array.Empty<int>() } }
            }
        }, ct);

    public async Task Delete(int productId, CancellationToken ct = default)
    {
        // Odoo no archiva un producto que está disponible en una caja abierta: primero se retira del POS.
        await client.Call("product.product", "write", new { ids = new[] { productId }, vals = new { available_in_pos = false } }, ct);
        await client.Call("product.product", "write", new { ids = new[] { productId }, vals = new { active = false } }, ct);
    }

    public async Task<bool> CategoryExists(int categoryId, CancellationToken ct = default) =>
        (await client.Call("pos.category", "search_count", new
        {
            domain = new object[] { new object[] { "id", "=", categoryId } }
        }, ct)).GetInt32() > 0;

    public async Task<int> Create(string name, string code, string? barcode, decimal price, int? categoryId, CancellationToken ct = default)
    {
        // IVA de venta, el mismo que usan los demás productos (porcentual y no incluido en el precio).
        var taxes = await client.Call("account.tax", "search_read", new
        {
            domain = new object[]
            {
                new object[] { "type_tax_use", "=", "sale" }, new object[] { "amount_type", "=", "percent" },
                new object[] { "price_include", "=", false }, new object[] { "amount", ">", 0 }
            },
            fields = new[] { "id" }, order = "amount desc, id asc", limit = 1
        }, ct);
        var tax = taxes.EnumerateArray().FirstOrDefault();

        var vals = new Dictionary<string, object>
        {
            ["name"] = name, ["default_code"] = code, ["list_price"] = price, ["sale_ok"] = true,
            ["available_in_pos"] = true, ["type"] = "consu", ["is_storable"] = true
        };
        if (barcode is not null) vals["barcode"] = barcode;
        if (tax.ValueKind == System.Text.Json.JsonValueKind.Object)
            vals["taxes_id"] = new object[] { new object[] { 6, 0, new[] { tax.GetInt("id") } } };
        if (categoryId is int cat)
            vals["pos_categ_ids"] = new object[] { new object[] { 6, 0, new[] { cat } } };

        var ids = await client.Call("product.product", "create", new { vals_list = new[] { vals } }, ct);
        return ids.EnumerateArray().First().GetInt32();
    }

    public async Task SetStock(int productId, int quantity, CancellationToken ct = default)
    {
        var warehouse = (await client.Call("stock.warehouse", "search_read", new
        {
            domain = Array.Empty<object>(), fields = new[] { "lot_stock_id" }, limit = 1
        }, ct)).EnumerateArray().First();
        int locationId = warehouse.GetMany2One("lot_stock_id").Id;

        // Cuánto hay hoy en el producto y cuánto en la ubicación principal: el ajuste se aplica ahí.
        decimal current = (await client.Call("product.product", "read", new
        {
            ids = new[] { productId }, fields = new[] { "qty_available" }
        }, ct)).EnumerateArray().First().GetDecimal("qty_available");
        var quants = await client.Call("stock.quant", "search_read", new
        {
            domain = new object[] { new object[] { "product_id", "=", productId }, new object[] { "location_id", "=", locationId } },
            fields = new[] { "id", "quantity" }, limit = 1
        }, ct);
        var quant = quants.EnumerateArray().FirstOrDefault();
        decimal here = quant.ValueKind == System.Text.Json.JsonValueKind.Object ? quant.GetDecimal("quantity") : 0m;
        decimal target = Math.Max(0m, here + (quantity - current));

        var inventory = new { inventory_mode = true };
        int quantId;
        if (quant.ValueKind == System.Text.Json.JsonValueKind.Object)
        {
            quantId = quant.GetInt("id");
            await client.Call("stock.quant", "write",
                new { ids = new[] { quantId }, vals = new { inventory_quantity = target }, context = inventory }, ct);
        }
        else
        {
            var created = await client.Call("stock.quant", "create", new
            {
                vals_list = new[] { new { product_id = productId, location_id = locationId, inventory_quantity = target } },
                context = inventory
            }, ct);
            quantId = created.EnumerateArray().First().GetInt32();
        }
        await client.Call("stock.quant", "action_apply_inventory", new { ids = new[] { quantId }, context = inventory }, ct);
    }
}
