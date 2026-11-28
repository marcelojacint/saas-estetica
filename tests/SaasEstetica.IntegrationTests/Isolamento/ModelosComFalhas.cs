using Microsoft.EntityFrameworkCore;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Domain;
using SaasEstetica.Infrastructure.Persistencia;

namespace SaasEstetica.IntegrationTests.Isolamento;

// Modelos com os erros que as regras de isolamento precisam pegar. Nunca vão para um banco.

/// <summary>Tem TenantId, mas esqueceu o ITenantOwned: ficaria sem filtro de consulta e sem interceptador.</summary>
public sealed class EntidadeEsquecida(string nome) : Entidade
{
    public Guid TenantId { get; private set; }

    public string Nome { get; private set; } = nome;
}

/// <summary>E-mail único no sistema inteiro: a mesma cliente não poderia existir em dois estabelecimentos.</summary>
public sealed class ClienteComEmailUnicoGlobal(string email) : Entidade, ITenantOwned
{
    public Guid TenantId { get; private set; }

    public string Email { get; private set; } = email;
}

/// <summary>O jeito certo: e-mail único dentro de cada estabelecimento.</summary>
public sealed class ClienteComEmailUnicoPorTenant(string email) : Entidade, ITenantOwned
{
    public Guid TenantId { get; private set; }

    public string Email { get; private set; } = email;
}

public sealed class ContextoComFalhas(DbContextOptions<ContextoComFalhas> options, ITenantContext tenant) : SaasEsteticaDbContext(options, tenant)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EntidadeEsquecida>();
        modelBuilder.Entity<ClienteComEmailUnicoGlobal>().HasIndex(c => c.Email).IsUnique();
        modelBuilder.Entity<ClienteComEmailUnicoPorTenant>().HasIndex(c => new { c.TenantId, c.Email }).IsUnique();
        base.OnModelCreating(modelBuilder);
    }
}

/// <summary>Dado de estabelecimento num DbContext que não herda do SaasEsteticaDbContext: sem a convenção do filtro.</summary>
public sealed class RegistroForaDoContextoDaAplicacao(string descricao) : Entidade, ITenantOwned
{
    public Guid TenantId { get; private set; }

    public string Descricao { get; private set; } = descricao;
}

public sealed class ContextoSemConvencao(DbContextOptions<ContextoSemConvencao> options) : DbContext(options)
{
    public DbSet<RegistroForaDoContextoDaAplicacao> Registros => Set<RegistroForaDoContextoDaAplicacao>();
}
