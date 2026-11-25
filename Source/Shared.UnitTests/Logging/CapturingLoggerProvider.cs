using Microsoft.Extensions.Logging;

namespace Shared.UnitTests.Logging;

// Keeps every log line with the scope values active when it was written.
public sealed class CapturingLoggerProvider : ILoggerProvider, ISupportExternalScope
{
    private IExternalScopeProvider scopes = new LoggerExternalScopeProvider();

    public List<(string Message, Dictionary<string, object?> Scope)> Lines { get; } = [];

    public ILogger CreateLogger(string categoryName) => new Logger(this);

    public void SetScopeProvider(IExternalScopeProvider scopeProvider) => scopes = scopeProvider;

    public void Dispose() { }

    // The scope value of the line containing text; null when the line has none.
    public object? ScopeOf(string text, string key) =>
        Lines.Where(line => line.Message.Contains(text)).Select(line => line.Scope.GetValueOrDefault(key)).FirstOrDefault();

    private sealed class Logger(CapturingLoggerProvider provider) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => provider.scopes.Push(state);

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var scope = new Dictionary<string, object?>();
            provider.scopes.ForEachScope(
                (value, values) =>
                {
                    if (value is IEnumerable<KeyValuePair<string, object>> pairs)
                    {
                        foreach (var (key, item) in pairs)
                        {
                            values[key] = item;
                        }
                    }
                },
                scope
            );

            lock (provider.Lines)
            {
                provider.Lines.Add((formatter(state, exception), scope));
            }
        }
    }
}
