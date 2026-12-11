using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace MaaChhatralaya.IntegrationTests;

public sealed record CapturedLogEntry(
    LogLevel Level,
    EventId EventId,
    string Message,
    IReadOnlyDictionary<string, object?> Properties,
    Exception? Exception)
{
    public object? this[string property] =>
        Properties.TryGetValue(property, out var value) ? value : null;
}

// Records structured log events so tests can assert monitoring signals.
public sealed class CapturingLogger<T> : ILogger<T>
{
    private readonly ConcurrentQueue<CapturedLogEntry> _entries = new();

    public IReadOnlyList<CapturedLogEntry> Entries => _entries.ToArray();

    public IReadOnlyList<CapturedLogEntry> For(EventId eventId) =>
        Entries.Where(entry => entry.EventId.Id == eventId.Id &&
                               entry.EventId.Name == eventId.Name).ToArray();

    // Some events (request completion, background workers) are written after the
    // client has already received its response.
    public async Task<IReadOnlyList<CapturedLogEntry>> WaitForAsync(
        EventId eventId,
        Func<CapturedLogEntry, bool>? predicate = null,
        int count = 1)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (true)
        {
            var matches = For(eventId).Where(predicate ?? (_ => true)).ToArray();
            if (matches.Length >= count || DateTime.UtcNow > deadline)
            {
                return matches;
            }

            await Task.Delay(20);
        }
    }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        var properties = state is IEnumerable<KeyValuePair<string, object?>> pairs
            ? pairs.ToDictionary(pair => pair.Key, pair => pair.Value)
            : new Dictionary<string, object?>();
        _entries.Enqueue(new CapturedLogEntry(
            logLevel, eventId, formatter(state, exception), properties, exception));
    }
}
