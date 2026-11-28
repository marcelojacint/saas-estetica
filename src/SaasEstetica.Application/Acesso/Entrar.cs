using SaasEstetica.Application.Comum;
using SaasEstetica.Application.Tenancy;

namespace SaasEstetica.Application.Acesso;

public sealed class Entrar(IContasDaEquipe contas, EmailDeConfirmacao confirmacao, ITenantContext tenant)
{
    // A mesma mensagem para e-mail inexistente e senha errada: não revela quem tem conta.
    public const string CredenciaisInvalidas = "E-mail ou senha incorretos.";
    public const string ContaBloqueada = "Muitas tentativas. Tente de novo em 15 minutos.";

    // Só aparece com a senha certa (spec 037, SC-005): quem não sabe a senha não descobre que a conta existe.
    public const string EmailNaoConfirmado =
        "Falta confirmar o seu e-mail. Enviamos um link para você, que vale por 48 horas. Se não encontrar, veja a caixa de spam.";

    public async Task<Resultado> ExecutarAsync(string? email, string? senha, bool manterConectada, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email))
            return Resultado.Falha("Email", "Informe o e-mail.");
        if (string.IsNullOrEmpty(senha))
            return Resultado.Falha("Senha", "Informe a senha.");

        return await contas.EntrarAsync(email.Trim(), senha, manterConectada, cancellationToken) switch
        {
            ResultadoDoLogin.Sucesso => Resultado.Ok(),
            ResultadoDoLogin.Bloqueado => Resultado.Falha(Notificacao.Geral, ContaBloqueada),
            ResultadoDoLogin.EmailNaoConfirmado => await PedirConfirmacao(email.Trim(), cancellationToken),
            _ => Resultado.Falha(Notificacao.Geral, CredenciaisInvalidas),
        };
    }

    // Manda um link novo (no máximo um a cada 5 minutos). A resposta é a mesma com ou sem envio.
    private async Task<Resultado> PedirConfirmacao(string email, CancellationToken cancellationToken)
    {
        var pedido = await contas.PedirConfirmacaoAsync(email, cancellationToken);
        if (pedido is not null)
        {
            var estabelecimento = tenant.Atual ?? throw new InvalidOperationException("Login fora de um estabelecimento.");
            try
            {
                await confirmacao.EnviarAsync(pedido, estabelecimento.Slug, estabelecimento.Nome, cancellationToken);
            }
            catch (FalhaNoEnvioDeEmailException)
            {
                // O EnvioDeEmailSmtp já registrou a falha; a próxima tentativa de login manda outro link.
            }
        }

        return Resultado.Falha(Notificacao.Geral, EmailNaoConfirmado);
    }
}

public sealed class Sair(IContasDaEquipe contas)
{
    public Task ExecutarAsync() => contas.SairAsync();
}
