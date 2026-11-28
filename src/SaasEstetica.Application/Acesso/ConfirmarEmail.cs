using SaasEstetica.Application.Comum;

namespace SaasEstetica.Application.Acesso;

/// <summary>O link do e-mail de confirmação (spec 037, FR-016). Confirma o e-mail e não abre sessão.</summary>
public sealed class ConfirmarEmail(IContasDaEquipe contas)
{
    public const string LinkInvalido = "Este link de confirmação não vale mais. Entre com o seu e-mail e a sua senha para receber outro.";

    public async Task<Resultado> ExecutarAsync(Guid usuarioId, string? token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(token) || !await contas.ConfirmarEmailAsync(usuarioId, token, cancellationToken))
            return Resultado.Falha(Notificacao.Geral, LinkInvalido);
        return Resultado.Ok();
    }
}
