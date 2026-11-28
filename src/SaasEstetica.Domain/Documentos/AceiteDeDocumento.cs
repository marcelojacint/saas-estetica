namespace SaasEstetica.Domain.Documentos;

public enum DocumentoLegal : byte
{
    TermosDeUso = 1,
    PoliticaDePrivacidade = 2,
}

/// <summary>
/// Prova de que uma conta aceitou uma versão de um documento legal (LGPD). Só é incluído, nunca alterado.
/// O versionamento dos documentos e o novo aceite no login são do card E12-01.
/// </summary>
public sealed class AceiteDeDocumento : Entidade, ITenantOwned
{
    public AceiteDeDocumento(Guid usuarioId, DocumentoLegal documento, string versao, DateTimeOffset aceitoEm)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(versao);
        UsuarioId = usuarioId;
        Documento = documento;
        Versao = versao;
        AceitoEm = aceitoEm;
    }

    public Guid TenantId { get; private set; }

    public Guid UsuarioId { get; private set; }

    public DocumentoLegal Documento { get; private set; }

    public string Versao { get; private set; }

    public DateTimeOffset AceitoEm { get; private set; }
}
