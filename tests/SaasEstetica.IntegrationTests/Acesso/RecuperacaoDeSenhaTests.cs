using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Acesso;

/// <summary>Spec 040, User Story 2: recuperar a senha esquecida.</summary>
public class RecuperacaoDeSenhaTests(SqlServerFixture sqlServer) : CenarioDeAcesso(sqlServer)
{
    private const string Confirmacao = "Se o e-mail estiver cadastrado, você vai receber um link para criar uma senha nova.";

    [Fact]
    public async Task Conta_existente_recebe_o_link_por_email()
    {
        var navegador = Aplicacao.Navegador();
        var antes = Aplicacao.Emails.Enviados.Count;

        var resposta = await Formularios.Enviar(navegador, $"/{StudioBella.Slug}/painel/esqueci-a-senha", new Dictionary<string, string> { ["Email"] = EmailDaAna });

        Assert.Contains(Confirmacao, await resposta.Content.ReadAsStringAsync());
        var email = Assert.Single(Aplicacao.Emails.Enviados.Skip(antes));
        Assert.Equal(EmailDaAna, email.Para);
        Assert.Equal("Crie uma senha nova para o Studio Bella", email.Assunto);
        Assert.Contains($"https://localhost/{StudioBella.Slug}/painel/nova-senha?usuario=", email.Texto);
    }

    [Fact]
    public async Task Email_sem_conta_tem_a_mesma_resposta_e_nao_recebe_nada()
    {
        var antes = Aplicacao.Emails.Enviados.Count;

        var resposta = await Formularios.Enviar(Aplicacao.Navegador(), $"/{StudioBella.Slug}/painel/esqueci-a-senha", new Dictionary<string, string> { ["Email"] = "ninguem@exemplo.com" });

        Assert.Contains(Confirmacao, await resposta.Content.ReadAsStringAsync());
        Assert.Equal(antes, Aplicacao.Emails.Enviados.Count);
    }

    [Fact]
    public async Task Senha_nova_passa_a_valer_e_a_antiga_nao()
    {
        var navegador = Aplicacao.Navegador();
        var link = await LinkDeRecuperacao(navegador, StudioBella, EmailDaAna);

        var resposta = await CriarSenhaNova(navegador, link, "senha-nova-da-ana");

        Assert.StartsWith(LoginDe(StudioBella), Formularios.Destino(resposta));
        Assert.Contains("E-mail ou senha incorretos.", await (await Entrar(Aplicacao.Navegador(), StudioBella, EmailDaAna, SenhaDaAna)).Content.ReadAsStringAsync());
        Assert.Equal("/painel", Formularios.Destino(await Entrar(Aplicacao.Navegador(), StudioBella, EmailDaAna, "senha-nova-da-ana")));
    }

    [Fact]
    public async Task Link_funciona_uma_vez_so()
    {
        var navegador = Aplicacao.Navegador();
        var link = await LinkDeRecuperacao(navegador, StudioBella, EmailDaAna);
        await CriarSenhaNova(navegador, link, "senha-nova-da-ana");

        var segundaVez = await CriarSenhaNova(navegador, link, "outra-senha-nova");

        Assert.Contains("Este link expirou ou já foi usado. Peça um novo.", await segundaVez.Content.ReadAsStringAsync());
    }

    [Fact]
    public void Link_vale_por_1_hora()
    {
        // O vencimento em si está em ValidadeDoLinkTests: o token do Identity usa o relógio do sistema, não o TimeProvider.
        Assert.Equal(TimeSpan.FromHours(1), Aplicacao.Services.GetRequiredService<IOptions<DataProtectionTokenProviderOptions>>().Value.TokenLifespan);
    }

    [Fact]
    public async Task Paginas_de_acesso_ligam_entre_si_no_endereco_do_estabelecimento()
    {
        var navegador = Aplicacao.Navegador();
        var esqueci = $"href=\"/{StudioBella.Slug}/painel/esqueci-a-senha\"";

        Assert.Contains(esqueci, await navegador.GetStringAsync(LoginDe(StudioBella)));
        Assert.Contains($"href=\"{LoginDe(StudioBella)}\"", await navegador.GetStringAsync($"/{StudioBella.Slug}/painel/esqueci-a-senha"));
        Assert.Contains(esqueci, await navegador.GetStringAsync($"/{StudioBella.Slug}/painel/nova-senha?usuario={Guid.Empty}&token=x"));
    }

    [Fact]
    public async Task Senha_nova_curta_ou_igual_ao_email_e_recusada_no_campo()
    {
        var navegador = Aplicacao.Navegador();
        var link = await LinkDeRecuperacao(navegador, StudioBella, EmailDaAna);

        Assert.Contains("A senha precisa ter pelo menos 8 caracteres.", await (await CriarSenhaNova(navegador, link, "curta")).Content.ReadAsStringAsync());
        Assert.Contains("A senha não pode ser igual ao e-mail.", await (await CriarSenhaNova(navegador, link, EmailDaAna)).Content.ReadAsStringAsync());
        Assert.Contains("As senhas não são iguais.", await (await CriarSenhaNova(navegador, link, "senha-nova-da-ana", "outra")).Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Trocar_a_senha_derruba_as_outras_sessoes()
    {
        var celular = Aplicacao.Navegador();
        await Entrar(celular, StudioBella, EmailDaAna, SenhaDaAna);
        Assert.Contains("Studio Bella", await celular.GetStringAsync("/painel"));

        var computador = Aplicacao.Navegador();
        await CriarSenhaNova(computador, await LinkDeRecuperacao(computador, StudioBella, EmailDaAna), "senha-nova-da-ana");

        Assert.StartsWith(LoginDe(StudioBella), Formularios.Destino(await celular.GetAsync("/painel")));
    }
}
