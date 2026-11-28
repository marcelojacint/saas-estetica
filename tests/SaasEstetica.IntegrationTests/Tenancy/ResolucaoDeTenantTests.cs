using System.Net;
using SaasEstetica.Domain.Tenants;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Tenancy;

[Collection(ColecaoSqlServer.Nome)]
public class ResolucaoDeTenantTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly AplicacaoDeTeste _aplicacao = new(sqlServer.NovoBanco());

    public Task InitializeAsync() => _aplicacao.AplicarMigrations();

    public async Task DisposeAsync() => await _aplicacao.DisposeAsync();

    [Fact]
    public async Task Pagina_publica_encontra_o_estabelecimento_pelo_slug()
    {
        var tenant = await _aplicacao.CriarTenant("Studio Bella");

        var resposta = await _aplicacao.CreateClient().GetAsync($"/{tenant.Slug}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains("Studio Bella", await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Slug_inexistente_responde_404_com_pagina_amigavel()
    {
        var resposta = await _aplicacao.CreateClient().GetAsync("/studio-que-nao-existe");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Contains("Página não encontrada", await resposta.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData(StatusDoTenant.Suspenso)]
    [InlineData(StatusDoTenant.Cancelado)]
    public async Task Estabelecimento_suspenso_ou_cancelado_mostra_pagina_neutra(StatusDoTenant status)
    {
        var tenant = await _aplicacao.CriarTenant("Studio Fechado", status);

        var html = await _aplicacao.CreateClient().GetStringAsync($"/{tenant.Slug}");

        Assert.Contains("não está recebendo agendamentos online", html);
        Assert.DoesNotContain("Studio Fechado", html);
    }

    [Theory]
    [InlineData(StatusDoTenant.Teste)]
    [InlineData(StatusDoTenant.Restrito)]
    public async Task Estabelecimento_em_teste_ou_restrito_continua_com_a_pagina(StatusDoTenant status)
    {
        // O modo restrito pausa o agendamento online (card E04-06), mas a página continua no ar.
        var tenant = await _aplicacao.CriarTenant("Studio Aberto", status);

        var html = await _aplicacao.CreateClient().GetStringAsync($"/{tenant.Slug}");

        Assert.Contains("Studio Aberto", html);
    }

    [Fact]
    public async Task Painel_usa_o_tenant_da_claim_do_usuario()
    {
        var tenant = await _aplicacao.CriarTenant("Studio do Painel");

        var resposta = await _aplicacao.ClienteDoTenant(tenant.Id.ToString()).GetStringAsync("/painel/teste/tenant");

        Assert.Equal(tenant.Slug, resposta);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("nao-e-um-guid")]
    [InlineData("0192f0c3-0000-7000-8000-000000000000")]
    public async Task Painel_sem_um_tenant_valido_na_claim_responde_403(string? tenantId)
    {
        var cliente = tenantId is null ? _aplicacao.CreateClient() : _aplicacao.ClienteDoTenant(tenantId);

        var resposta = await cliente.GetAsync("/painel/teste/tenant");

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task Area_plataforma_roda_sem_tenant_mesmo_com_a_claim()
    {
        var tenant = await _aplicacao.CriarTenant("Studio Qualquer");

        var resposta = await _aplicacao.ClienteDoTenant(tenant.Id.ToString()).GetStringAsync("/plataforma/teste/tenant");

        Assert.Equal("sem tenant", resposta);
    }

    [Fact]
    public async Task Paginas_fora_das_areas_rodam_sem_tenant()
    {
        var resposta = await _aplicacao.CreateClient().GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }
}
