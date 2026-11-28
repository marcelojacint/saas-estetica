using System.Reflection;
using Microsoft.EntityFrameworkCore;
using SaasEstetica.Domain;
using SaasEstetica.Infrastructure;
using SaasEstetica.Infrastructure.Persistencia;
using SaasEstetica.IntegrationTests.Infraestrutura;
using SaasEstetica.IntegrationTests.Persistencia;

namespace SaasEstetica.IntegrationTests.Isolamento;

/// <summary>
/// Para cada entidade ITenantOwned do modelo (descoberta por reflexão): grava exemplos nos tenants A e B e
/// confere que A não enxerga B, pelo EF (filtro de consulta) e por SQL direto (Row-Level Security).
/// Cada barreira é testada sozinha: o banco só ganha a RLS no teste por SQL, senão a RLS esconderia
/// uma falha do filtro do EF. O modelo usado é o de teste: todas as entidades da aplicação e mais as de teste.
/// </summary>
[Collection(ColecaoSqlServer.Nome)]
public class IsolamentoPorEntidadeTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private Guid _tenantA;
    private Guid _tenantB;
    private readonly string _banco = sqlServer.NovoBanco();

    public static TheoryData<string> EntidadesDoTenant =>
        new(RegrasDeIsolamento.DoTenant(Modelos.De(Modelos.DeTeste)).Select(t => t.ClrType.Name));

    public async Task InitializeAsync()
    {
        await using var contexto = Contexto(tenant: null);
        await contexto.Database.EnsureCreatedAsync();
        _tenantA = await EmpresasDeTeste.Criar(contexto, "Empresa A");
        _tenantB = await EmpresasDeTeste.Criar(contexto, "Empresa B");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [MemberData(nameof(EntidadesDoTenant))]
    public async Task Pelo_EF_o_tenant_A_nao_enxerga_os_dados_do_B(string entidade)
    {
        var tipo = await GravarExemplosEmAeB(entidade);

        await using var comoA = Contexto(_tenantA);
        Assert.Equal([_tenantA], await TenantsVisiveis(comoA, tipo));

        await using var semTenant = Contexto(tenant: null);
        Assert.Empty(await TenantsVisiveis(semTenant, tipo));
    }

    [Theory]
    [MemberData(nameof(EntidadesDoTenant))]
    public async Task Por_SQL_direto_o_tenant_A_nao_enxerga_os_dados_do_B(string entidade)
    {
        var tabela = Tabela(await GravarExemplosEmAeB(entidade));
        await AtivarRowLevelSecurity();

        Assert.Equal(0, await Sql.EscalarNaSessao(_banco, _tenantA, $"SELECT COUNT(*) FROM {tabela} WHERE TenantId = '{_tenantB}'"));
        Assert.NotEqual(0, await Sql.EscalarNaSessao(_banco, _tenantA, $"SELECT COUNT(*) FROM {tabela} WHERE TenantId = '{_tenantA}'"));
        Assert.Equal(0, await Sql.EscalarNaSessao(_banco, null, $"SELECT COUNT(*) FROM {tabela}"));
    }

    private async Task<Type> GravarExemplosEmAeB(string entidade)
    {
        var tipo = RegrasDeIsolamento.DoTenant(Modelos.De(Modelos.DeTeste)).Single(t => t.ClrType.Name == entidade).ClrType;
        Assert.True(ExemplosDeIsolamento.Todos.TryGetValue(tipo, out var exemplo), $"Cadastre um exemplo de {entidade} em ExemplosDeIsolamento.");

        await Gravar(_tenantA, exemplo());
        await Gravar(_tenantB, exemplo());
        return tipo;
    }

    private async Task Gravar(Guid tenant, IEnumerable<object> entidades)
    {
        await using var contexto = Contexto(tenant);
        contexto.AddRange(entidades);
        await contexto.SaveChangesAsync();
    }

    // O EnsureCreated não roda as migrations: a RLS entra com os mesmos scripts delas.
    private async Task AtivarRowLevelSecurity()
    {
        foreach (var script in new[] { "seguranca/schema.sql", "seguranca/fn_PredicadoTenant.sql", "seguranca/sp_AtualizarPoliticaTenant.sql" })
            await Sql.Executar(_banco, ScriptSql.Ler(script));
        await Sql.Executar(_banco, "EXEC seguranca.sp_AtualizarPoliticaTenant;");
    }

    private ContextoDeTeste Contexto(Guid? tenant) =>
        new(new DbContextOptionsBuilder<ContextoDeTeste>().ConfigurarPersistencia(_banco, TimeProvider.System).Options, new TenantFixo(tenant));

    private static string Tabela(Type tipo)
    {
        var entidade = Modelos.De(Modelos.DeTeste).FindEntityType(tipo)!;
        return $"[{entidade.GetSchema() ?? "dbo"}].[{entidade.GetTableName()}]";
    }

    private static Task<List<Guid>> TenantsVisiveis(DbContext contexto, Type tipo) =>
        (Task<List<Guid>>)TenantsVisiveisMetodo.MakeGenericMethod(tipo).Invoke(null, [contexto])!;

    private static readonly MethodInfo TenantsVisiveisMetodo =
        typeof(IsolamentoPorEntidadeTests).GetMethod(nameof(TenantsVisiveisDe), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static Task<List<Guid>> TenantsVisiveisDe<TEntidade>(DbContext contexto)
        where TEntidade : class, ITenantOwned =>
        contexto.Set<TEntidade>().Select(e => e.TenantId).Distinct().ToListAsync();
}
