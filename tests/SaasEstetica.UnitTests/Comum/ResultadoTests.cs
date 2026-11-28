using SaasEstetica.Application.Comum;

namespace SaasEstetica.UnitTests.Comum;

public class ResultadoTests
{
    [Fact]
    public void Ok_e_sucesso_sem_notificacoes()
    {
        Assert.True(Resultado.Ok().Sucesso);
        Assert.Empty(Resultado.Ok().Notificacoes);
    }

    [Fact]
    public void Falha_guarda_as_notificacoes_e_nao_e_sucesso()
    {
        var resultado = Resultado.Falha(new Notificacao("Senha", "Informe a senha."));

        Assert.False(resultado.Sucesso);
        Assert.Equal([new Notificacao("Senha", "Informe a senha.")], resultado.Notificacoes);
    }

    [Fact]
    public void Falha_sem_notificacao_nao_existe()
    {
        Assert.Throws<ArgumentException>(() => Resultado.Falha());
    }
}
