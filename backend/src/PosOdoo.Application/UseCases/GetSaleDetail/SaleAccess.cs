namespace PosOdoo.Application.UseCases.GetSaleDetail;

/// <summary>Regla compartida por el detalle y el PDF: un cajero solo accede a las ventas que él registró.</summary>
internal static class SaleAccess
{
    public static async Task<ErpSaleDetail> Load(IPosErpGateway gateway, ICurrentUser currentUser, int id, CancellationToken ct)
    {
        if (id <= 0)
            throw new ValidationException("id", "El identificador de la venta no es válido.");

        var detail = await gateway.GetSaleDetail(id, ct)
            ?? throw new NotFoundException($"No existe la venta con id {id} en Odoo.");

        if (!currentUser.IsManager && detail.Header.CashierUserId != currentUser.UserId)
            throw new ForbiddenException("Solo puede consultar las ventas que usted registró.");

        return detail;
    }
}
