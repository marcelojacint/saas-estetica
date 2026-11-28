namespace SaasEstetica.Domain;

/// <summary>
/// Base das entidades persistidas. O Id nasce na aplicação (Guid v7), o que permite copiar os dados
/// de um tenant para outro banco sem colisão. As datas de auditoria são preenchidas na gravação.
/// </summary>
public abstract class Entidade
{
    public Guid Id { get; private init; } = Guid.CreateVersion7();

    public DateTimeOffset CriadoEm { get; private set; }

    public DateTimeOffset? AtualizadoEm { get; private set; }
}
