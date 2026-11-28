using System.Net;
using SaasEstetica.Domain.Tenants;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Acesso;

/// <summary>Spec 040, User Story 1: entrar e sair do painel do meu estabelecimento.</summary>
public class EntrarESairTests(SqlServerFixture sqlServer) : CenarioDeAcesso(sqlServer)
{
    [Fact]
    public async Task Login_certo_leva_ao_painel_do_estabelecimento()
    {
        var navegador = Aplicacao.Navegador();

        var resposta = await Entrar(navegador, StudioBella, EmailDaAna, SenhaDaAna);

        Assert.Equal("/painel", Formularios.Destino(resposta));
        Assert.Contains("Studio Bella", await navegador.GetStringAsync("/painel"));
    }

    [Fact]
    public async Task Sair_encerra_a_sessao_e_o_painel_volta_a_pedir_login()
    {
        var navegador = Aplicacao.Navegador();
        await Entrar(navegador, StudioBella, EmailDaAna, SenhaDaAna);

        var saida = await Formularios.Enviar(navegador, "/painel", new Dictionary<string, string>());

        Assert.Equal(LoginDe(StudioBella), Formularios.Destino(saida));
        Assert.StartsWith("/entrar", Formularios.Destino(await navegador.GetAsync("/painel")));
    }

    [Fact]
    public async Task Sem_login_o_painel_manda_entrar_e_depois_volta_para_a_pagina()
    {
        var navegador = Aplicacao.Navegador();

        Assert.Equal("/entrar?ReturnUrl=%2Fpainel", new Uri(new Uri("https://localhost"), Formularios.Destino(await navegador.GetAsync("/painel"))).PathAndQuery);
        Assert.Equal("/painel", Formularios.Destino(await Entrar(navegador, StudioBella, EmailDaAna, SenhaDaAna, returnUrl: "/painel")));
    }

    [Fact]
    public async Task Endereco_de_retorno_de_outro_site_e_ignorado()
    {
        var resposta = await Entrar(Aplicacao.Navegador(), StudioBella, EmailDaAna, SenhaDaAna, returnUrl: "https://site-malicioso.example/painel");

        Assert.Equal("/painel", Formularios.Destino(resposta));
    }

    [Theory]
    [InlineData(EmailDaAna, "senha-errada")]
    [InlineData("ninguem@exemplo.com", SenhaDaAna)]
    public async Task Senha_errada_e_email_sem_conta_tem_a_mesma_mensagem(string email, string senha)
    {
        var resposta = await Entrar(Aplicacao.Navegador(), StudioBella, email, senha);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains("E-mail ou senha incorretos.", await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Cookie_da_sessao_e_HttpOnly_Secure_e_SameSite_Lax()
    {
        var resposta = await Entrar(Aplicacao.Navegador(), StudioBella, EmailDaAna, SenhaDaAna);

        var cookie = Assert.Single(resposta.Headers.GetValues("Set-Cookie"), c => c.StartsWith("saasestetica.sessao=")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=lax", cookie);
    }

    [Fact]
    public async Task Pagina_de_entrada_encaminha_para_o_login_do_endereco()
    {
        var resposta = await Formularios.Enviar(Aplicacao.Navegador(), "/entrar", new Dictionary<string, string> { ["Endereco"] = StudioBella.Slug });

        Assert.Equal(LoginDe(StudioBella), Formularios.Destino(resposta));
    }

    [Fact]
    public async Task Endereco_que_nao_existe_e_avisado()
    {
        var resposta = await Formularios.Enviar(Aplicacao.Navegador(), "/entrar", new Dictionary<string, string> { ["Endereco"] = "nao-existe" });

        Assert.Contains("Não encontramos esse endereço.", await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_mostra_o_nome_do_estabelecimento()
    {
        Assert.Contains("Studio Bella", await Aplicacao.Navegador().GetStringAsync(LoginDe(StudioBella)));
    }

    [Fact]
    public async Task Estabelecimento_suspenso_nao_abre_o_login()
    {
        var suspenso = await Aplicacao.CriarTenant("Studio Suspenso", StatusDoTenant.Suspenso);

        var html = await Aplicacao.Navegador().GetStringAsync(LoginDe(suspenso));

        Assert.Contains("não está recebendo agendamentos online", html);
    }

    [Fact]
    public async Task Formulario_de_login_sem_token_antiforgery_e_recusado()
    {
        using var semToken = new FormUrlEncodedContent(new Dictionary<string, string> { ["Email"] = EmailDaAna, ["Senha"] = SenhaDaAna });
        var resposta = await Aplicacao.Navegador().PostAsync(LoginDe(StudioBella), semToken);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }
}
