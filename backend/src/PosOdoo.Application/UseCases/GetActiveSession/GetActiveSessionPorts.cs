namespace PosOdoo.Application.UseCases.GetActiveSession;

public interface IGetActiveSessionInputPort
{
    Task Handle(CancellationToken ct = default);
}

public interface IGetActiveSessionOutputPort
{
    PosSessionDto? Session { get; }
    Task Handle(PosSessionInfo session);
}
