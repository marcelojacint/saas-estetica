using SaasEstetica.Application.Tenancy;
using SaasEstetica.Domain.Tenants;

namespace SaasEstetica.IntegrationTests.Infraestrutura;

/// <summary>ITenantContext de teste: o tenant que o teste escolher, ou nenhum.</summary>
public sealed class TenantFixo(Guid? tenantId = null) : ITenantContext
{
    public TenantAtual? Atual { get; } = tenantId is { } id
        ? new TenantAtual(id, $"tenant-{id:N}", "Tenant de teste", StatusDoTenant.Ativo, Tenant.FusoPadrao)
        : null;
}
