using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using SaasEstetica.Domain;
using SaasEstetica.Infrastructure;
using SaasEstetica.Infrastructure.Persistencia;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Persistencia;

/// <summary>
/// Convenções conferidas no modelo do EF, sem banco. Valem para o contexto da aplicação
/// e para o de teste, que garante que a convenção funciona mesmo antes de haver entidades reais.
/// </summary>
public class ModeloTests
{
    // Nenhuma conexão é aberta: o modelo do EF é montado só com o provedor configurado.
    private const string SemBanco = "Server=127.0.0.1;Database=modelo";

    public static TheoryData<string> Contextos => new(nameof(SaasEsteticaDbContext), nameof(ContextoDeTeste));

    [Theory]
    [MemberData(nameof(Contextos))]
    public void Id_das_entidades_nao_e_gerado_pelo_EF_nem_pelo_banco(string contexto)
    {
        var entidades = Modelo(contexto).GetEntityTypes().Where(t => t.ClrType.IsAssignableTo(typeof(Entidade)));

        Assert.All(entidades, t => Assert.Equal(ValueGenerated.Never, t.FindPrimaryKey()!.Properties.Single().ValueGenerated));
    }

    [Theory]
    [MemberData(nameof(Contextos))]
    public void Nenhuma_entidade_guarda_data_em_DateTime(string contexto)
    {
        var comDateTime = Modelo(contexto).GetEntityTypes()
            .SelectMany(t => t.GetProperties())
            .Where(p => (Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType) == typeof(DateTime))
            .Select(p => $"{p.DeclaringType.DisplayName()}.{p.Name}");

        Assert.Empty(comDateTime);
    }

    [Theory]
    [MemberData(nameof(Contextos))]
    public void Toda_entidade_do_tenant_tem_o_filtro_de_tenant(string contexto)
    {
        var doTenant = Modelo(contexto).GetEntityTypes().Where(t => t.ClrType.IsAssignableTo(typeof(ITenantOwned))).ToList();

        Assert.All(doTenant, t => Assert.NotNull(t.FindDeclaredQueryFilter(SaasEsteticaDbContext.FiltroDoTenant)));
    }

    [Fact]
    public void Contexto_de_teste_tem_uma_entidade_do_tenant()
    {
        Assert.NotNull(Modelo(nameof(ContextoDeTeste)).FindEntityType(typeof(RegistroDoTenant)));
    }

    [Fact]
    public void Migrations_acompanham_o_modelo()
    {
        using var contexto = NovoContexto();

        Assert.False(contexto.Database.HasPendingModelChanges(), "O modelo mudou sem migration. Rode dotnet ef migrations add.");
    }

    [Fact]
    public void Contexto_de_teste_tem_a_entidade_de_teste()
    {
        Assert.NotNull(Modelo(nameof(ContextoDeTeste)).FindEntityType(typeof(EntidadeDeTeste)));
    }

    private static SaasEsteticaDbContext NovoContexto() =>
        new(new DbContextOptionsBuilder<SaasEsteticaDbContext>().ConfigurarPersistencia(SemBanco, TimeProvider.System).Options, new TenantFixo());

    private static IModel Modelo(string contexto)
    {
        using DbContext instancia = contexto == nameof(ContextoDeTeste)
            ? new ContextoDeTeste(new DbContextOptionsBuilder<ContextoDeTeste>().ConfigurarPersistencia(SemBanco, TimeProvider.System).Options, new TenantFixo())
            : NovoContexto();
        return instancia.Model;
    }
}
