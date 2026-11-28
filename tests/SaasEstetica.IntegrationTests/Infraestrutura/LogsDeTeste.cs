using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace SaasEstetica.IntegrationTests.Infraestrutura;

public sealed record RegistroDeLog(string Categoria, LogLevel Nivel, EventId Evento, string Mensagem);

/// <summary>
/// Guarda o que a aplicação registra em log, para o teste conferir. Uma fábrica só para todos os testes:
/// o EF cria um provedor interno por fábrica de log, e criar muitos gera aviso.
/// </summary>
public sealed class LogsDeTeste : ILoggerProvider
{
    private static readonly LogsDeTeste Instancia = new();

    public static ILoggerFactory Fabrica { get; } = LoggerFactory.Create(b => b.AddProvider(Instancia));

    public static IEnumerable<RegistroDeLog> Registros => Instancia._registros;

    private readonly ConcurrentQueue<RegistroDeLog> _registros = new();

    public ILogger CreateLogger(string categoryName) => new Coletor(categoryName, _registros);

    public void Dispose()
    {
    }

    private sealed class Coletor(string categoria, ConcurrentQueue<RegistroDeLog> registros) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            registros.Enqueue(new RegistroDeLog(categoria, logLevel, eventId, formatter(state, exception)));
    }
}
