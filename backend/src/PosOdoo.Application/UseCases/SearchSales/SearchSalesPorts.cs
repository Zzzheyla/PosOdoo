namespace PosOdoo.Application.UseCases.SearchSales;

public interface ISearchSalesInputPort
{
    Task Handle(SalesSearchDto request, CancellationToken ct = default);
}

public interface ISearchSalesOutputPort
{
    PagedResultDto<SaleSummaryDto>? Result { get; }
    Task Handle(IReadOnlyList<ErpSaleRecord> sales, int page, int pageSize, int totalCount, bool totalIsCapped = false);
}

/// <summary>
/// RF-13: historial de ventas registradas en Odoo, con filtros segmentados (estado, periodo, cajero) y texto.
/// El cajero solo ve sus propias ventas; el administrador ve todas y puede filtrar por cajero.
/// </summary>
internal class SearchSalesInteractor(IPosErpGateway gateway, ICurrentUser currentUser, ISearchSalesOutputPort outputPort)
    : ISearchSalesInputPort
{
    public static readonly string[] States = ["draft", "paid", "done", "invoiced", "cancel"];
    public const int MaxNumberLength = 30;
    public const int MaxCustomerLength = 60;
    public const int MaxIdentificationLength = 20;

    public async Task Handle(SalesSearchDto request, CancellationToken ct = default)
    {
        int page = request.Page < 1 ? 1 : request.Page;
        int pageSize = request.PageSize is < 1 or > 100 ? 20 : request.PageSize;

        string? state = Clean(request.State)?.ToLowerInvariant();
        if (state is not null && !States.Contains(state))
            throw new ValidationException("state", "El estado debe ser draft, paid, done, invoiced o cancel.");

        var errors = new List<ValidationError>();
        string? number = Check(request.Number, "number", MaxNumberLength, c => c is >= '0' and <= '9',
            "El número de orden", "números", errors);
        string? customer = Check(request.Customer, "customer", MaxCustomerLength,
            c => char.IsLetter(c) || c == ' ',
            "El nombre del cliente", "letras y espacios", errors);
        string? identification = Check(request.Identification, "identification", MaxIdentificationLength,
            c => c is >= '0' and <= '9' or >= 'A' and <= 'Z' or >= 'a' and <= 'z', "La identificación", "letras y números", errors);
        if (errors.Count > 0) throw new ValidationException(errors);

        DateTime? from = request.From?.ToUniversalTime();

        int? cashier = currentUser.IsManager ? request.CashierId : currentUser.UserId;

        var result = await gateway.SearchSales((page - 1) * pageSize, pageSize,
            new SalesQuery(cashier, state, from, number, customer, identification,
                currentUser.IsManager ? request.RegisterId : null), ct);
        await outputPort.Handle(result.Items, page, pageSize, result.TotalCount, result.TotalIsCapped);
    }

    static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    static string? Check(string? value, string field, int max, Func<char, bool> allowed, string label, string chars,
        List<ValidationError> errors)
    {
        string? text = Clean(value);
        if (text is null) return null;
        if (text.Length > max)
            errors.Add(new(field, $"{label} admite como máximo {max} caracteres."));
        else if (!text.All(allowed))
            errors.Add(new(field, $"{label} solo admite {chars}."));
        return text;
    }
}
