using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using SaasEstetica.Domain;
using SaasEstetica.Domain.Tenants;

namespace SaasEstetica.Infrastructure.Persistencia;

public class SaasEsteticaDbContext : DbContext
{
    public SaasEsteticaDbContext(DbContextOptions<SaasEsteticaDbContext> options)
        : base(options)
    {
    }

    /// <summary>Para contextos derivados, como o dos testes de integração.</summary>
    protected SaasEsteticaDbContext(DbContextOptions options)
        : base(options)
    {
    }

    /// <summary>Catálogo de tenants (global, sem filtro de tenant).</summary>
    public DbSet<Tenant> Tenants => Set<Tenant>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SaasEsteticaDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Conventions.Add(_ => new IdGeradoNaAplicacao());

    /// <summary>
    /// O Id de toda <see cref="Entidade"/> vem da aplicação, então o EF não deve gerá-lo.
    /// Com ValueGenerated.Never, uma entidade nova alcançada por navegação entra como Added;
    /// sem isso, o EF vê o Id preenchido, supõe que ela já existe e tenta um UPDATE.
    /// </summary>
    private sealed class IdGeradoNaAplicacao : IModelFinalizingConvention
    {
        public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
        {
            foreach (var tipo in modelBuilder.Metadata.GetEntityTypes().Where(t => t.ClrType.IsAssignableTo(typeof(Entidade))))
                tipo.FindProperty(nameof(Entidade.Id))?.Builder.ValueGenerated(ValueGenerated.Never);
        }
    }
}
