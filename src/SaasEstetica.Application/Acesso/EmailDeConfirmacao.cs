namespace SaasEstetica.Application.Acesso;

/// <summary>O e-mail com o link que confirma o endereço da dona e libera o painel (spec 037).</summary>
public sealed class EmailDeConfirmacao(IEnvioDeEmail emails, IEnderecosDoProduto enderecos)
{
    /// <summary>Validade do link. O provedor do token do Identity usa o mesmo valor.</summary>
    public static readonly TimeSpan Validade = TimeSpan.FromHours(48);

    /// <summary>O login de uma conta sem confirmação manda no máximo um link por intervalo.</summary>
    public static readonly TimeSpan IntervaloEntreEnvios = TimeSpan.FromMinutes(5);

    public Task EnviarAsync(PedidoDeConfirmacao pedido, string slug, string nomeDoEstabelecimento, CancellationToken cancellationToken)
    {
        var link = enderecos.ConfirmarEmail(slug, pedido.UsuarioId, pedido.Token);
        var primeiroNome = pedido.Nome.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        var saudacao = primeiroNome is null ? "Olá!" : $"Olá, {primeiroNome}!";

        return emails.EnviarAsync(pedido.Email, $"{nomeDoEstabelecimento}: confirme seu e-mail para liberar o painel", $"""
            {saudacao}

            Seu espaço, {nomeDoEstabelecimento}, foi cadastrado com este e-mail. Para confirmar que o e-mail é seu
            e liberar o painel, abra o link abaixo. Ele vale por {Validade.TotalHours} horas.

            {link}

            Se não foi você que fez esse cadastro, ignore este e-mail. Sem a confirmação, ninguém entra no painel.
            """, cancellationToken);
    }
}
