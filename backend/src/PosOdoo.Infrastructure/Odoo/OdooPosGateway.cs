using System.Text.Json;
using Microsoft.Extensions.Options;
using PosOdoo.Application.Gateways;
using PosOdoo.Domain.Products;

namespace PosOdoo.Infrastructure.Odoo;

/// <summary>
/// Adaptador (Gateway) entre el contrato IPosErpGateway y el POS de Odoo 20 Community.
/// Mecanismo validado: pos.order/sync_from_ui por JSON-2 (ver docs/evidencias/bloque-b).
/// </summary>
public class OdooPosGateway(OdooJson2Client client, IOptions<OdooOptions> options) : IPosErpGateway
{
    static readonly string[] ProductFields =
        ["id", "name", "default_code", "barcode", "lst_price", "taxes_id", "available_in_pos", "sale_ok", "qty_available"];

    static readonly string[] OrderFields =
        ["id", "name", "pos_reference", "uuid", "state", "date_order", "amount_tax", "amount_total", "amount_paid", "session_id"];

    public async Task<IReadOnlyList<CatalogProduct>> SearchProducts(string? search, int limit, CancellationToken ct = default)
    {
        List<object> domain = [new object[] { "available_in_pos", "=", true }, new object[] { "sale_ok", "=", true }];
        if (search is not null)
        {
            domain.AddRange(["|", "|",
                new object[] { "name", "ilike", search },
                new object[] { "default_code", "ilike", search },
                new object[] { "barcode", "=", search }]);
        }
        return await ReadProducts(domain, limit, ct);
    }

    public async Task<IReadOnlyList<CatalogProduct>> GetProductsByIds(IEnumerable<int> ids, CancellationToken ct = default)
    {
        // Sin filtrar por available_in_pos: así el caso de uso puede decir POR QUÉ no se vende (P04).
        object[] domain = [new object[] { "id", "in", ids.ToArray() }];
        return await ReadProducts(domain, limit: 0, ct);
    }

    async Task<IReadOnlyList<CatalogProduct>> ReadProducts(IEnumerable<object> domain, int limit, CancellationToken ct)
    {
        var args = new Dictionary<string, object> { ["domain"] = domain, ["fields"] = ProductFields, ["order"] = "name asc" };
        if (limit > 0) args["limit"] = limit;

        var rows = (await client.Call("product.product", "search_read", args, ct)).EnumerateArray().ToList();
        var taxRates = await GetTaxRates(rows.SelectMany(r => r.GetIds("taxes_id")).Distinct().ToArray(), ct);

        return rows.Select(r =>
        {
            var taxIds = r.GetIds("taxes_id");
            return new CatalogProduct(
                r.GetInt("id"),
                r.GetText("name") ?? "",
                r.GetText("default_code"),
                r.GetText("barcode"),
                r.GetDecimal("lst_price"),
                taxIds,
                taxIds.Sum(id => taxRates.GetValueOrDefault(id)),
                r.GetBool("available_in_pos"),
                r.GetBool("sale_ok"),
                r.GetNullableDecimal("qty_available"));
        }).ToList();
    }

    /// <summary>Porcentaje de cada impuesto. Solo se suman impuestos porcentuales no incluidos en el precio,
    /// que es la configuración verificada (IVA 15 % (411, B)).</summary>
    async Task<Dictionary<int, decimal>> GetTaxRates(int[] taxIds, CancellationToken ct)
    {
        if (taxIds.Length == 0) return [];
        var rows = await client.Call("account.tax", "search_read", new
        {
            domain = new object[] { new object[] { "id", "in", taxIds } },
            fields = new[] { "id", "amount", "amount_type", "price_include" }
        }, ct);

        return rows.EnumerateArray()
            .Where(t => t.GetText("amount_type") == "percent" && !t.GetBool("price_include"))
            .ToDictionary(t => t.GetInt("id"), t => t.GetDecimal("amount"));
    }

    public async Task<PosSessionInfo?> GetActiveSession(CancellationToken ct = default)
    {
        int configId = options.Value.PosConfigId;
        var sessions = await client.Call("pos.session", "search_read", new
        {
            domain = new object[] { new object[] { "state", "=", "opened" }, new object[] { "config_id", "=", configId } },
            fields = new[] { "id", "name", "state", "config_id" },
            limit = 1
        }, ct);

        var session = sessions.EnumerateArray().FirstOrDefault();
        if (session.ValueKind != JsonValueKind.Object) return null;

        var config = (await client.Call("pos.config", "search_read", new
        {
            domain = new object[] { new object[] { "id", "=", configId } },
            fields = new[] { "id", "name", "payment_method_ids" }
        }, ct)).EnumerateArray().First();

        var methods = await client.Call("pos.payment.method", "search_read", new
        {
            domain = new object[] { new object[] { "id", "in", config.GetIds("payment_method_ids").ToArray() } },
            fields = new[] { "id", "name", "type" }
        }, ct);

        return new PosSessionInfo(
            session.GetInt("id"),
            session.GetText("name") ?? "",
            session.GetText("state") ?? "",
            configId,
            config.GetText("name") ?? "",
            methods.EnumerateArray()
                .Select(m => new PaymentMethodInfo(m.GetInt("id"), m.GetText("name") ?? "", m.GetText("type") ?? ""))
                .ToList());
    }

    public async Task<ErpSaleRecord?> FindSaleByKey(string idempotencyKey, CancellationToken ct = default)
    {
        var rows = await client.Call("pos.order", "search_read", new
        {
            domain = new object[] { new object[] { "uuid", "=", idempotencyKey } },
            fields = OrderFields,
            limit = 1
        }, ct);
        var row = rows.EnumerateArray().FirstOrDefault();
        return row.ValueKind == JsonValueKind.Object ? MapOrder(row) : null;
    }

    public async Task<ErpSaleRecord> RegisterSale(SaleRegistration registration, CancellationToken ct = default)
    {
        var sale = registration.Sale;
        var order = new Dictionary<string, object>
        {
            // El uuid de Odoo es la clave de idempotencia: Odoo ignora un segundo envío con el mismo uuid.
            ["uuid"] = sale.IdempotencyKey,
            ["session_id"] = registration.SessionId,
            ["partner_id"] = false,
            ["state"] = "paid",
            ["lines"] = sale.Lines.Select(l => new object[]
            {
                0, 0, new Dictionary<string, object>
                {
                    ["uuid"] = Guid.NewGuid().ToString(),
                    ["product_id"] = l.ProductId,
                    ["qty"] = l.Quantity,
                    ["price_unit"] = l.UnitPrice,
                    ["discount"] = l.DiscountPercent,
                    ["price_subtotal"] = l.Subtotal,
                    ["price_subtotal_incl"] = l.Total,
                    ["tax_ids"] = new object[] { new object[] { 6, 0, l.TaxIds.ToArray() } }
                }
            }).ToArray(),
            ["payment_ids"] = new object[]
            {
                new object[] { 0, 0, new Dictionary<string, object>
                {
                    ["uuid"] = Guid.NewGuid().ToString(),
                    ["payment_method_id"] = registration.PaymentMethodId,
                    ["amount"] = sale.Total
                } }
            },
            ["amount_tax"] = sale.Tax,
            ["amount_total"] = sale.Total,
            ["amount_paid"] = sale.Total,
            ["amount_return"] = 0
        };

        await client.Call("pos.order", "sync_from_ui", new { orders = new[] { order } }, ct);

        // Verificación: se lee la orden real en Odoo en lugar de confiar en la respuesta de sincronización (RF-12).
        ErpSaleRecord? saved;
        try
        {
            saved = await FindSaleByKey(sale.IdempotencyKey, ct);
        }
        catch (ErpRejectedException ex)
        {
            throw new ErpUnavailableException("No se pudo verificar la venta en Odoo.", requestMayHaveBeenProcessed: true, ex);
        }
        return saved ?? throw new ErpUnavailableException(
            "Odoo aceptó la petición pero la venta no aparece registrada.", requestMayHaveBeenProcessed: true);
    }

    public async Task<(IReadOnlyList<ErpSaleRecord> Items, int TotalCount)> SearchSales(int offset, int limit, CancellationToken ct = default)
    {
        object[] domain = [new object[] { "config_id", "=", options.Value.PosConfigId }];
        var rows = await client.Call("pos.order", "search_read", new
        {
            domain,
            fields = OrderFields,
            order = "date_order desc, id desc",
            offset,
            limit
        }, ct);
        var count = await client.Call("pos.order", "search_count", new { domain }, ct);
        return (rows.EnumerateArray().Select(MapOrder).ToList(), count.GetInt32());
    }

    public async Task<ErpSaleDetail?> GetSaleDetail(int id, CancellationToken ct = default)
    {
        var rows = await client.Call("pos.order", "search_read", new
        {
            domain = new object[] { new object[] { "id", "=", id } },
            fields = OrderFields
        }, ct);
        var row = rows.EnumerateArray().FirstOrDefault();
        if (row.ValueKind != JsonValueKind.Object) return null;

        var lines = await client.Call("pos.order.line", "search_read", new
        {
            domain = new object[] { new object[] { "order_id", "=", id } },
            fields = new[] { "product_id", "full_product_name", "qty", "price_unit", "discount", "price_subtotal", "price_subtotal_incl" }
        }, ct);

        var payments = await client.Call("pos.payment", "search_read", new
        {
            domain = new object[] { new object[] { "pos_order_id", "=", id } },
            fields = new[] { "payment_method_id", "amount" }
        }, ct);

        return new ErpSaleDetail(
            MapOrder(row),
            lines.EnumerateArray().Select(l =>
            {
                var product = l.GetMany2One("product_id");
                return new ErpSaleLine(product.Id, l.GetText("full_product_name") ?? product.Name,
                    l.GetDecimal("qty"), l.GetDecimal("price_unit"), l.GetDecimal("discount"),
                    l.GetDecimal("price_subtotal"), l.GetDecimal("price_subtotal_incl"));
            }).ToList(),
            payments.EnumerateArray()
                .Select(p => new ErpPayment(p.GetMany2One("payment_method_id").Name, p.GetDecimal("amount")))
                .ToList());
    }

    static ErpSaleRecord MapOrder(JsonElement o) => new(
        o.GetInt("id"),
        o.GetText("name") ?? "",
        o.GetText("pos_reference") ?? "",
        o.GetText("uuid") ?? "",
        o.GetText("state") ?? "",
        o.GetUtcDate("date_order"),
        o.GetDecimal("amount_tax"),
        o.GetDecimal("amount_total"),
        o.GetDecimal("amount_paid"),
        o.GetMany2One("session_id").Name);
}
