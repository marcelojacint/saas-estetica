using SaasEstetica.Application.Comum;

namespace SaasEstetica.Application.Acesso;

public sealed class Entrar(IContasDaEquipe contas)
{
    // A mesma mensagem para e-mail inexistente e senha errada: não revela quem tem conta.
    public const string CredenciaisInvalidas = "E-mail ou senha incorretos.";
    public const string ContaBloqueada = "Muitas tentativas. Tente de novo em 15 minutos.";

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
            _ => Resultado.Falha(Notificacao.Geral, CredenciaisInvalidas),
        };
    }
}

public sealed class Sair(IContasDaEquipe contas)
{
    public Task ExecutarAsync() => contas.SairAsync();
}
