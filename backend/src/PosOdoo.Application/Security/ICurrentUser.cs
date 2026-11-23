namespace PosOdoo.Application.Security;

/// <summary>
/// Usuario autenticado de la petición actual (puerto). La implementación lee el JWT en WebApi;
/// los casos de uso solo conocen este contrato.
/// </summary>
public interface ICurrentUser
{
    int UserId { get; }
    string Name { get; }
    PosRole Role { get; }
    bool IsManager => Role == PosRole.Manager;
}
