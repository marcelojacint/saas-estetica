using Microsoft.EntityFrameworkCore;
using SaasEstetica.Infrastructure;
using SaasEstetica.Infrastructure.Persistencia;
using SaasEstetica.IntegrationTests.Infraestrutura;
using SaasEstetica.IntegrationTests.Persistencia;

namespace SaasEstetica.IntegrationTests.Isolamento;

/// <summary>
/// Banco único (ADR 0005): a empresa (Tenants) é a raiz, e toda tabela do estabelecimento aponta para ela
/// por chave estrangeira. O banco recusa dado de empresa que não existe e a exclusão de empresa com dados.
/// </summary>
[Collection(ColecaoSqlServer.Nome)]
public class ChaveDaEmpresaTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    // Toda tabela com TenantId precisa de chave estrangeira para Tenants.
    private const string TabelasSemChaveParaAEmpresa = """
        SELECT STRING_AGG(t.name, ',')
        FROM sys.tables t
        JOIN sys.columns c ON c.object_id = t.object_id AND c.name = 'TenantId'
        WHERE NOT EXISTS (
            SELECT 1 FROM sys.foreign_key_columns fk
            WHERE fk.parent_object_id = t.object_id AND fk.parent_column_id = c.column_id
              AND fk.referenced_object_id = OBJECT_ID('dbo.Tenants'))
        """;

    private readonly string _banco = sqlServer.NovoBanco();

    public async Task InitializeAsync()
    {
        await using var contexto = Contexto(tenant: null);
        await contexto.Database.EnsureCreatedAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Dado_de_empresa_que_nao_existe_e_recusado_pelo_banco()
    {
        await using var semEmpresa = Contexto(Guid.CreateVersion7());
        semEmpresa.Add(new RegistroDoTenant("órfão"));

        await Assert.ThrowsAsync<DbUpdateException>(() => semEmpresa.SaveChangesAsync());
    }

    [Fact]
    public async Task Empresa_com_dados_nao_pode_ser_excluida()
    {
        Guid empresa;
        await using (var catalogo = Contexto(tenant: null))
            empresa = await EmpresasDeTeste.Criar(catalogo);
        await using (var comoEmpresa = Contexto(empresa))
        {
            comoEmpresa.Add(new RegistroDoTenant("da empresa"));
            await comoEmpresa.SaveChangesAsync();
        }

        await using var plataforma = Contexto(tenant: null);
        plataforma.Remove(await plataforma.Tenants.SingleAsync(t => t.Id == empresa));

        await Assert.ThrowsAsync<DbUpdateException>(() => plataforma.SaveChangesAsync());
    }

    [Fact]
    public async Task Migrations_criam_a_chave_para_a_empresa_em_toda_tabela_com_TenantId()
    {
        var banco = sqlServer.NovoBanco();
        await using (var contexto = new SaasEsteticaDbContext(
            new DbContextOptionsBuilder<SaasEsteticaDbContext>().ConfigurarPersistencia(banco, TimeProvider.System).Options, new TenantFixo()))
            await contexto.Database.MigrateAsync();

        Assert.Equal(DBNull.Value, await Sql.Escalar(banco, TabelasSemChaveParaAEmpresa));
    }

    private ContextoDeTeste Contexto(Guid? tenant) =>
        new(new DbContextOptionsBuilder<ContextoDeTeste>().ConfigurarPersistencia(_banco, TimeProvider.System).Options, new TenantFixo(tenant));
}
