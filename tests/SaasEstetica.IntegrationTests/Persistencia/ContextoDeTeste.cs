using Microsoft.EntityFrameworkCore;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Domain;
using SaasEstetica.Infrastructure.Persistencia;

namespace SaasEstetica.IntegrationTests.Persistencia;

/// <summary>Entidade que só existe nos testes, para exercitar as convenções antes de haver entidades reais.</summary>
public sealed class EntidadeDeTeste(string nome) : Entidade
{
    public string Nome { get; private set; } = nome;

    public DateTimeOffset? AgendadoPara { get; set; }

    public void Renomear(string nome) => Nome = nome;
}

/// <summary>Dado de estabelecimento de teste, para exercitar as barreiras de isolamento.</summary>
public sealed class RegistroDoTenant(string descricao) : Entidade, ITenantOwned
{
    public Guid TenantId { get; private set; }

    public string Descricao { get; private set; } = descricao;

    public void Descrever(string descricao) => Descricao = descricao;
}

/// <summary>O contexto da aplicação com as entidades de teste a mais. O banco é criado com EnsureCreated, sem migrations.</summary>
public sealed class ContextoDeTeste(DbContextOptions<ContextoDeTeste> options, ITenantContext tenant) : SaasEsteticaDbContext(options, tenant)
{
    public DbSet<EntidadeDeTeste> Entidades => Set<EntidadeDeTeste>();

    public DbSet<RegistroDoTenant> Registros => Set<RegistroDoTenant>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // As entidades entram antes da base, que aplica o filtro de tenant em tudo o que já está no modelo.
        modelBuilder.Entity<EntidadeDeTeste>().ToTable("EntidadesDeTeste");
        modelBuilder.Entity<RegistroDoTenant>().ToTable("RegistrosDoTenant");
        base.OnModelCreating(modelBuilder);
    }
}
