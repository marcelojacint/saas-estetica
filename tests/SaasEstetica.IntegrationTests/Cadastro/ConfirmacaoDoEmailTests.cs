using System.Net;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Cadastro;

/// <summary>Spec 037, User Story 3: confirmar o e-mail e entrar no painel.</summary>
public class ConfirmacaoDoEmailTests(SqlServerFixture sqlServer) : CenarioDeCadastro(sqlServer)
{
    private const string FaltaConfirmar = "Falta confirmar o seu e-mail. Enviamos um link para você, que vale por 48 horas. Se não encontrar, veja a caixa de spam.";
    private const string Login = "/studio-bella/painel/entrar";

    [Fact]
    public async Task Email_de_confirmacao_traz_o_link_a_validade_e_o_aviso()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());

        var texto = Assert.Single(Aplicacao.Emails.Enviados).Texto;
        Assert.Contains("Olá, Carla!", texto);
        Assert.Contains("48 horas", texto);
        Assert.Contains("Se não foi você que fez esse cadastro, ignore este e-mail.", texto);
    }

    [Fact]
    public async Task Sem_confirmar_a_senha_certa_nao_abre_o_painel()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());
        var navegador = Aplicacao.Navegador();

        var resposta = await Entrar(navegador, SenhaDaCarla);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains(FaltaConfirmar, await resposta.Content.ReadAsStringAsync());
        Assert.StartsWith("/entrar", Formularios.Destino(await navegador.GetAsync("/painel")));
    }

    [Fact]
    public async Task Login_sem_confirmacao_manda_no_maximo_um_link_a_cada_5_minutos()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());
        var navegador = Aplicacao.Navegador();

        await Entrar(navegador, SenhaDaCarla);
        Assert.Single(Aplicacao.Emails.Enviados); // o do cadastro saiu agora há pouco

        Relogio.Avancar(TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(1));
        await Entrar(navegador, SenhaDaCarla);
        Assert.Equal(2, Aplicacao.Emails.Enviados.Count);

        await Entrar(navegador, SenhaDaCarla);
        Assert.Equal(2, Aplicacao.Emails.Enviados.Count);
    }

    [Fact]
    public async Task Sem_confirmar_a_senha_errada_tem_a_resposta_de_sempre_e_conta_para_o_bloqueio()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());

        var resposta = await Entrar(Aplicacao.Navegador(), "senha-errada");

        var pagina = await resposta.Content.ReadAsStringAsync();
        Assert.Contains("E-mail ou senha incorretos.", pagina);
        Assert.DoesNotContain("Falta confirmar", pagina);
        var tenant = (await TenantDe("studio-bella"))!.Value;
        Assert.Equal(1, await ContarNoTenant(tenant, "SELECT AccessFailedCount FROM Usuarios"));
    }

    [Fact]
    public async Task Link_confirma_o_email_e_leva_ao_login_sem_abrir_sessao()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());
        var navegador = Aplicacao.Navegador();

        var resposta = await navegador.GetAsync(LinkDeConfirmacao());

        Assert.Equal(Login, Formularios.Destino(resposta));
        Assert.Contains("E-mail confirmado. Entre com o seu e-mail e a sua senha.", await navegador.GetStringAsync(Login));
        Assert.StartsWith("/entrar", Formularios.Destino(await navegador.GetAsync("/painel")));
        var tenant = (await TenantDe("studio-bella"))!.Value;
        Assert.Equal(1, await ContarNoTenant(tenant, "SELECT COUNT(*) FROM Usuarios WHERE EmailConfirmed = 1"));
    }

    [Fact]
    public async Task Depois_de_confirmar_o_login_abre_o_painel_do_espaco()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());
        var navegador = Aplicacao.Navegador();
        await navegador.GetAsync(LinkDeConfirmacao());

        var resposta = await Entrar(navegador, SenhaDaCarla);

        Assert.Equal("/painel", Formularios.Destino(resposta));
        Assert.Contains("Studio Bella", await navegador.GetStringAsync("/painel"));
    }

    [Fact]
    public async Task Link_aberto_de_novo_mostra_o_mesmo_aviso()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());
        var navegador = Aplicacao.Navegador();
        await navegador.GetAsync(LinkDeConfirmacao());

        var resposta = await navegador.GetAsync(LinkDeConfirmacao());

        Assert.Equal(Login, Formularios.Destino(resposta));
    }

    [Fact]
    public async Task Link_alterado_nao_confirma()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());

        var resposta = await Aplicacao.Navegador().GetAsync(LinkDeConfirmacao() + "x");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains("Este link de confirmação não vale mais. Entre com o seu e-mail e a sua senha para receber outro.",
            await resposta.Content.ReadAsStringAsync());
        await AindaSemConfirmacao();
    }

    [Fact]
    public async Task Link_aberto_no_endereco_de_outro_espaco_nao_confirma()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());
        await Cadastrar(Aplicacao.Navegador(), Com(Com(DadosDaCarla("espaco-lirio"), "NomeDoEstabelecimento", "Espaço Lírio"), "Email", "lirio@exemplo.com"));

        var noOutroEspaco = LinkDeConfirmacao().Replace("/studio-bella/", "/espaco-lirio/", StringComparison.Ordinal);
        var resposta = await Aplicacao.Navegador().GetAsync(noOutroEspaco);

        Assert.Contains("Este link de confirmação não vale mais.", await resposta.Content.ReadAsStringAsync());
        await AindaSemConfirmacao();
    }

    [Fact]
    public async Task Senha_nova_pelo_link_de_recuperacao_tambem_confirma_o_email()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());
        var navegador = Aplicacao.Navegador();
        await Formularios.Enviar(navegador, "/studio-bella/painel/esqueci-a-senha", new Dictionary<string, string> { ["Email"] = EmailDaCarla });
        var recuperacao = LinkDeConfirmacao(); // o último e-mail é o de recuperação
        Assert.Contains("/painel/nova-senha?", recuperacao);

        await Formularios.Enviar(navegador, recuperacao, new Dictionary<string, string> { ["Senha"] = "senha-nova-da-carla", ["Confirmacao"] = "senha-nova-da-carla" });
        var resposta = await Entrar(navegador, "senha-nova-da-carla");

        Assert.Equal("/painel", Formularios.Destino(resposta));
    }

    private static Task<HttpResponseMessage> Entrar(HttpClient navegador, string senha) =>
        Formularios.Enviar(navegador, Login, new Dictionary<string, string> { ["Email"] = EmailDaCarla, ["Senha"] = senha });

    private async Task AindaSemConfirmacao()
    {
        var tenant = (await TenantDe("studio-bella"))!.Value;
        Assert.Equal(1, await ContarNoTenant(tenant, "SELECT COUNT(*) FROM Usuarios WHERE EmailConfirmed = 0"));
    }
}
