using PosOdoo.Application.Discounts;

namespace PosOdoo.Application.UseCases.PendingSales;

public record QuoteRequest(IReadOnlyList<RegisterSaleLineDto>? Lines, string? DiscountCode = null);

public record QuoteLineDto(int ProductId, decimal DiscountPercent, decimal DiscountAmount, decimal Total);

/// <summary>
/// Cotización con las mismas políticas de descuento que el cobro. <c>DiscountMessage</c> explica por qué
/// no aplica un descuento (por ejemplo, no llega al monto mínimo); en ese caso los totales van sin descuento.
/// <c>UniformPercent</c> es el porcentaje cuando todas las líneas reciben el mismo (null si varía por línea).
/// </summary>
public record QuoteDto(
    decimal Gross, decimal DiscountAmount, decimal Subtotal, decimal Tax, decimal Total,
    string DiscountCode, decimal? UniformPercent, string? DiscountMessage, IReadOnlyList<QuoteLineDto> Lines);

public interface ISaleQuoteService
{
    Task<QuoteDto> Quote(QuoteRequest request, CancellationToken ct = default);
}

internal class SaleQuoteService(IPosErpGateway gateway, DiscountPolicyCatalog discountCatalog) : ISaleQuoteService
{
    public async Task<QuoteDto> Quote(QuoteRequest request, CancellationToken ct = default)
    {
        var lines = request.Lines ?? [];
        if (lines.Count == 0 || lines.Count > 200 || lines.Any(l => l.ProductId <= 0 || l.Quantity <= 0 || l.Quantity > 10_000
                || l.Quantity != decimal.Truncate(l.Quantity)))
            throw new ValidationException("Lines", "La cotización necesita productos con cantidades enteras entre 1 y 10 000.");

        var policy = discountCatalog.Find(request.DiscountCode)
            ?? throw new ValidationException("DiscountCode", $"El descuento \"{request.DiscountCode}\" no existe o no está autorizado.");

        var products = (await gateway.GetProductsByIds(lines.Select(l => l.ProductId).Distinct(), ct)).ToDictionary(p => p.Id);
        var sale = new SaleAggregate(Guid.NewGuid().ToString("D"));
        foreach (var line in lines)
        {
            if (!products.TryGetValue(line.ProductId, out var product))
                throw new ValidationException("Lines", $"El producto {line.ProductId} no existe en Odoo.");
            try { sale.AddLine(product, line.Quantity); }
            catch (DomainException ex) { throw new ValidationException(ex.PropertyName, ex.Message); }
        }

        string? message = null;
        var evaluation = policy.Evaluate(sale);
        if (evaluation.IsAllowed) sale.ApplyDiscount(policy.Code, evaluation);
        else message = evaluation.RejectionReason;

        var quoteLines = sale.Lines.Select(l => new QuoteLineDto(l.ProductId, l.DiscountPercent, l.DiscountAmount, l.Total)).ToList();
        var percents = quoteLines.Select(l => l.DiscountPercent).Distinct().ToList();
        decimal? uniform = percents.Count == 1 && percents[0] > 0 ? percents[0] : null;
        return new QuoteDto(sale.GrossAmount, sale.DiscountAmount, sale.Subtotal, sale.Tax, sale.Total,
            policy.Code, uniform, message, quoteLines);
    }
}
