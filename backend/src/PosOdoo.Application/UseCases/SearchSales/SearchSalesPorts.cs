namespace PosOdoo.Application.UseCases.SearchSales;

public interface ISearchSalesInputPort
{
    /// <param name="cashierUserId">Filtro opcional por cajero (solo lo puede usar el administrador).</param>
    Task Handle(int page, int pageSize, int? cashierUserId = null, CancellationToken ct = default);
}

public interface ISearchSalesOutputPort
{
    PagedResultDto<SaleSummaryDto>? Result { get; }
    Task Handle(IReadOnlyList<ErpSaleRecord> sales, int page, int pageSize, int totalCount);
}

/// <summary>
/// RF-13: historial de ventas registradas en Odoo.
/// El cajero solo ve sus propias ventas; el administrador ve todas y puede filtrar por cajero.
/// </summary>
internal class SearchSalesInteractor(IPosErpGateway gateway, ICurrentUser currentUser, ISearchSalesOutputPort outputPort)
    : ISearchSalesInputPort
{
    public async Task Handle(int page, int pageSize, int? cashierUserId = null, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize is < 1 or > 100) pageSize = 20;

        int? filter = currentUser.IsManager ? cashierUserId : currentUser.UserId;

        var (items, total) = await gateway.SearchSales((page - 1) * pageSize, pageSize, filter, ct);
        await outputPort.Handle(items, page, pageSize, total);
    }
}
