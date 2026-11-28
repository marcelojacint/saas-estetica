namespace SaasEstetica.Application.Acesso;

public enum ResultadoDoLogin
{
    Sucesso,
    Recusado,
    Bloqueado,

    /// <summary>Senha certa, mas o e-mail ainda não foi confirmado: não abre sessão (spec 037).</summary>
    EmailNaoConfirmado,
}

public enum ResultadoDaRedefinicao
{
    Sucesso,
    LinkInvalido,
    SenhaCurta,
    SenhaIgualAoEmail,
}

public sealed record PedidoDeRecuperacao(Guid UsuarioId, string Email, string Token);

/// <summary>Token para o link de confirmação do e-mail, com o que o e-mail precisa mostrar.</summary>
public sealed record PedidoDeConfirmacao(Guid UsuarioId, string Email, string Nome, string Token);

/// <summary>
/// Contas da equipe do estabelecimento atual (o tenant da requisição). Quem implementa é o Identity, na
/// Infrastructure; os resultados não trazem texto de tela, que fica nos casos de uso.
/// </summary>
public interface IContasDaEquipe
{
    Task<ResultadoDoLogin> EntrarAsync(string email, string senha, bool manterConectada, CancellationToken cancellationToken);

    Task SairAsync();

    /// <summary>Gera o token de recuperação, ou nada se o e-mail não tem conta no estabelecimento.</summary>
    Task<PedidoDeRecuperacao?> PedirRecuperacaoAsync(string email, CancellationToken cancellationToken);

    Task<ResultadoDaRedefinicao> RedefinirSenhaAsync(Guid usuarioId, string token, string novaSenha, CancellationToken cancellationToken);

    /// <summary>A sessão continua valendo enquanto o carimbo de segurança da conta for o mesmo da hora do login.</summary>
    Task<bool> SessaoValidaAsync(Guid usuarioId, string carimbo, CancellationToken cancellationToken);

    /// <summary>
    /// Token novo para o link de confirmação, ou nada: conta inexistente, já confirmada ou com link enviado há menos
    /// de <see cref="EmailDeConfirmacao.IntervaloEntreEnvios"/>. Registra o envio.
    /// </summary>
    Task<PedidoDeConfirmacao?> PedirConfirmacaoAsync(string email, CancellationToken cancellationToken);

    /// <summary>Confirma o e-mail pelo token do link. Falso se a conta não existe neste estabelecimento ou o token não vale.</summary>
    Task<bool> ConfirmarEmailAsync(Guid usuarioId, string token, CancellationToken cancellationToken);
}

public interface IEnvioDeEmail
{
    /// <exception cref="FalhaNoEnvioDeEmailException">O servidor de envio está fora do ar ou recusou a mensagem.</exception>
    Task EnviarAsync(string para, string assunto, string texto, CancellationToken cancellationToken);
}

/// <summary>
/// O e-mail não chegou ao servidor de envio. É falha de infraestrutura; quem já gravou algo antes de enviar
/// (como o cadastro) decide se segue sem o e-mail.
/// </summary>
public sealed class FalhaNoEnvioDeEmailException(string mensagem, Exception causa) : Exception(mensagem, causa);

/// <summary>Endereços absolutos do produto, montados com a URL base configurada (nunca com o host da requisição).</summary>
public interface IEnderecosDoProduto
{
    string NovaSenha(string slug, Guid usuarioId, string token);

    string ConfirmarEmail(string slug, Guid usuarioId, string token);
}
