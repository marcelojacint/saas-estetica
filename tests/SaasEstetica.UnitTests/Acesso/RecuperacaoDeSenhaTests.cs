using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Comum;

namespace SaasEstetica.UnitTests.Acesso;

public class RecuperacaoDeSenhaTests
{
    private readonly ContasFalsas _contas = new();
    private readonly EmailsFalsos _emails = new();

    private PedirRecuperacaoDeSenha Pedir() => new(_contas, _emails, new EnderecosFalsos(), new TenantFalso());

    [Fact]
    public async Task Conta_existente_recebe_o_link_do_estabelecimento_por_email()
    {
        var usuarioId = Guid.CreateVersion7();
        _contas.Pedido = new PedidoDeRecuperacao(usuarioId, "ana@studio.com", "TOKEN");

        var resultado = await Pedir().ExecutarAsync(" ana@studio.com ", CancellationToken.None);

        Assert.True(resultado.Sucesso);
        var (para, assunto, texto) = Assert.Single(_emails.Enviados);
        Assert.Equal("ana@studio.com", para);
        Assert.Equal("Crie uma senha nova para o Studio Bella", assunto);
        Assert.Contains($"https://exemplo/studio-bella/painel/nova-senha?usuario={usuarioId}&token=TOKEN", texto);
        Assert.Contains("1 hora", texto);
    }

    [Fact]
    public async Task Email_sem_conta_tem_a_mesma_resposta_e_nao_envia_nada()
    {
        var resultado = await Pedir().ExecutarAsync("ninguem@studio.com", CancellationToken.None);

        Assert.True(resultado.Sucesso);
        Assert.Empty(_emails.Enviados);
    }

    [Fact]
    public async Task Pedido_sem_email_volta_no_campo()
    {
        var resultado = await Pedir().ExecutarAsync(" ", CancellationToken.None);

        Assert.Equal([new Notificacao("Email", "Informe o e-mail.")], resultado.Notificacoes);
        Assert.Empty(_contas.Chamadas);
    }

    [Fact]
    public async Task Senha_nova_valida_redefine()
    {
        var resultado = await new RedefinirSenha(_contas).ExecutarAsync(Guid.CreateVersion7(), "TOKEN", "senha-nova-1", "senha-nova-1", CancellationToken.None);

        Assert.True(resultado.Sucesso);
    }

    [Theory]
    [InlineData("", "", "Senha", "Informe a senha nova.")]
    [InlineData("senha-nova-1", "outra-senha", "Confirmacao", "As senhas não são iguais.")]
    public async Task Senha_vazia_ou_diferente_da_confirmacao_volta_no_campo(string senha, string confirmacao, string campo, string mensagem)
    {
        var resultado = await new RedefinirSenha(_contas).ExecutarAsync(Guid.CreateVersion7(), "TOKEN", senha, confirmacao, CancellationToken.None);

        Assert.Equal([new Notificacao(campo, mensagem)], resultado.Notificacoes);
        Assert.Empty(_contas.Chamadas);
    }

    [Theory]
    [InlineData(ResultadoDaRedefinicao.SenhaCurta, "Senha", "A senha precisa ter pelo menos 8 caracteres.")]
    [InlineData(ResultadoDaRedefinicao.SenhaIgualAoEmail, "Senha", "A senha não pode ser igual ao e-mail.")]
    [InlineData(ResultadoDaRedefinicao.LinkInvalido, "", "Este link expirou ou já foi usado. Peça um novo.")]
    public async Task Recusa_da_redefinicao_vira_mensagem(ResultadoDaRedefinicao recusa, string campo, string mensagem)
    {
        _contas.ResultadoDaRedefinicao = recusa;

        var resultado = await new RedefinirSenha(_contas).ExecutarAsync(Guid.CreateVersion7(), "TOKEN", "senha-nova-1", "senha-nova-1", CancellationToken.None);

        Assert.Equal([new Notificacao(campo, mensagem)], resultado.Notificacoes);
    }
}
