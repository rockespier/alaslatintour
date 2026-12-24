using System.Collections.Concurrent;

namespace AlasApp.Infrastructure.WordPress;

/// <summary>
/// Singleton cache for WordPress article reads. WordPress answers in 1.5-6 s and the SSR waits for it on
/// every home render, so reads are served from memory: fresh for <see cref="FreshFor"/>, then served stale
/// while one background load refreshes them (stale-while-revalidate), up to <see cref="MaxStale"/>. Past that
/// a read waits for WordPress, and still falls back to the last good copy if WordPress fails.
/// </summary>
public sealed class WordPressArticleCache(TimeProvider time)
{
    public static readonly TimeSpan FreshFor = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan MaxStale = TimeSpan.FromHours(24);

    private readonly ConcurrentDictionary<string, Entry> _entries = new();
    private readonly ConcurrentDictionary<string, Task<object?>> _inFlight = new();
    private int _generation;

    public async Task<T> GetOrAddAsync<T>(string key, Func<CancellationToken, Task<T>> load, CancellationToken cancellationToken)
    {
        var found = _entries.TryGetValue(key, out var entry);
        if (found)
        {
            var age = time.GetUtcNow() - entry!.StoredAt;
            if (age < FreshFor)
            {
                return (T)entry.Value!;
            }

            if (age < MaxStale)
            {
                var refresh = LoadOnce(key, load);
                _ = refresh.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
                return (T)entry.Value!;
            }
        }

        try
        {
            return (T)(await LoadOnce(key, load).WaitAsync(cancellationToken))!;
        }
        catch (Exception) when (found && !cancellationToken.IsCancellationRequested)
        {
            // WordPress unreachable: keep serving the last good copy.
            return (T)entry!.Value!;
        }
    }

    /// <summary>Drops every cached read; the next ones go to WordPress. Called after a write.</summary>
    public void Invalidate()
    {
        Interlocked.Increment(ref _generation);
        _entries.Clear();
    }

    /// <summary>One load per key at a time: the load is registered before it starts and unregistered
    /// before its task completes, so a finished load can never be handed out again.</summary>
    private Task<object?> LoadOnce<T>(string key, Func<CancellationToken, Task<T>> load)
    {
        while (true)
        {
            if (_inFlight.TryGetValue(key, out var running))
            {
                return running;
            }

            var completion = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
            if (_inFlight.TryAdd(key, completion.Task))
            {
                _ = RunAsync(key, load, completion);
                return completion.Task;
            }
        }
    }

    private async Task RunAsync<T>(string key, Func<CancellationToken, Task<T>> load, TaskCompletionSource<object?> completion)
    {
        var generation = Volatile.Read(ref _generation);
        try
        {
            // Not tied to the caller's request: a disconnecting visitor must not cancel the shared load.
            object? value = await load(CancellationToken.None);
            if (generation == Volatile.Read(ref _generation))
            {
                _entries[key] = new Entry(value, time.GetUtcNow());
            }

            _inFlight.TryRemove(new KeyValuePair<string, Task<object?>>(key, completion.Task));
            completion.SetResult(value);
        }
        catch (Exception error)
        {
            _inFlight.TryRemove(new KeyValuePair<string, Task<object?>>(key, completion.Task));
            completion.SetException(error);
        }
    }

    private sealed record Entry(object? Value, DateTimeOffset StoredAt);
}
