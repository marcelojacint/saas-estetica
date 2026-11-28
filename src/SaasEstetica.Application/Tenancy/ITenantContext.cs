using SaasEstetica.Domain.Tenants;

namespace SaasEstetica.Application.Tenancy;

/// <summary>
/// O estabelecimento da requisição atual. Fica vazio fora de um estabelecimento: página inicial,
/// área Plataforma e jobs que ainda não escolheram um tenant.
/// </summary>
public interface ITenantContext
{
    TenantAtual? Atual { get; }
}

/// <summary>Os dados do catálogo que a requisição precisa do tenant.</summary>
public sealed record TenantAtual(Guid Id, string Slug, string Nome, StatusDoTenant Status, string Fuso);

/// <summary>Consulta o catálogo de tenants, que é global e não passa pelo filtro de tenant.</summary>
public interface ICatalogoDeTenants
{
    Task<TenantAtual?> BuscarPorSlugAsync(string slug, CancellationToken cancellationToken);

    Task<TenantAtual?> BuscarPorIdAsync(Guid id, CancellationToken cancellationToken);
}

public static class ClaimsDoTenant
{
    /// <summary>Claim com o Id do tenant do usuário logado na equipe. Quem emite é o login (card E03-01).</summary>
    public const string TenantId = "tenant_id";
}
