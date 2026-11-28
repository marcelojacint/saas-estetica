using SaasEstetica.Application.Tenancy;
using SaasEstetica.Domain.Tenants;

namespace SaasEstetica.IntegrationTests.Infraestrutura;

/// <summary>ITenantContext de teste: o tenant que o teste escolher, ou nenhum, e o acesso da Plataforma ligado ou não.</summary>
public sealed class TenantFixo(Guid? tenantId = null, bool acessoDaPlataforma = false) : ITenantContext
{
    public TenantAtual? Atual { get; } = tenantId is { } id
        ? new TenantAtual(id, $"tenant-{id:N}", "Tenant de teste", StatusDoTenant.Ativo, Tenant.FusoPadrao)
        : null;

    public bool AcessoDaPlataforma { get; } = acessoDaPlataforma;
}
