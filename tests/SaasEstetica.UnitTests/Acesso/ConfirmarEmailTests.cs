using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Comum;

namespace SaasEstetica.UnitTests.Acesso;

/// <summary>Spec 037, User Story 3: o link de confirmação.</summary>
public class ConfirmarEmailTests
{
    private readonly ContasFalsas _contas = new();

    [Fact]
    public async Task Link_valido_confirma_o_email()
    {
        var usuarioId = Guid.CreateVersion7();

        var resultado = await new ConfirmarEmail(_contas).ExecutarAsync(usuarioId, "TOKEN", CancellationToken.None);

        Assert.True(resultado.Sucesso);
        Assert.Equal([$"confirmar-email {usuarioId} TOKEN"], _contas.Chamadas);
    }

    [Fact]
    public async Task Link_que_nao_vale_explica_como_pedir_outro()
    {
        _contas.LinkDeConfirmacaoValido = false;

        var resultado = await new ConfirmarEmail(_contas).ExecutarAsync(Guid.CreateVersion7(), "TOKEN", CancellationToken.None);

        Assert.Equal([new Notificacao(Notificacao.Geral, ConfirmarEmail.LinkInvalido)], resultado.Notificacoes);
        Assert.Equal("Este link de confirmação não vale mais. Entre com o seu e-mail e a sua senha para receber outro.", ConfirmarEmail.LinkInvalido);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Link_sem_token_nem_chega_na_conta(string? token)
    {
        var resultado = await new ConfirmarEmail(_contas).ExecutarAsync(Guid.CreateVersion7(), token, CancellationToken.None);

        Assert.False(resultado.Sucesso);
        Assert.Empty(_contas.Chamadas);
    }
}
