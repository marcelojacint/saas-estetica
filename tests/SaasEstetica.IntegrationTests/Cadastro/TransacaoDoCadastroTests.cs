using System.Net;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Cadastro;

/// <summary>Spec 037, FR-011 e FR-013: o cadastro grava tudo ou nada, e a falha do e-mail não desfaz nada.</summary>
public class TransacaoDoCadastroTests(SqlServerFixture sqlServer) : CenarioDeCadastro(sqlServer)
{
    [Fact]
    public async Task Falha_no_ultimo_passo_nao_deixa_nada_gravado()
    {
        // O último INSERT do cadastro (os aceites) falha no banco: o estabelecimento, a conta e a assinatura também não podem ficar.
        await Sql.Executar(Aplicacao.Banco, """
            CREATE TRIGGER dbo.FalhaNoAceite ON dbo.AceitesDeDocumentos AFTER INSERT
            AS THROW 50000, 'Falha forçada pelo teste.', 1;
            """);

        var resposta = await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());

        Assert.Equal(HttpStatusCode.InternalServerError, resposta.StatusCode);
        Assert.Equal(0, await QuantosTenants());
        Assert.Equal(0, await LinhasEmTodosOsTenants("Usuarios"));
        Assert.Equal(0, await LinhasEmTodosOsTenants("Assinaturas"));
        Assert.Equal(0, await LinhasEmTodosOsTenants("AceitesDeDocumentos"));
        Assert.Empty(Aplicacao.Emails.Enviados);
    }

    [Fact]
    public async Task Depois_de_uma_falha_o_mesmo_endereco_pode_ser_usado()
    {
        await Sql.Executar(Aplicacao.Banco, """
            CREATE TRIGGER dbo.FalhaNoAceite ON dbo.AceitesDeDocumentos AFTER INSERT
            AS THROW 50000, 'Falha forçada pelo teste.', 1;
            """);
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());
        await Sql.Executar(Aplicacao.Banco, "DROP TRIGGER dbo.FalhaNoAceite;");

        var resposta = await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());

        Assert.Equal("/cadastro/confirme-seu-email", Formularios.Destino(resposta));
        Assert.NotNull(await TenantDe("studio-bella"));
    }

    [Fact]
    public async Task Email_fora_do_ar_nao_desfaz_o_cadastro()
    {
        Aplicacao.Emails.ForaDoAr = true;
        var navegador = Aplicacao.Navegador();

        var resposta = await Cadastrar(navegador, DadosDaCarla());

        Assert.Equal("/cadastro/confirme-seu-email", Formularios.Destino(resposta));
        Assert.Contains("Confirme seu e-mail", await navegador.GetStringAsync("/cadastro/confirme-seu-email"));
        Assert.NotNull(await TenantDe("studio-bella"));
    }

    [Fact]
    public async Task Email_de_confirmacao_sai_depois_do_cadastro()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());

        var email = Assert.Single(Aplicacao.Emails.Enviados);
        Assert.Equal(EmailDaCarla, email.Para);
        Assert.Equal("Studio Bella: confirme seu e-mail para liberar o painel", email.Assunto);
        Assert.StartsWith("/studio-bella/painel/confirmar-email?usuario=", LinkDeConfirmacao());
    }
}
