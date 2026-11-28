using System.Collections.Concurrent;
using SaasEstetica.Application.Acesso;

namespace SaasEstetica.IntegrationTests.Infraestrutura;

public sealed record EmailEnviado(string Para, string Assunto, string Texto);

/// <summary>Guarda os e-mails no lugar do SMTP, para o teste ler o link de recuperação.</summary>
public sealed class CaixaDeEmailFalsa : IEnvioDeEmail
{
    private readonly ConcurrentQueue<EmailEnviado> _enviados = new();

    public IReadOnlyList<EmailEnviado> Enviados => [.. _enviados];

    /// <summary>Faz o envio falhar como um SMTP fora do ar.</summary>
    public bool ForaDoAr { get; set; }

    public Task EnviarAsync(string para, string assunto, string texto, CancellationToken cancellationToken)
    {
        if (ForaDoAr)
            throw new FalhaNoEnvioDeEmailException("SMTP fora do ar (teste).", new IOException("Conexão recusada."));
        _enviados.Enqueue(new EmailEnviado(para, assunto, texto));
        return Task.CompletedTask;
    }
}
