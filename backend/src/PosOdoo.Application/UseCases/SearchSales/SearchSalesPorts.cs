namespace PosOdoo.Application.UseCases.SearchSales;

public interface ISearchSalesInputPort
{
    Task Handle(int page, int pageSize, CancellationToken ct = default);
}

public interface ISearchSalesOutputPort
{
    PagedResultDto<SaleSummaryDto>? Result { get; }
    Task Handle(IReadOnlyList<ErpSaleRecord> sales, int page, int pageSize, int totalCount);
}

/// <summary>RF-13: historial de ventas registradas en Odoo.</summary>
internal class SearchSalesInteractor(IPosErpGateway gateway, ISearchSalesOutputPort outputPort)
    : ISearchSalesInputPort
{
    public async Task Handle(int page, int pageSize, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize is < 1 or > 100) pageSize = 20;

        var (items, total) = await gateway.SearchSales((page - 1) * pageSize, pageSize, ct);
        await outputPort.Handle(items, page, pageSize, total);
    }
}
