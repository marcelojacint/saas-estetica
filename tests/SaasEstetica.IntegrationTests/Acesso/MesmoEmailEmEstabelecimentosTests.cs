using SaasEstetica.Domain.Tenants;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Acesso;

/// <summary>Spec 040, User Story 4: o mesmo e-mail em estabelecimentos diferentes, com contas independentes.</summary>
public class MesmoEmailEmEstabelecimentosTests(SqlServerFixture sqlServer) : CenarioDeAcesso(sqlServer)
{
    private const string SenhaNoLirio = "senha-do-lirio-1";

    private Tenant _espacoLirio = null!;

    private async Task AnaTambemNoLirio()
    {
        _espacoLirio = await Aplicacao.CriarTenant("Espaço Lírio");
        Assert.True((await Aplicacao.CriarUsuario(_espacoLirio, EmailDaAna, SenhaNoLirio)).Succeeded);
    }

    [Fact]
    public async Task Entrando_pelo_Lirio_so_ve_o_painel_do_Lirio()
    {
        await AnaTambemNoLirio();
        var navegador = Aplicacao.Navegador();

        await Entrar(navegador, _espacoLirio, EmailDaAna, SenhaNoLirio);
        var painel = await navegador.GetStringAsync("/painel");

        Assert.Contains("Espaço Lírio", painel);
        Assert.DoesNotContain("Studio Bella", painel);
    }

    [Fact]
    public async Task Cada_conta_tem_a_propria_senha()
    {
        await AnaTambemNoLirio();

        Assert.Contains("E-mail ou senha incorretos.", await (await Entrar(Aplicacao.Navegador(), _espacoLirio, EmailDaAna, SenhaDaAna)).Content.ReadAsStringAsync());

        var navegador = Aplicacao.Navegador();
        await CriarSenhaNova(navegador, await LinkDeRecuperacao(navegador, StudioBella, EmailDaAna), "senha-nova-da-bella");
        Assert.Equal("/painel", Formularios.Destino(await Entrar(Aplicacao.Navegador(), _espacoLirio, EmailDaAna, SenhaNoLirio)));
    }

    [Fact]
    public async Task Bloqueio_numa_conta_nao_bloqueia_a_outra()
    {
        await AnaTambemNoLirio();
        for (var i = 0; i < 5; i++)
            await Entrar(Aplicacao.Navegador(), StudioBella, EmailDaAna, "errada");

        Assert.Equal("/painel", Formularios.Destino(await Entrar(Aplicacao.Navegador(), _espacoLirio, EmailDaAna, SenhaNoLirio)));
    }

    [Fact]
    public async Task Mesmo_email_duas_vezes_no_mesmo_estabelecimento_e_recusado()
    {
        var segunda = await Aplicacao.CriarUsuario(StudioBella, EmailDaAna, "outra-senha-1");

        Assert.False(segunda.Succeeded);
        Assert.Contains(segunda.Errors, e => e.Code == "DuplicateEmail");
    }
}
