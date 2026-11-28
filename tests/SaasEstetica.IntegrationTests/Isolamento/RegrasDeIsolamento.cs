using Microsoft.EntityFrameworkCore.Metadata;
using SaasEstetica.Domain;
using SaasEstetica.Domain.Tenants;
using SaasEstetica.Infrastructure.Persistencia;

namespace SaasEstetica.IntegrationTests.Isolamento;

/// <summary>Regras de isolamento conferidas no modelo do EF (AGENTS.md, regra 1). Cada uma devolve o que está fora da regra.</summary>
public static class RegrasDeIsolamento
{
    private const string TenantId = nameof(ITenantOwned.TenantId);

    public static IEnumerable<IEntityType> DoTenant(IModel modelo) =>
        modelo.GetEntityTypes().Where(t => t.ClrType.IsAssignableTo(typeof(ITenantOwned)));

    /// <summary>Tem TenantId mas não implementa ITenantOwned: fica sem filtro de consulta e sem interceptador.</summary>
    public static IEnumerable<string> ComTenantIdSemITenantOwned(IModel modelo) =>
        modelo.GetEntityTypes()
            .Where(t => t.FindProperty(TenantId) is not null && !t.ClrType.IsAssignableTo(typeof(ITenantOwned)))
            .Select(t => t.ClrType.Name);

    /// <summary>Entidade do tenant sem o filtro "Tenant". Tipos derivados herdam o filtro da raiz, então só a raiz é conferida.</summary>
    public static IEnumerable<string> DoTenantSemFiltro(IModel modelo) =>
        DoTenant(modelo)
            .Where(t => t.BaseType is null && t.FindDeclaredQueryFilter(SaasEsteticaDbContext.FiltroDoTenant) is null)
            .Select(t => t.ClrType.Name);

    /// <summary>
    /// Entidade do tenant sem chave estrangeira de TenantId para a empresa (Tenants): o banco aceitaria dado de
    /// empresa que não existe (ADR 0005). Tipos derivados herdam a chave da raiz.
    /// </summary>
    public static IEnumerable<string> DoTenantSemChaveParaAEmpresa(IModel modelo) =>
        DoTenant(modelo)
            .Where(t => t.BaseType is null && !t.GetForeignKeys().Any(fk =>
                fk.PrincipalEntityType.ClrType == typeof(Tenant) && fk.Properties is [{ Name: TenantId }]))
            .Select(t => t.ClrType.Name);

    /// <summary>
    /// Índice único ou chave alternativa que não começa por TenantId: a unicidade valeria entre estabelecimentos
    /// (a mesma cliente não poderia existir em dois) e revelaria dados de um tenant para outro.
    /// </summary>
    public static IEnumerable<string> UnicosSemTenantNaFrente(IModel modelo) =>
        from tipo in DoTenant(modelo)
        from propriedades in tipo.GetIndexes().Where(i => i.IsUnique).Select(i => i.Properties)
            .Concat(tipo.GetKeys().Where(k => !k.IsPrimaryKey()).Select(k => k.Properties))
        where propriedades[0].Name != TenantId
        select $"{tipo.ClrType.Name} ({string.Join(", ", propriedades.Select(p => p.Name))})";

    /// <summary>Entidade do tenant sem exemplo cadastrado: o teste de isolamento por entidade não conseguiria testá-la.</summary>
    public static IEnumerable<string> DoTenantSemExemplo(IModel modelo, IEnumerable<Type> comExemplo) =>
        DoTenant(modelo).Select(t => t.ClrType).Except(comExemplo).Select(t => t.Name);
}
