using System.Net;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Cadastro;

/// <summary>Spec 037, User Story 1: criar a conta do espaço.</summary>
public class CriarContaTests(SqlServerFixture sqlServer) : CenarioDeCadastro(sqlServer)
{
    [Fact]
    public async Task Cadastro_cria_o_estabelecimento_em_teste_e_pede_a_confirmacao_do_email()
    {
        var navegador = Aplicacao.Navegador();

        var resposta = await Cadastrar(navegador, DadosDaCarla());

        Assert.Equal("/cadastro/confirme-seu-email", Formularios.Destino(resposta));
        var pagina = await navegador.GetStringAsync("/cadastro/confirme-seu-email");
        Assert.Contains("Confirme seu e-mail", pagina);
        Assert.Contains(EmailDaCarla, pagina);

        Assert.Equal(1, (byte)(await Sql.Escalar(Aplicacao.Banco, "SELECT Status FROM Tenants WHERE Slug = 'studio-bella' AND Nome = N'Studio Bella'"))!);
    }

    [Fact]
    public async Task Carla_vira_a_dona_com_o_email_ainda_nao_confirmado()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());
        var tenant = (await TenantDe("studio-bella"))!.Value;

        Assert.Equal(1, await ContarNoTenant(tenant, """
            SELECT COUNT(*) FROM Usuarios
            WHERE Papel = 1 AND EmailConfirmed = 0 AND Nome = N'Carla Souza' AND NormalizedEmail = 'CARLA@EXEMPLO.COM'
              AND PhoneNumber = '+5511987654321' AND PhoneNumberConfirmed = 0 AND PasswordHash IS NOT NULL
            """));
    }

    [Fact]
    public async Task Assinatura_de_teste_vai_ate_14_dias_depois_do_cadastro()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());
        var tenant = (await TenantDe("studio-bella"))!.Value;

        Assert.Equal(1, await ContarNoTenant(tenant, $"""
            SELECT COUNT(*) FROM Assinaturas
            WHERE Situacao = 1 AND TesteComecaEm = '{Instante()}' AND TesteTerminaEm = '{Instante(TimeSpan.FromDays(14))}'
            """));
    }

    [Fact]
    public async Task Aceites_dos_termos_e_da_politica_ficam_com_versao_e_data()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());
        var tenant = (await TenantDe("studio-bella"))!.Value;

        Assert.Equal(2, await ContarNoTenant(tenant, $"""
            SELECT COUNT(DISTINCT a.Documento) FROM AceitesDeDocumentos a
            JOIN Usuarios u ON u.Id = a.UsuarioId AND u.NormalizedEmail = 'CARLA@EXEMPLO.COM'
            WHERE a.Documento IN (1, 2) AND a.Versao = '0.1' AND a.AceitoEm = '{Instante()}'
            """));
    }

    [Fact]
    public async Task Sem_o_aceite_nada_e_criado()
    {
        var resposta = await Cadastrar(Aplicacao.Navegador(), Com(DadosDaCarla(), "Aceite", "false"));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains("Para criar a conta, aceite os termos de uso e a política de privacidade.", await resposta.Content.ReadAsStringAsync());
        Assert.Equal(0, await QuantosTenants());
    }

    [Fact]
    public async Task Campo_invalido_mostra_o_erro_e_devolve_o_que_foi_digitado_menos_a_senha()
    {
        var campos = Com(Com(DadosDaCarla(), "Celular", "1234"), "Senha", "curta-7");

        var resposta = await Cadastrar(Aplicacao.Navegador(), campos);
        var pagina = await resposta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains("Confira o celular. Ele precisa ter DDD e 9 dígitos, como (11) 98765-4321.", pagina);
        Assert.Contains("A senha precisa ter pelo menos 8 caracteres.", pagina);
        Assert.Contains("value=\"Studio Bella\"", pagina);
        Assert.Contains("value=\"carla@exemplo.com\"", pagina);
        Assert.DoesNotContain("curta-7", pagina);
        Assert.Equal(0, await QuantosTenants());
    }

    [Fact]
    public async Task Cadastro_mostra_os_links_dos_termos_e_da_politica()
    {
        var pagina = await Aplicacao.Navegador().GetStringAsync("/cadastro");

        Assert.Contains("href=\"/termos\"", pagina);
        Assert.Contains("href=\"/privacidade\"", pagina);
    }

    [Theory]
    [InlineData("/termos", "Termos de uso")]
    [InlineData("/privacidade", "Política de privacidade")]
    public async Task Documentos_mostram_a_versao_a_data_e_o_aviso_de_revisao(string pagina, string titulo)
    {
        var html = await Aplicacao.Navegador().GetStringAsync(pagina);

        Assert.Contains(titulo, html);
        Assert.Contains("Versão 0.1", html);
        Assert.Contains("28/11/2026", html);
        Assert.Contains("em revisão", html);
    }

    [Fact]
    public async Task Politica_diz_quem_e_controlador_e_quem_e_operador()
    {
        var html = await Aplicacao.Navegador().GetStringAsync("/privacidade");

        Assert.Contains("controlador", html);
        Assert.Contains("operadora", html);
    }

    [Theory]
    [InlineData("/entrar")]
    [InlineData("/")]
    public async Task Entrada_e_inicio_levam_ao_cadastro(string pagina) =>
        Assert.Contains("href=\"/cadastro\"", await Aplicacao.Navegador().GetStringAsync(pagina));
}
