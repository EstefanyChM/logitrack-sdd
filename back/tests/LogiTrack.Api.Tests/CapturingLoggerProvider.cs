using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace LogiTrack.Api.Tests;

public sealed class CapturingLoggerProvider : ILoggerProvider
{
    private readonly ConcurrentQueue<string> _entries = new();

    public IReadOnlyList<string> Entries => _entries.ToArray();

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(_entries);

    public void Dispose()
    {
    }

    private sealed class CapturingLogger(ConcurrentQueue<string> entries) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var message = formatter(state, exception);
            var structuredState = state is IEnumerable<KeyValuePair<string, object?>> properties
                ? string.Join(" ", properties.Select(property => $"{property.Key}={property.Value}"))
                : state?.ToString();
            entries.Enqueue($"{message} {structuredState} {exception}");
        }
    }
}
