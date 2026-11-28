using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SaasEstetica.Infrastructure;
using SaasEstetica.Infrastructure.Persistencia;
using SaasEstetica.IntegrationTests.Infraestrutura;
using SaasEstetica.IntegrationTests.Persistencia;

namespace SaasEstetica.IntegrationTests.Isolamento;

/// <summary>
/// Terceira barreira de isolamento: a Row-Level Security do SQL Server. Vale para qualquer SQL, inclusive
/// Dapper e procedures, mesmo que o filtro do EF seja ignorado.
/// </summary>
[Collection(ColecaoSqlServer.Nome)]
public class RowLevelSecurityTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    // Mesma tabela que o ContextoDeTeste mapeia para RegistroDoTenant. A política entra pelo procedimento,
    // como uma migration de verdade faria depois de criar uma tabela de estabelecimento.
    private const string CriarTabelaDeTeste = """
        CREATE TABLE dbo.RegistrosDoTenant (
            Id uniqueidentifier NOT NULL PRIMARY KEY,
            TenantId uniqueidentifier NOT NULL,
            Descricao nvarchar(max) NOT NULL,
            CriadoEm datetimeoffset NOT NULL,
            AtualizadoEm datetimeoffset NULL);
        GO
        EXEC seguranca.sp_AtualizarPoliticaTenant;
        """;

    // Toda tabela com coluna TenantId precisa ter os três predicados da política.
    private const string TabelasForaDaPolitica = """
        SELECT STRING_AGG(t.name, ',')
        FROM sys.tables t
        JOIN sys.columns c ON c.object_id = t.object_id AND c.name = 'TenantId'
        WHERE (SELECT COUNT(*) FROM sys.security_predicates p
               JOIN sys.security_policies sp ON sp.object_id = p.object_id
               WHERE sp.name = 'PoliticaTenant' AND sp.is_enabled = 1 AND p.target_object_id = t.object_id) < 3
        """;

    private readonly Guid _tenantA = Guid.CreateVersion7();
    private readonly Guid _tenantB = Guid.CreateVersion7();
    private readonly string _banco = sqlServer.NovoBanco();

    public async Task InitializeAsync()
    {
        await using (var contexto = Migracoes(_banco))
            await contexto.Database.MigrateAsync();

        await Sql.Executar(_banco, CriarTabelaDeTeste);
        await NaSessao(_tenantA, "INSERT INTO RegistrosDoTenant VALUES (NEWID(), @tenant, N'do A', SYSDATETIMEOFFSET(), NULL)");
        await NaSessao(_tenantB, "INSERT INTO RegistrosDoTenant VALUES (NEWID(), @tenant, N'do B', SYSDATETIMEOFFSET(), NULL)");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Sem_tenant_na_sessao_o_banco_nao_mostra_nenhuma_linha()
    {
        Assert.Equal(0, await NaSessao(null, "SELECT COUNT(*) FROM RegistrosDoTenant"));
    }

    [Fact]
    public async Task Com_o_tenant_na_sessao_o_banco_so_mostra_as_linhas_dele()
    {
        Assert.Equal("do A", await NaSessao(_tenantA, "SELECT STRING_AGG(Descricao, ',') FROM RegistrosDoTenant"));
    }

    [Fact]
    public async Task Banco_recusa_inserir_linha_de_outro_tenant()
    {
        var erro = await Assert.ThrowsAsync<SqlException>(() =>
            NaSessao(_tenantA, $"INSERT INTO RegistrosDoTenant VALUES (NEWID(), '{_tenantB}', N'intruso', SYSDATETIMEOFFSET(), NULL)"));

        Assert.Equal(33504, erro.Number); // conflito com o BLOCK PREDICATE
    }

    [Fact]
    public async Task Banco_recusa_mover_linha_para_outro_tenant()
    {
        var erro = await Assert.ThrowsAsync<SqlException>(() =>
            NaSessao(_tenantA, $"UPDATE RegistrosDoTenant SET TenantId = '{_tenantB}'"));

        Assert.Equal(33504, erro.Number);
    }

    [Fact]
    public async Task Linhas_de_outro_tenant_nao_sao_alteradas_nem_excluidas()
    {
        await NaSessao(_tenantA, "UPDATE RegistrosDoTenant SET Descricao = N'mexido'; DELETE FROM RegistrosDoTenant;");

        Assert.Equal("do B", await NaSessao(_tenantB, "SELECT STRING_AGG(Descricao, ',') FROM RegistrosDoTenant"));
    }

    [Fact]
    public async Task Tenant_da_sessao_nao_pode_ser_trocado_no_meio_dela()
    {
        await Assert.ThrowsAsync<SqlException>(() => NaSessao(_tenantA,
            $"EXEC sp_set_session_context @key = N'TenantId', @value = '{_tenantB}'; SELECT COUNT(*) FROM RegistrosDoTenant"));
    }

    [Fact]
    public async Task Pela_aplicacao_o_banco_filtra_mesmo_ignorando_o_filtro_do_EF()
    {
        await using var comoA = Contexto(new TenantFixo(_tenantA));

        var descricoes = await comoA.Registros.IgnoreQueryFilters().Select(r => r.Descricao).ToListAsync();

        Assert.Equal(["do A"], descricoes);
    }

    [Fact]
    public async Task Pela_aplicacao_sem_tenant_o_banco_nao_mostra_nada_mesmo_ignorando_o_filtro_do_EF()
    {
        await using var semTenant = Contexto(new TenantFixo());

        Assert.Empty(await semTenant.Registros.IgnoreQueryFilters().ToListAsync());
    }

    [Fact]
    public async Task Pela_aplicacao_o_tenant_da_sessao_nao_pode_ser_trocado()
    {
        await using var comoA = Contexto(new TenantFixo(_tenantA));
        await comoA.Database.OpenConnectionAsync();

        await Assert.ThrowsAsync<SqlException>(() => comoA.Database.ExecuteSqlAsync(
            $"EXEC sp_set_session_context @key = N'TenantId', @value = {_tenantB}"));
    }

    [Fact]
    public async Task Acesso_da_plataforma_habilitado_ve_todos_os_tenants()
    {
        await using var plataforma = Contexto(new TenantFixo(acessoDaPlataforma: true));

        var descricoes = await plataforma.Registros.IgnoreQueryFilters().Select(r => r.Descricao).OrderBy(d => d).ToListAsync();

        Assert.Equal(["do A", "do B"], descricoes);
    }

    [Fact]
    public async Task Varias_conexoes_seguidas_com_tenants_diferentes_nao_se_misturam()
    {
        // O pool reaproveita conexões; a sessão precisa ser zerada entre um uso e outro.
        for (var i = 0; i < 5; i++)
        {
            await using (var comoA = Contexto(new TenantFixo(_tenantA)))
                Assert.Equal(["do A"], await comoA.Registros.IgnoreQueryFilters().Select(r => r.Descricao).ToListAsync());

            await using (var comoB = Contexto(new TenantFixo(_tenantB)))
                Assert.Equal(["do B"], await comoB.Registros.IgnoreQueryFilters().Select(r => r.Descricao).ToListAsync());
        }
    }

    [Fact]
    public async Task Politica_cobre_toda_tabela_com_TenantId()
    {
        Assert.Equal(DBNull.Value, await Sql.Escalar(_banco, TabelasForaDaPolitica));
    }

    [Fact]
    public async Task Tabela_com_TenantId_fora_da_politica_e_detectada()
    {
        await Sql.Executar(_banco, "CREATE TABLE dbo.TabelaEsquecida (Id int PRIMARY KEY, TenantId uniqueidentifier NOT NULL)");

        Assert.Equal("TabelaEsquecida", await Sql.Escalar(_banco, TabelasForaDaPolitica));
    }

    [Fact]
    public async Task Migrations_deixam_toda_tabela_com_TenantId_na_politica()
    {
        // Banco só com as migrations: quem criar tabela de estabelecimento e esquecer a política cai aqui.
        var banco = sqlServer.NovoBanco();
        await using (var contexto = Migracoes(banco))
            await contexto.Database.MigrateAsync();

        Assert.Equal(DBNull.Value, await Sql.Escalar(banco, TabelasForaDaPolitica));
    }

    private static SaasEsteticaDbContext Migracoes(string banco) =>
        new(new DbContextOptionsBuilder<SaasEsteticaDbContext>().ConfigurarPersistencia(banco, TimeProvider.System).Options, new TenantFixo());

    private ContextoDeTeste Contexto(TenantFixo tenant) =>
        new(new DbContextOptionsBuilder<ContextoDeTeste>().ConfigurarPersistencia(_banco, TimeProvider.System).Options, tenant);

    // SQL direto, como o Dapper faria, com o tenant na sessão do jeito que a aplicação põe.
    private async Task<object?> NaSessao(Guid? tenant, string sql)
    {
        await using var conexao = new SqlConnection(_banco);
        await conexao.OpenAsync();
        if (tenant is { } id)
        {
            await using var sessao = new SqlCommand("EXEC sp_set_session_context @key = N'TenantId', @value = @tenant, @read_only = 1", conexao);
            sessao.Parameters.AddWithValue("@tenant", id);
            await sessao.ExecuteNonQueryAsync();
        }

        await using var comando = new SqlCommand(sql, conexao);
        comando.Parameters.AddWithValue("@tenant", (object?)tenant ?? DBNull.Value);
        return await comando.ExecuteScalarAsync();
    }
}
