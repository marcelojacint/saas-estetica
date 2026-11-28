using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SaasEstetica.IntegrationTests.Web;

/// <summary>Renderiza as páginas com a aplicação de verdade (ambiente Development) e confere o HTML.</summary>
public class LayoutTests(WebApplicationFactory<Program> fabrica) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Pagina_inicial_esta_em_portugues_e_tem_atalho_para_o_conteudo()
    {
        var html = await Html("/");

        Assert.Contains("<html lang=\"pt-BR\">", html);
        Assert.Contains("href=\"#conteudo\"", html);
        Assert.Contains("id=\"conteudo\"", html);
        Assert.Contains("<title>Agenda Bela</title>", html);
    }

    [Fact]
    public async Task Layout_do_painel_tem_menu_lateral_menu_inferior_e_item_atual_marcado()
    {
        var html = await Html("/guia");

        Assert.Contains("class=\"painel__lateral\"", html);
        Assert.Contains("class=\"menu-inferior\"", html);
        Assert.Matches("aria-current=\"page\"[^>]*>\\s*<svg[^>]*>.*?#inicio", Regex.Replace(html, "\\s+", " "));
    }

    [Fact]
    public async Task Avisos_de_sucesso_sao_educados_e_os_de_erro_interrompem()
    {
        var html = Regex.Replace(await Html("/guia"), "\\s+", " ");

        // (?:(?!role=).)* impede que a mensagem seja achada numa região mais adiante.
        Assert.Matches("role=\"status\">(?:(?!role=).)*Cliente salva\\.", html);
        Assert.Matches("role=\"alert\">(?:(?!role=).)*Não foi possível salvar o agendamento", html);
    }

    [Fact]
    public async Task Campo_com_erro_avisa_o_leitor_de_tela_e_aponta_para_a_mensagem()
    {
        var html = await Html("/guia");

        var campo = Regex.Match(html, "<input[^>]*id=\"Celular\"[^>]*>").Value;
        Assert.Contains("aria-invalid=\"true\"", campo);
        Assert.Contains("aria-describedby=\"Celular-ajuda Celular-erro\"", campo);
        Assert.Matches("<span[^>]*id=\"Celular-erro\"[^>]*>Informe o celular com DDD\\.</span>", html);
    }

    [Fact]
    public async Task Campo_sem_erro_nao_fica_marcado_como_invalido()
    {
        var html = await Html("/guia");

        var campo = Regex.Match(html, "<input[^>]*id=\"Nome\"[^>]*>").Value;
        Assert.DoesNotContain("aria-invalid", campo);
    }

    [Theory]
    [InlineData("#9f1d54", "#ffffff")]
    [InlineData("#f5d0e6", "#231d1a")]
    public async Task Pagina_publica_aplica_a_cor_da_marca_com_texto_legivel(string cor, string texto)
    {
        var html = await Html($"/guia/pagina-publica?cor={Uri.EscapeDataString(cor)}");

        Assert.Contains($"--cor-marca: {cor};", html);
        Assert.Contains($"--cor-marca-texto: {texto};", html);
        Assert.Contains("Studio Exemplo", html);
    }

    [Fact]
    public async Task Pagina_publica_ignora_cor_invalida()
    {
        var html = await Html("/guia/pagina-publica?cor=red;background:url(x)");

        Assert.Contains("--cor-marca: #9f1d54;", html);
        Assert.DoesNotContain("url(x)", html);
    }

    [Fact]
    public async Task Guia_nao_existe_em_producao()
    {
        using var producao = fabrica.WithWebHostBuilder(b => b
            .UseEnvironment("Production")
            .UseSetting("ConnectionStrings:SaasEstetica", "Server=127.0.0.1;Database=guia"));

        var resposta = await producao.CreateClient().GetAsync("/guia");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    private async Task<string> Html(string url)
    {
        var resposta = await fabrica.CreateClient().GetAsync(url);
        resposta.EnsureSuccessStatusCode();
        return await resposta.Content.ReadAsStringAsync();
    }
}
