using Microsoft.EntityFrameworkCore;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Infrastructure.Persistencia;

namespace SaasEstetica.Infrastructure.Tenancy;

internal sealed class CatalogoDeTenants(SaasEsteticaDbContext contexto) : ICatalogoDeTenants
{
    public Task<TenantAtual?> BuscarPorSlugAsync(string slug, CancellationToken cancellationToken) =>
        contexto.Tenants.AsNoTracking()
            .Where(t => t.Slug == slug)
            .Select(t => new TenantAtual(t.Id, t.Slug, t.Nome, t.Status, t.Fuso))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<TenantAtual?> BuscarPorIdAsync(Guid id, CancellationToken cancellationToken) =>
        contexto.Tenants.AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new TenantAtual(t.Id, t.Slug, t.Nome, t.Status, t.Fuso))
            .SingleOrDefaultAsync(cancellationToken);
}
