namespace PosOdoo.Application.UseCases.GetCashiers;

public interface IGetCashiersInputPort
{
    Task Handle(CancellationToken ct = default);
}

public interface IGetCashiersOutputPort
{
    IReadOnlyList<CashierDto> Cashiers { get; }
    Task Handle(IEnumerable<DirectoryUser> users);
}

/// <summary>Lista de usuarios del POS, para que el administrador filtre ventas por cajero.</summary>
internal class GetCashiersInteractor(IUserDirectory directory, ICurrentUser currentUser, IGetCashiersOutputPort outputPort)
    : IGetCashiersInputPort
{
    public async Task Handle(CancellationToken ct = default)
    {
        if (!currentUser.IsManager)
            throw new ForbiddenException("Solo el administrador puede consultar la lista de cajeros.");
        await outputPort.Handle(await directory.GetPosUsers(ct));
    }
}
