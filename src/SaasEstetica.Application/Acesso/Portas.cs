namespace SaasEstetica.Application.Acesso;

public enum ResultadoDoLogin
{
    Sucesso,
    Recusado,
    Bloqueado,
}

public enum ResultadoDaRedefinicao
{
    Sucesso,
    LinkInvalido,
    SenhaCurta,
    SenhaIgualAoEmail,
}

public sealed record PedidoDeRecuperacao(Guid UsuarioId, string Email, string Token);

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
}

public interface IEnvioDeEmail
{
    Task EnviarAsync(string para, string assunto, string texto, CancellationToken cancellationToken);
}

/// <summary>Endereços absolutos do produto, montados com a URL base configurada (nunca com o host da requisição).</summary>
public interface IEnderecosDoProduto
{
    string NovaSenha(string slug, Guid usuarioId, string token);
}
