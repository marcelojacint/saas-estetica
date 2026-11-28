using SaasEstetica.Application.Acesso;
using SaasEstetica.IntegrationTests.Acesso;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Autorizacao;

/// <summary>As políticas com login de verdade: cada papel entra pelo formulário e tenta abrir páginas protegidas.</summary>
public class PermissoesNoPainelTests(SqlServerFixture sqlServer) : CenarioDeAcesso(sqlServer)
{
    private async Task<HttpClient> EntrarComo(Papel papel)
    {
        var email = $"{papel.ToString().ToLowerInvariant()}@exemplo.com";
        Assert.True((await Aplicacao.CriarUsuario(StudioBella, email, "senha-do-papel-1", papel)).Succeeded);
        var navegador = Aplicacao.Navegador();
        Assert.Equal("/painel", Formularios.Destino(await Entrar(navegador, StudioBella, email, "senha-do-papel-1")));
        return navegador;
    }

    [Fact]
    public async Task Profissional_abre_a_propria_agenda_mas_nao_a_de_todos()
    {
        var profissional = await EntrarComo(Papel.Profissional);

        Assert.Equal("minha agenda", await profissional.GetStringAsync("/painel/teste/permissoes/minha-agenda"));
        Assert.StartsWith("/erro/403", Formularios.Destino(await profissional.GetAsync("/painel/teste/permissoes/agenda-de-todos")));
    }

    [Fact]
    public async Task Recepcao_ve_a_agenda_de_todos_mas_nao_a_assinatura()
    {
        var recepcao = await EntrarComo(Papel.Recepcao);

        Assert.Equal("agenda de todos", await recepcao.GetStringAsync("/painel/teste/permissoes/agenda-de-todos"));
        Assert.StartsWith("/erro/403", Formularios.Destino(await recepcao.GetAsync("/painel/teste/permissoes/assinatura")));
    }

    [Fact]
    public async Task Dono_abre_a_assinatura()
    {
        var dono = await EntrarComo(Papel.Dono);

        Assert.Equal("assinatura", await dono.GetStringAsync("/painel/teste/permissoes/assinatura"));
    }

    [Fact]
    public async Task Cliente_logada_nao_entra_no_painel()
    {
        var cliente = await EntrarComo(Papel.Cliente);

        Assert.StartsWith("/erro/403", Formularios.Destino(await cliente.GetAsync("/painel")));
    }

    [Fact]
    public async Task Pagina_de_acesso_negado_explica_em_portugues()
    {
        var recepcao = await EntrarComo(Papel.Recepcao);
        var negado = Formularios.Destino(await recepcao.GetAsync("/painel/teste/permissoes/assinatura"));

        Assert.Contains("Acesso negado", await recepcao.GetStringAsync(negado));
    }
}
