using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Acesso;

/// <summary>Spec 040, User Story 3: bloqueio depois de tentativas erradas.</summary>
public class BloqueioTests(SqlServerFixture sqlServer) : CenarioDeAcesso(sqlServer)
{
    private const string Bloqueada = "Muitas tentativas. Tente de novo em 15 minutos.";

    [Fact]
    public async Task Quinta_senha_errada_bloqueia_e_a_senha_certa_continua_bloqueada()
    {
        for (var i = 0; i < 4; i++)
            Assert.Contains("E-mail ou senha incorretos.", await Texto(Entrar(Aplicacao.Navegador(), StudioBella, EmailDaAna, "errada")));

        Assert.Contains(Bloqueada, await Texto(Entrar(Aplicacao.Navegador(), StudioBella, EmailDaAna, "errada")));
        Assert.Contains(Bloqueada, await Texto(Entrar(Aplicacao.Navegador(), StudioBella, EmailDaAna, SenhaDaAna)));
    }

    [Fact]
    public async Task Depois_dos_15_minutos_a_senha_certa_entra()
    {
        for (var i = 0; i < 5; i++)
            await Entrar(Aplicacao.Navegador(), StudioBella, EmailDaAna, "errada");

        // O bloqueio terminou (fim do bloqueio no passado), gravado na sessão do Studio Bella por causa da RLS.
        await Sql.EscalarNaSessao(Aplicacao.Banco, StudioBella.Id, "UPDATE Usuarios SET LockoutEnd = DATEADD(MINUTE, -1, SYSDATETIMEOFFSET())");

        Assert.Equal("/painel", Formularios.Destino(await Entrar(Aplicacao.Navegador(), StudioBella, EmailDaAna, SenhaDaAna)));
    }

    [Fact]
    public async Task Acertar_a_senha_zera_a_contagem_de_erros()
    {
        for (var i = 0; i < 3; i++)
            await Entrar(Aplicacao.Navegador(), StudioBella, EmailDaAna, "errada");
        Assert.Equal("/painel", Formularios.Destino(await Entrar(Aplicacao.Navegador(), StudioBella, EmailDaAna, SenhaDaAna)));

        for (var i = 0; i < 4; i++)
            Assert.Contains("E-mail ou senha incorretos.", await Texto(Entrar(Aplicacao.Navegador(), StudioBella, EmailDaAna, "errada")));
    }

    [Fact]
    public async Task Redefinir_a_senha_tira_o_bloqueio()
    {
        for (var i = 0; i < 5; i++)
            await Entrar(Aplicacao.Navegador(), StudioBella, EmailDaAna, "errada");

        var navegador = Aplicacao.Navegador();
        await CriarSenhaNova(navegador, await LinkDeRecuperacao(navegador, StudioBella, EmailDaAna), "senha-nova-da-ana");

        Assert.Equal("/painel", Formularios.Destino(await Entrar(Aplicacao.Navegador(), StudioBella, EmailDaAna, "senha-nova-da-ana")));
    }

    private static async Task<string> Texto(Task<HttpResponseMessage> resposta) => await (await resposta).Content.ReadAsStringAsync();
}
