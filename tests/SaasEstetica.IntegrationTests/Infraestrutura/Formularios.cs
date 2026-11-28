using System.Net;
using System.Text.RegularExpressions;

namespace SaasEstetica.IntegrationTests.Infraestrutura;

/// <summary>Preenche formulários como o navegador: abre a página, pega o token antiforgery e envia.</summary>
public static partial class Formularios
{
    /// <summary>Abre <paramref name="pagina"/> e envia o primeiro formulário dela com os campos informados.</summary>
    public static async Task<HttpResponseMessage> Enviar(HttpClient navegador, string pagina, IDictionary<string, string> campos)
    {
        var html = await navegador.GetStringAsync(pagina);
        var formulario = Formulario().Match(html);
        if (!formulario.Success)
            throw new InvalidOperationException($"Nenhum formulário POST em {pagina}.");

        var acao = WebUtility.HtmlDecode(Acao().Match(formulario.Groups["tag"].Value).Groups["acao"].Value);
        var token = Token().Match(formulario.Value).Groups["valor"].Value;
        // Como o navegador: os campos ocultos do formulário vão junto, e os campos do teste sobrescrevem.
        var dados = CamposOcultos().Matches(formulario.Value)
            .Select(m => (Nome: Atributo(m.Value, "name"), Valor: WebUtility.HtmlDecode(Atributo(m.Value, "value"))))
            .Where(c => c.Nome.Length > 0)
            .GroupBy(c => c.Nome)
            .ToDictionary(g => g.Key, g => g.First().Valor);
        foreach (var (nome, valor) in campos)
            dados[nome] = valor;
        dados["__RequestVerificationToken"] = token;
        using var conteudo = new FormUrlEncodedContent(dados);
        return await navegador.PostAsync(string.IsNullOrEmpty(acao) ? pagina : acao, conteudo);
    }

    /// <summary>
    /// Para onde o redirecionamento manda. Endereço completo do próprio site vira caminho relativo (o cookie de
    /// login manda assim); endereço de outro site volta inteiro, para o teste de redirecionamento aberto enxergar.
    /// </summary>
    public static string Destino(HttpResponseMessage resposta)
    {
        if (resposta.StatusCode is not (HttpStatusCode.Redirect or HttpStatusCode.Found))
            throw new InvalidOperationException($"Esperava um redirecionamento e veio {(int)resposta.StatusCode}.");
        var destino = resposta.Headers.Location!;
        return destino.IsAbsoluteUri && destino.Host == "localhost" ? destino.PathAndQuery : destino.OriginalString;
    }

    private static string Atributo(string tag, string nome)
    {
        var atributo = Regex.Match(tag, $@"\b{nome}=""(?<v>[^""]*)""");
        return atributo.Success ? atributo.Groups["v"].Value : "";
    }

    [GeneratedRegex(@"<input[^>]*type=""hidden""[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex CamposOcultos();

    [GeneratedRegex("""(?<tag><form[^>]*method="post"[^>]*>).*?</form>""", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Formulario();

    [GeneratedRegex(@"action=""(?<acao>[^""]*)""")]
    private static partial Regex Acao();

    [GeneratedRegex(@"name=""__RequestVerificationToken""[^>]*value=""(?<valor>[^""]+)""|value=""(?<valor>[^""]+)""[^>]*name=""__RequestVerificationToken""")]
    private static partial Regex Token();
}
