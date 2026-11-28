using SaasEstetica.Application.Comum;
using SaasEstetica.Application.Tenancy;

namespace SaasEstetica.Application.Acesso;

public sealed class PedirRecuperacaoDeSenha(
    IContasDaEquipe contas, IEnvioDeEmail emails, IEnderecosDoProduto enderecos, ITenantContext tenant)
{
    /// <summary>A resposta é a mesma com ou sem conta: a tela não revela quem está cadastrado.</summary>
    public const string Confirmacao = "Se o e-mail estiver cadastrado, você vai receber um link para criar uma senha nova.";

    public async Task<Resultado> ExecutarAsync(string? email, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email))
            return Resultado.Falha("Email", "Informe o e-mail.");

        var pedido = await contas.PedirRecuperacaoAsync(email.Trim(), cancellationToken);
        if (pedido is null)
            return Resultado.Ok();

        var estabelecimento = tenant.Atual
            ?? throw new InvalidOperationException("Recuperação de senha fora de um estabelecimento.");
        var link = enderecos.NovaSenha(estabelecimento.Slug, pedido.UsuarioId, pedido.Token);

        await emails.EnviarAsync(pedido.Email, $"Crie uma senha nova para o {estabelecimento.Nome}", $"""
            Olá!

            Recebemos um pedido para criar uma senha nova para a sua conta no painel do {estabelecimento.Nome}.
            Para criar, abra o link abaixo. Ele vale por 1 hora e funciona uma vez só.

            {link}

            Se não foi você que pediu, pode ignorar este e-mail: a sua senha atual continua valendo.
            """, cancellationToken);

        return Resultado.Ok();
    }
}

public sealed class RedefinirSenha(IContasDaEquipe contas)
{
    public const string LinkInvalido = "Este link expirou ou já foi usado. Peça um novo.";

    public async Task<Resultado> ExecutarAsync(Guid usuarioId, string? token, string? senha, string? confirmacao, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(senha))
            return Resultado.Falha("Senha", "Informe a senha nova.");
        if (senha != confirmacao)
            return Resultado.Falha("Confirmacao", "As senhas não são iguais.");
        if (string.IsNullOrEmpty(token))
            return Resultado.Falha(Notificacao.Geral, LinkInvalido);

        return await contas.RedefinirSenhaAsync(usuarioId, token, senha, cancellationToken) switch
        {
            ResultadoDaRedefinicao.Sucesso => Resultado.Ok(),
            ResultadoDaRedefinicao.SenhaCurta => Resultado.Falha("Senha", "A senha precisa ter pelo menos 8 caracteres."),
            ResultadoDaRedefinicao.SenhaIgualAoEmail => Resultado.Falha("Senha", "A senha não pode ser igual ao e-mail."),
            _ => Resultado.Falha(Notificacao.Geral, LinkInvalido),
        };
    }
}
