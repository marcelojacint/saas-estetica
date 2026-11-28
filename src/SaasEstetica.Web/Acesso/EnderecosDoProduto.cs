using Microsoft.Extensions.Options;
using SaasEstetica.Application.Acesso;
using SaasEstetica.Web.Configuracao;

namespace SaasEstetica.Web.Acesso;

/// <summary>
/// Monta os links que saem por e-mail com a URL base configurada (Produto:UrlBase). Usar o host da
/// requisição deixaria um atacante fazer o e-mail apontar para o site dele.
/// </summary>
public sealed class EnderecosDoProduto(IOptions<ProdutoOptions> produto) : IEnderecosDoProduto
{
    public string NovaSenha(string slug, Guid usuarioId, string token) =>
        $"{UrlBase()}/{Uri.EscapeDataString(slug)}/painel/nova-senha?usuario={usuarioId}&token={Uri.EscapeDataString(token)}";

    public string ConfirmarEmail(string slug, Guid usuarioId, string token) =>
        $"{UrlBase()}/{Uri.EscapeDataString(slug)}/painel/confirmar-email?usuario={usuarioId}&token={Uri.EscapeDataString(token)}";

    private string UrlBase() =>
        string.IsNullOrWhiteSpace(produto.Value.UrlBase)
            ? throw new InvalidOperationException("Configure Produto:UrlBase para montar os links enviados por e-mail.")
            : produto.Value.UrlBase.TrimEnd('/');
}
