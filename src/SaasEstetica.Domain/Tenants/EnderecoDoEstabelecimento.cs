using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SaasEstetica.Domain.Tenants;

public enum ProblemaNoEndereco
{
    Formato = 1,
    Tamanho = 2,
    Reservado = 3,
}

/// <summary>
/// O endereço (slug) da página pública do estabelecimento: /studio-bella. Vira o link da bio do Instagram,
/// então precisa ser simples de digitar, único e não pode coincidir com um caminho do próprio sistema.
/// </summary>
public static partial class EnderecoDoEstabelecimento
{
    public const int TamanhoMinimo = 3;
    public const int TamanhoMaximo = 60;

    /// <summary>
    /// Primeiros trechos de caminho que o sistema usa ou vai usar. Um teste de integração confere que toda
    /// rota da aplicação e toda pasta da raiz do wwwroot estão aqui; página nova no primeiro nível entra na lista.
    /// </summary>
    public static IReadOnlySet<string> Reservados { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        // Em uso hoje
        "painel", "plataforma", "entrar", "cadastro", "termos", "privacidade", "guia", "erro", "home",
        "css", "js", "img", "lib", "fontes",
        // Previstos no backlog ou comuns em produtos web
        "api", "webhooks", "webhook", "conta", "minha-conta", "admin", "administracao", "ajuda", "suporte",
        "contato", "sobre", "planos", "precos", "preco", "assinar", "assinatura", "blog", "app", "www",
        "login", "logout", "sair", "registro", "cadastrar", "convite", "status", "saude", "health", "healthz",
        "static", "assets", "arquivos", "uploads", "docs", "documentos", "legal", "lgpd", "seguranca",
        "configuracoes", "agenda", "agendar", "sistema", "demonstracao",
    };

    /// <summary>Endereço a partir do nome: sem acento, minúsculo, hífen no lugar do resto. Vazio se o nome não tem letra nem número.</summary>
    public static string Sugerir(string? nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
            return "";

        var semAcento = new StringBuilder(nome.Length);
        foreach (var caractere in nome.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
                semAcento.Append(caractere);
        }

        var sugestao = ForaDoFormato().Replace(semAcento.ToString().ToLowerInvariant(), "-").Trim('-');
        return sugestao.Length <= TamanhoMaximo ? sugestao : sugestao[..TamanhoMaximo].TrimEnd('-');
    }

    /// <summary>Nulo quando o endereço pode ser usado. Não confere se está livre: isso é com o catálogo.</summary>
    public static ProblemaNoEndereco? Validar(string endereco)
    {
        if (!Formato().IsMatch(endereco))
            return ProblemaNoEndereco.Formato;
        if (endereco.Length is < TamanhoMinimo or > TamanhoMaximo)
            return ProblemaNoEndereco.Tamanho;
        return Reservados.Contains(endereco) ? ProblemaNoEndereco.Reservado : null;
    }

    [GeneratedRegex(@"\A[a-z0-9]+(?:-[a-z0-9]+)*\z")]
    private static partial Regex Formato();

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex ForaDoFormato();
}
