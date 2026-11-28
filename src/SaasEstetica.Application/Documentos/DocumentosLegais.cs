using SaasEstetica.Domain.Documentos;

namespace SaasEstetica.Application.Documentos;

/// <summary>A versão de um documento que alguém aceitou.</summary>
public sealed record VersaoDeDocumento(DocumentoLegal Documento, string Versao);

/// <summary>Um documento com a versão e a data da versão em vigor.</summary>
public sealed record DocumentoVigente(VersaoDeDocumento Versao, DateOnly Data);

/// <summary>
/// Termos de uso e política de privacidade em vigor. O texto fica nas páginas /termos e /privacidade e muda
/// junto com a versão daqui. O card E12-01 leva as versões para o banco e pede novo aceite no login.
/// </summary>
public static class DocumentosLegais
{
    public static DocumentoVigente TermosDeUso { get; } = new(new(DocumentoLegal.TermosDeUso, "0.1"), new DateOnly(2026, 11, 28));

    public static DocumentoVigente PoliticaDePrivacidade { get; } = new(new(DocumentoLegal.PoliticaDePrivacidade, "0.1"), new DateOnly(2026, 11, 28));

    /// <summary>O que o cadastro registra como aceito: as duas versões em vigor.</summary>
    public static IReadOnlyList<VersaoDeDocumento> Vigentes { get; } = [TermosDeUso.Versao, PoliticaDePrivacidade.Versao];
}
