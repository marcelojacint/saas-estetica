using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Domain.Tenants;
using SaasEstetica.Infrastructure.Persistencia;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Tenancy;

[Collection(ColecaoSqlServer.Nome)]
public class CatalogoDeTenantsTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly AplicacaoDeTeste _aplicacao = new(sqlServer.NovoBanco());

    public Task InitializeAsync() => _aplicacao.AplicarMigrations();

    public async Task DisposeAsync() => await _aplicacao.DisposeAsync();

    [Fact]
    public async Task Busca_pelo_slug_e_pelo_id_devolvem_o_mesmo_tenant()
    {
        var tenant = await _aplicacao.CriarTenant("Studio Bella");
        using var escopo = _aplicacao.Services.CreateScope();
        var catalogo = escopo.ServiceProvider.GetRequiredService<ICatalogoDeTenants>();

        var porSlug = await catalogo.BuscarPorSlugAsync(tenant.Slug, CancellationToken.None);
        var porId = await catalogo.BuscarPorIdAsync(tenant.Id, CancellationToken.None);

        Assert.Equal(new TenantAtual(tenant.Id, tenant.Slug, "Studio Bella", StatusDoTenant.Ativo, "America/Sao_Paulo"), porSlug);
        Assert.Equal(porSlug, porId);
    }

    [Fact]
    public async Task Slug_ou_id_desconhecido_nao_devolve_nada()
    {
        using var escopo = _aplicacao.Services.CreateScope();
        var catalogo = escopo.ServiceProvider.GetRequiredService<ICatalogoDeTenants>();

        Assert.Null(await catalogo.BuscarPorSlugAsync("nao-existe", CancellationToken.None));
        Assert.Null(await catalogo.BuscarPorIdAsync(Guid.CreateVersion7(), CancellationToken.None));
    }

    [Fact]
    public async Task Dois_estabelecimentos_nao_podem_ter_o_mesmo_slug()
    {
        var existente = await _aplicacao.CriarTenant("Studio Bella");
        using var escopo = _aplicacao.Services.CreateScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<SaasEsteticaDbContext>();

        contexto.Add(new Tenant(existente.Slug, "Outro Studio"));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
    }
}
