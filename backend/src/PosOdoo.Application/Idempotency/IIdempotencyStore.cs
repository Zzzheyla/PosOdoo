namespace PosOdoo.Application.Idempotency;

public enum IdempotencyStatus { InProgress, Uncertain, Completed }

public record IdempotencyEntry(string Key, string RequestFingerprint, IdempotencyStatus Status, RegisterSaleResultDto? Result = null);

/// <summary>
/// Registro de operaciones por clave de idempotencia (patrón Idempotency Key).
/// Es el único dato propio que guarda la API: no duplica datos del ERP.
/// </summary>
public interface IIdempotencyStore
{
    /// <summary>Exclusión mutua por clave: dos peticiones con la misma clave no se procesan a la vez.</summary>
    Task<IAsyncDisposable> Lock(string key, CancellationToken ct = default);
    Task<IdempotencyEntry?> Get(string key, CancellationToken ct = default);
    Task Save(IdempotencyEntry entry, CancellationToken ct = default);
    Task Remove(string key, CancellationToken ct = default);
}
