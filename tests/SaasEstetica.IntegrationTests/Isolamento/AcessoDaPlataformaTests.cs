using System.Net;
using Microsoft.Extensions.Logging;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.IntegrationTests.Infraestrutura;
using SaasEstetica.Web.Tenancy;

namespace SaasEstetica.IntegrationTests.Isolamento;

/// <summary>O acesso da Plataforma a todos os tenants é explícito (Habilitar), só na área Plataforma e fica no log.</summary>
[Collection(ColecaoSqlServer.Nome)]
public class AcessoDaPlataformaTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly AplicacaoDeTeste _aplicacao = new(sqlServer.NovoBanco());

    public Task InitializeAsync() => _aplicacao.AplicarMigrations();

    public async Task DisposeAsync() => await _aplicacao.DisposeAsync();

    [Fact]
    public void Acesso_comeca_desligado()
    {
        Assert.False(new TenantDaRequisicao(LogsDeTeste.Fabrica).AcessoDaPlataforma);
    }

    [Fact]
    public void Fora_da_area_Plataforma_o_acesso_e_recusado()
    {
        var tenant = new TenantDaRequisicao(LogsDeTeste.Fabrica);

        Assert.Throws<ViolacaoDeIsolamentoException>(() => tenant.Habilitar("tentativa fora da área"));
        Assert.False(tenant.AcessoDaPlataforma);
    }

    [Fact]
    public void Na_area_Plataforma_o_acesso_liga_e_vai_para_o_log_de_seguranca_com_quem_e_por_que()
    {
        var tenant = new TenantDaRequisicao(LogsDeTeste.Fabrica);
        tenant.EntrarNaAreaDaPlataforma("usuario-plataforma-7");

        tenant.Habilitar("chamado de suporte 4821");

        Assert.True(tenant.AcessoDaPlataforma);
        Assert.Contains(LogsDeTeste.Registros, l =>
            l.Categoria == LogDeSeguranca.Categoria && l.Nivel == LogLevel.Warning
            && l.Mensagem.Contains("usuario-plataforma-7") && l.Mensagem.Contains("chamado de suporte 4821"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Acesso_sem_motivo_e_recusado(string motivo)
    {
        var tenant = new TenantDaRequisicao(LogsDeTeste.Fabrica);
        tenant.EntrarNaAreaDaPlataforma("usuario-plataforma-7");

        Assert.Throws<ArgumentException>(() => tenant.Habilitar(motivo));
        Assert.False(tenant.AcessoDaPlataforma);
    }

    [Fact]
    public async Task Pela_aplicacao_a_area_Plataforma_consegue_habilitar()
    {
        var resposta = await _aplicacao.CreateClient().GetStringAsync("/plataforma/teste/tenant/acesso");

        Assert.Equal("acesso habilitado", resposta);
    }

    [Fact]
    public async Task Pela_aplicacao_o_painel_nao_consegue_habilitar()
    {
        var tenant = await _aplicacao.CriarTenant("Studio do Painel");

        var resposta = await _aplicacao.ClienteDoTenant(tenant.Id.ToString()).GetAsync("/painel/teste/tenant/acesso");

        Assert.Equal(HttpStatusCode.InternalServerError, resposta.StatusCode);
    }
}
