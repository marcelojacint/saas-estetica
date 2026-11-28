using SaasEstetica.Domain.Assinaturas;
using SaasEstetica.Domain.Documentos;

namespace SaasEstetica.UnitTests.Domain;

/// <summary>Spec 037, FR-009 e FR-011: assinatura em teste de 14 dias e aceite dos documentos.</summary>
public class AssinaturaTests
{
    private static readonly DateTimeOffset Agora = new(2026, 11, 28, 15, 30, 0, TimeSpan.Zero);

    [Fact]
    public void Teste_gratis_comeca_agora_e_dura_14_dias()
    {
        var assinatura = Assinatura.IniciarTeste(Agora);

        Assert.Equal(SituacaoDaAssinatura.EmTeste, assinatura.Situacao);
        Assert.Equal(Agora, assinatura.TesteComecaEm);
        Assert.Equal(new DateTimeOffset(2026, 12, 12, 15, 30, 0, TimeSpan.Zero), assinatura.TesteTerminaEm);
    }

    [Fact]
    public void Situacao_zero_nao_e_uma_situacao_valida() =>
        Assert.False(Enum.IsDefined((SituacaoDaAssinatura)0));

    [Fact]
    public void Aceite_guarda_a_conta_o_documento_a_versao_e_a_hora()
    {
        var usuario = Guid.CreateVersion7();

        var aceite = new AceiteDeDocumento(usuario, DocumentoLegal.PoliticaDePrivacidade, "0.1", Agora);

        Assert.Equal(usuario, aceite.UsuarioId);
        Assert.Equal(DocumentoLegal.PoliticaDePrivacidade, aceite.Documento);
        Assert.Equal("0.1", aceite.Versao);
        Assert.Equal(Agora, aceite.AceitoEm);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Aceite_sem_versao_e_recusado(string versao) =>
        Assert.ThrowsAny<ArgumentException>(() => new AceiteDeDocumento(Guid.CreateVersion7(), DocumentoLegal.TermosDeUso, versao, Agora));

    [Fact]
    public void Documento_zero_nao_e_um_documento_valido() =>
        Assert.False(Enum.IsDefined((DocumentoLegal)0));
}
