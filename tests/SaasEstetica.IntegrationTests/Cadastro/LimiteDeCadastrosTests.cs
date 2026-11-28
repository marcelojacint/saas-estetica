using System.Net;
using Microsoft.Extensions.DependencyInjection;
using SaasEstetica.IntegrationTests.Infraestrutura;
using SaasEstetica.Web.Acesso;

namespace SaasEstetica.IntegrationTests.Cadastro;

/// <summary>Spec 037, FR-018: limite de cadastros por endereço de rede. Aqui o limite cai para 2 (o real é 5 por hora).</summary>
public class LimiteDeCadastrosTests(SqlServerFixture sqlServer)
    : CenarioDeCadastro(sqlServer, s => s.Configure<LimiteDeCadastrosOptions>(o => o.PermitidosPorJanela = 2))
{
    [Fact]
    public async Task Passou_do_limite_o_cadastro_e_recusado()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla("primeiro-espaco"));
        await Cadastrar(Aplicacao.Navegador(), Com(DadosDaCarla("segundo-espaco"), "Email", "outra@exemplo.com"));

        var resposta = await Cadastrar(Aplicacao.Navegador(), Com(DadosDaCarla("terceiro-espaco"), "Email", "mais-uma@exemplo.com"));

        Assert.Equal(HttpStatusCode.TooManyRequests, resposta.StatusCode);
        var pagina = await resposta.Content.ReadAsStringAsync();
        Assert.Contains("Muitas tentativas", pagina);
        Assert.Contains("Tente de novo mais tarde.", pagina);
        Assert.Null(await TenantDe("terceiro-espaco"));
    }

    [Fact]
    public async Task Limite_conta_os_envios_recusados_por_erro_no_formulario()
    {
        // Quem testa endereços em sequência também gasta o limite, mesmo sem criar nada.
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla("painel"));
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla("api"));

        var resposta = await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());

        Assert.Equal(HttpStatusCode.TooManyRequests, resposta.StatusCode);
    }

    [Fact]
    public async Task Limite_vale_so_para_o_envio_e_a_pagina_continua_abrindo()
    {
        for (var i = 0; i < 3; i++)
            await Cadastrar(Aplicacao.Navegador(), DadosDaCarla("painel"));

        var pagina = await Aplicacao.Navegador().GetAsync("/cadastro");

        Assert.Equal(HttpStatusCode.OK, pagina.StatusCode);
    }

    [Fact]
    public void Limite_real_e_de_5_por_hora()
    {
        using var aplicacao = new AplicacaoDeTeste("Server=127.0.0.1;Database=limite");
        var opcoes = aplicacao.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<LimiteDeCadastrosOptions>>().Value;

        // A AplicacaoDeTeste sobe o limite para 1000; o appsettings.json é que tem o valor de produção.
        Assert.Equal(1000, opcoes.PermitidosPorJanela);
        var appsettings = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Join(Sql.RaizDoRepositorio(), "src", "SaasEstetica.Web", "appsettings.json")));
        var secao = appsettings.RootElement.GetProperty("LimiteDeCadastros");
        Assert.Equal(5, secao.GetProperty("PermitidosPorJanela").GetInt32());
        Assert.Equal("01:00:00", secao.GetProperty("Janela").GetString());
        Assert.Equal(TimeSpan.FromHours(1), opcoes.Janela);
    }
}
