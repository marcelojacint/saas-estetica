namespace SaasEstetica.Domain;

/// <summary>
/// Dado de um estabelecimento (AGENTS.md, regra 1). O EF só consulta os registros do tenant atual,
/// preenche o TenantId na inclusão e recusa gravar em outro tenant. A RLS do banco é a terceira barreira.
/// </summary>
public interface ITenantOwned
{
    Guid TenantId { get; }
}
