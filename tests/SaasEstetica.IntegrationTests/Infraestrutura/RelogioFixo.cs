namespace SaasEstetica.IntegrationTests.Infraestrutura;

/// <summary>Relógio parado num instante conhecido, que o teste avança quando precisa.</summary>
public sealed class RelogioFixo(DateTimeOffset agora) : TimeProvider
{
    private DateTimeOffset _agora = agora;

    public override DateTimeOffset GetUtcNow() => _agora;

    public void Avancar(TimeSpan tempo) => _agora += tempo;
}
