using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Domain;
using SaasEstetica.Domain.Assinaturas;
using SaasEstetica.Domain.Documentos;
using SaasEstetica.Domain.Tenants;
using SaasEstetica.Infrastructure.Identidade;

namespace SaasEstetica.Infrastructure.Persistencia;

/// <summary>
/// Contexto da aplicação. Herda do contexto do Identity (só usuários, sem papéis por enquanto) para que as
/// tabelas de login passem pelo mesmo isolamento de tenant que o resto.
/// </summary>
public class SaasEsteticaDbContext : IdentityUserContext<Usuario, Guid, ClaimDoUsuario, LoginDoUsuario, TokenDoUsuario>
{
    /// <summary>Nome do filtro de consulta por tenant. Só a área Plataforma pode ignorá-lo, e só ele.</summary>
    public const string FiltroDoTenant = "Tenant";

    private readonly ITenantContext _tenant;

    public SaasEsteticaDbContext(DbContextOptions<SaasEsteticaDbContext> options, ITenantContext tenant)
        : base(options) => _tenant = tenant;

    /// <summary>Para contextos derivados, como o dos testes de integração.</summary>
    protected SaasEsteticaDbContext(DbContextOptions options, ITenantContext tenant)
        : base(options) => _tenant = tenant;

    /// <summary>Tenant da requisição, ou nenhum. O TenantInterceptor confere as gravações contra ele.</summary>
    internal Guid? TenantIdAtual => _tenant.Atual?.Id;

    /// <summary>A Plataforma pediu acesso a todos os tenants. O SessaoDoTenantInterceptor leva isso para a sessão do banco.</summary>
    internal bool AcessoDaPlataforma => _tenant.AcessoDaPlataforma;

    // Sem tenant, o filtro compara com Guid.Empty e a consulta não devolve nada.
    private Guid TenantIdDoFiltro => _tenant.Atual?.Id ?? Guid.Empty;

    /// <summary>Catálogo de tenants (global, sem filtro de tenant).</summary>
    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<Assinatura> Assinaturas => Set<Assinatura>();

    public DbSet<AceiteDeDocumento> AceitesDeDocumentos => Set<AceiteDeDocumento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Primeiro a configuração padrão do Identity; as nossas ajustam por cima (nomes, índices por tenant).
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SaasEsteticaDbContext).Assembly);

        // Toda entidade ITenantOwned: só enxerga o tenant atual (primeira barreira de isolamento) e aponta para a
        // empresa por chave estrangeira (banco único, ADR 0005). Fica por último para pegar tudo o que já está no
        // modelo (contextos derivados registram antes de chamar a base).
        var doTenant = modelBuilder.Model.GetEntityTypes()
            .Where(t => t.BaseType is null && t.ClrType.IsAssignableTo(typeof(ITenantOwned)))
            .Select(t => t.ClrType)
            .ToList();
        foreach (var tipo in doTenant)
            ConfigurarDoTenantMetodo.MakeGenericMethod(tipo).Invoke(this, [modelBuilder]);
    }

    private static readonly System.Reflection.MethodInfo ConfigurarDoTenantMetodo =
        typeof(SaasEsteticaDbContext).GetMethod(nameof(ConfigurarDoTenant), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;

    private void ConfigurarDoTenant<TEntidade>(ModelBuilder modelBuilder)
        where TEntidade : class, ITenantOwned
    {
        var entidade = modelBuilder.Entity<TEntidade>();
        entidade.HasQueryFilter(FiltroDoTenant, e => e.TenantId == TenantIdDoFiltro);

        // Sem exclusão em cascata: apagar uma empresa com dados é recusado; a saída de uma empresa passa pela
        // política de retenção (PRD, seção 5.4), não por um DELETE.
        entidade.HasOne<Tenant>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Restrict);
    }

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
