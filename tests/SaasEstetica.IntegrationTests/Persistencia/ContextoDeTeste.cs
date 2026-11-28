using Microsoft.EntityFrameworkCore;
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

/// <summary>O contexto da aplicação com a entidade de teste a mais. O banco é criado com EnsureCreated, sem migrations.</summary>
public sealed class ContextoDeTeste(DbContextOptions<ContextoDeTeste> options) : SaasEsteticaDbContext(options)
{
    public DbSet<EntidadeDeTeste> Entidades => Set<EntidadeDeTeste>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<EntidadeDeTeste>().ToTable("EntidadesDeTeste");
    }
}
