using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Comum;

namespace SaasEstetica.UnitTests.Acesso;

public class EntrarTests
{
    private readonly ContasFalsas _contas = new();
    private readonly EmailsFalsos _emails = new();

    private Entrar NovoEntrar() => new(_contas, new EmailDeConfirmacao(_emails, new EnderecosFalsos()), new TenantFalso());

    [Fact]
    public async Task Login_certo_e_sucesso_e_tira_os_espacos_do_email()
    {
        var resultado = await NovoEntrar().ExecutarAsync("  ana@studio.com ", "senha-certa", true, CancellationToken.None);

        Assert.True(resultado.Sucesso);
        Assert.Equal(["entrar ana@studio.com True"], _contas.Chamadas);
    }

    [Fact]
    public async Task Login_recusado_nao_diz_se_foi_o_email_ou_a_senha()
    {
        _contas.ResultadoDoLogin = ResultadoDoLogin.Recusado;

        var resultado = await NovoEntrar().ExecutarAsync("ana@studio.com", "errada", false, CancellationToken.None);

        Assert.Equal([new Notificacao(Notificacao.Geral, "E-mail ou senha incorretos.")], resultado.Notificacoes);
    }

    [Fact]
    public async Task Conta_bloqueada_avisa_o_tempo_de_espera()
    {
        _contas.ResultadoDoLogin = ResultadoDoLogin.Bloqueado;

        var resultado = await NovoEntrar().ExecutarAsync("ana@studio.com", "qualquer", false, CancellationToken.None);

        Assert.Equal([new Notificacao(Notificacao.Geral, "Muitas tentativas. Tente de novo em 15 minutos.")], resultado.Notificacoes);
    }

    [Theory]
    [InlineData("", "senha", "Email", "Informe o e-mail.")]
    [InlineData("   ", "senha", "Email", "Informe o e-mail.")]
    [InlineData("ana@studio.com", "", "Senha", "Informe a senha.")]
    public async Task Campo_vazio_volta_no_proprio_campo_sem_tentar_entrar(string email, string senha, string campo, string mensagem)
    {
        var resultado = await NovoEntrar().ExecutarAsync(email, senha, false, CancellationToken.None);

        Assert.Equal([new Notificacao(campo, mensagem)], resultado.Notificacoes);
        Assert.Empty(_contas.Chamadas);
    }

    [Fact]
    public async Task Sair_encerra_a_sessao()
    {
        await new Sair(_contas).ExecutarAsync();

        Assert.Equal(["sair"], _contas.Chamadas);
    }

    [Fact]
    public async Task Conta_sem_confirmacao_pede_a_confirmacao_e_recebe_um_link_novo()
    {
        var usuarioId = Guid.CreateVersion7();
        _contas.ResultadoDoLogin = ResultadoDoLogin.EmailNaoConfirmado;
        _contas.Confirmacao = new PedidoDeConfirmacao(usuarioId, "carla@studio.com", "Carla Souza", "TOKEN");

        var resultado = await NovoEntrar().ExecutarAsync("carla@studio.com", "senha-certa", false, CancellationToken.None);

        Assert.Equal([new Notificacao(Notificacao.Geral, Entrar.EmailNaoConfirmado)], resultado.Notificacoes);
        Assert.Contains("confirmar carla@studio.com", _contas.Chamadas);
        var (para, _, texto) = Assert.Single(_emails.Enviados);
        Assert.Equal("carla@studio.com", para);
        Assert.Contains($"https://exemplo/studio-bella/painel/confirmar-email?usuario={usuarioId}&token=TOKEN", texto);
    }

    [Fact]
    public async Task Link_enviado_ha_pouco_nao_e_reenviado_mas_a_mensagem_e_a_mesma()
    {
        _contas.ResultadoDoLogin = ResultadoDoLogin.EmailNaoConfirmado;
        _contas.Confirmacao = null;

        var resultado = await NovoEntrar().ExecutarAsync("carla@studio.com", "senha-certa", false, CancellationToken.None);

        Assert.Equal([new Notificacao(Notificacao.Geral, Entrar.EmailNaoConfirmado)], resultado.Notificacoes);
        Assert.Empty(_emails.Enviados);
    }

    [Fact]
    public async Task Email_fora_do_ar_nao_muda_a_resposta_do_login()
    {
        _contas.ResultadoDoLogin = ResultadoDoLogin.EmailNaoConfirmado;
        _contas.Confirmacao = new PedidoDeConfirmacao(Guid.CreateVersion7(), "carla@studio.com", "Carla", "TOKEN");
        _emails.ForaDoAr = true;

        var resultado = await NovoEntrar().ExecutarAsync("carla@studio.com", "senha-certa", false, CancellationToken.None);

        Assert.Equal([new Notificacao(Notificacao.Geral, Entrar.EmailNaoConfirmado)], resultado.Notificacoes);
    }

    [Fact]
    public void Mensagem_da_conta_sem_confirmacao_diz_a_validade_do_link() =>
        Assert.Equal("Falta confirmar o seu e-mail. Enviamos um link para você, que vale por 48 horas. Se não encontrar, veja a caixa de spam.", Entrar.EmailNaoConfirmado);
}
