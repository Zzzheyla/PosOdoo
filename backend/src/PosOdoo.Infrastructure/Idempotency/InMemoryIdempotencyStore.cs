using System.Collections.Concurrent;
using PosOdoo.Application.Idempotency;

namespace PosOdoo.Infrastructure.Idempotency;

/// <summary>
/// Almacén en memoria de claves de idempotencia, con un candado por clave.
/// Si la API se reinicia se pierde, pero no hay riesgo: el caso de uso consulta a Odoo
/// por uuid antes de enviar, y Odoo además tiene la restricción unique(uuid).
/// Para varias instancias de la API se reemplazaría por Redis o una tabla, sin tocar Application.
/// </summary>
public class InMemoryIdempotencyStore : IIdempotencyStore
{
    readonly ConcurrentDictionary<string, IdempotencyEntry> Entries = new();
    readonly ConcurrentDictionary<string, SemaphoreSlim> Locks = new();

    public async Task<IAsyncDisposable> Lock(string key, CancellationToken ct = default)
    {
        var semaphore = Locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(ct);
        return new Releaser(semaphore);
    }

    public Task<IdempotencyEntry?> Get(string key, CancellationToken ct = default) =>
        Task.FromResult(Entries.TryGetValue(key, out var entry) ? entry : null);

    public Task Save(IdempotencyEntry entry, CancellationToken ct = default)
    {
        Entries[entry.Key] = entry;
        return Task.CompletedTask;
    }

    public Task Remove(string key, CancellationToken ct = default)
    {
        Entries.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    sealed class Releaser(SemaphoreSlim semaphore) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            semaphore.Release();
            return ValueTask.CompletedTask;
        }
    }
}
