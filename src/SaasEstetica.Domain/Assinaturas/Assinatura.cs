namespace SaasEstetica.Domain.Assinaturas;

public enum SituacaoDaAssinatura : byte
{
    EmTeste = 1,
}

/// <summary>
/// A assinatura do estabelecimento, uma por tenant. Nasce no cadastro em teste grátis (PRD, seção 5.1).
/// Plano, valor e cobrança chegam com os cards E04-01 e E04-02; o fim do teste é tratado no E04-07.
/// </summary>
public sealed class Assinatura : Entidade, ITenantOwned
{
    public const int DiasDeTeste = 14;

    private Assinatura()
    {
    }

    public Guid TenantId { get; private set; }

    public SituacaoDaAssinatura Situacao { get; private set; }

    public DateTimeOffset TesteComecaEm { get; private set; }

    public DateTimeOffset TesteTerminaEm { get; private set; }

    /// <summary>Teste grátis de 14 dias corridos a partir de agora, com todos os recursos.</summary>
    public static Assinatura IniciarTeste(DateTimeOffset agora) => new()
    {
        Situacao = SituacaoDaAssinatura.EmTeste,
        TesteComecaEm = agora,
        TesteTerminaEm = agora.AddDays(DiasDeTeste),
    };
}
