using PosOdoo.Application.Idempotency;

namespace PosOdoo.UnitTests.Fakes;

public class FakeIdempotencyStore : IIdempotencyStore
{
    public Dictionary<string, IdempotencyEntry> Entries { get; } = [];
    readonly SemaphoreSlim Gate = new(1, 1);

    public async Task<IAsyncDisposable> Lock(string key, CancellationToken ct = default)
    {
        await Gate.WaitAsync(ct);
        return new Releaser(Gate);
    }

    public Task<IdempotencyEntry?> Get(string key, CancellationToken ct = default) =>
        Task.FromResult(Entries.GetValueOrDefault(key));

    public Task Save(IdempotencyEntry entry, CancellationToken ct = default)
    {
        Entries[entry.Key] = entry;
        return Task.CompletedTask;
    }

    public Task Remove(string key, CancellationToken ct = default)
    {
        Entries.Remove(key);
        return Task.CompletedTask;
    }

    sealed class Releaser(SemaphoreSlim gate) : IAsyncDisposable
    {
        public ValueTask DisposeAsync() { gate.Release(); return ValueTask.CompletedTask; }
    }
}
