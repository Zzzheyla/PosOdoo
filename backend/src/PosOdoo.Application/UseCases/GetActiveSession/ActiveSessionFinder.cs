namespace PosOdoo.Application.UseCases.GetActiveSession;

/// <summary>
/// Caja del usuario autenticado. Cada cajero vende en la caja que el administrador le asignó en Odoo; si se la quitan
/// o se la pasan a otra persona, deja de poder vender ahí (se consulta a Odoo en cada operación).
/// </summary>
internal class ActiveSessionFinder(IPosErpGateway gateway, ICurrentUser currentUser)
{
    public async Task<PosSessionInfo> Find(string whenClosed, CancellationToken ct = default)
    {
        var register = await gateway.GetCashRegister(currentUser.UserId, ct)
            ?? throw new PosSessionUnavailableException(
                "No tiene una caja asignada. Pídale al administrador que le asigne una en Odoo.");

        var session = await gateway.GetActiveSession(register.Id, ct);
        if (session is null || !session.IsOpened)
            throw new PosSessionUnavailableException($"La caja \"{register.Name}\" no tiene una sesión abierta. {whenClosed}");
        return session;
    }
}
