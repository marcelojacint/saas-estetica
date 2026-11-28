using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Comum;

namespace SaasEstetica.UnitTests.Acesso;

public class EntrarTests
{
    private readonly ContasFalsas _contas = new();

    [Fact]
    public async Task Login_certo_e_sucesso_e_tira_os_espacos_do_email()
    {
        var resultado = await new Entrar(_contas).ExecutarAsync("  ana@studio.com ", "senha-certa", true, CancellationToken.None);

        Assert.True(resultado.Sucesso);
        Assert.Equal(["entrar ana@studio.com True"], _contas.Chamadas);
    }

    [Fact]
    public async Task Login_recusado_nao_diz_se_foi_o_email_ou_a_senha()
    {
        _contas.ResultadoDoLogin = ResultadoDoLogin.Recusado;

        var resultado = await new Entrar(_contas).ExecutarAsync("ana@studio.com", "errada", false, CancellationToken.None);

        Assert.Equal([new Notificacao(Notificacao.Geral, "E-mail ou senha incorretos.")], resultado.Notificacoes);
    }

    [Fact]
    public async Task Conta_bloqueada_avisa_o_tempo_de_espera()
    {
        _contas.ResultadoDoLogin = ResultadoDoLogin.Bloqueado;

        var resultado = await new Entrar(_contas).ExecutarAsync("ana@studio.com", "qualquer", false, CancellationToken.None);

        Assert.Equal([new Notificacao(Notificacao.Geral, "Muitas tentativas. Tente de novo em 15 minutos.")], resultado.Notificacoes);
    }

    [Theory]
    [InlineData("", "senha", "Email", "Informe o e-mail.")]
    [InlineData("   ", "senha", "Email", "Informe o e-mail.")]
    [InlineData("ana@studio.com", "", "Senha", "Informe a senha.")]
    public async Task Campo_vazio_volta_no_proprio_campo_sem_tentar_entrar(string email, string senha, string campo, string mensagem)
    {
        var resultado = await new Entrar(_contas).ExecutarAsync(email, senha, false, CancellationToken.None);

        Assert.Equal([new Notificacao(campo, mensagem)], resultado.Notificacoes);
        Assert.Empty(_contas.Chamadas);
    }

    [Fact]
    public async Task Sair_encerra_a_sessao()
    {
        await new Sair(_contas).ExecutarAsync();

        Assert.Equal(["sair"], _contas.Chamadas);
    }
}
