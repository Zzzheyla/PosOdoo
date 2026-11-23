using PosOdoo.Application.Documents;
using PosOdoo.Application.UseCases.GetSaleDetail;

namespace PosOdoo.Application.UseCases.GetSalePdf;

public interface IGetSalePdfInputPort
{
    Task Handle(int id, CancellationToken ct = default);
}

public interface IGetSalePdfOutputPort
{
    SalePdfDto? Pdf { get; }
    Task Handle(ErpSaleDetail sale, byte[] content);
}

/// <summary>PDF imprimible de una venta, con los datos que Odoo tiene registrados. Mismos permisos que el detalle.</summary>
internal class GetSalePdfInteractor(IPosErpGateway gateway, ICurrentUser currentUser, ISalePdfGenerator generator,
    IGetSalePdfOutputPort outputPort) : IGetSalePdfInputPort
{
    public async Task Handle(int id, CancellationToken ct = default)
    {
        var sale = await SaleAccess.Load(gateway, currentUser, id, ct);
        await outputPort.Handle(sale, generator.Generate(sale));
    }
}
