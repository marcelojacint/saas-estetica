using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SaasEstetica.Infrastructure;
using SaasEstetica.Infrastructure.Persistencia;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Persistencia;

[Collection(ColecaoSqlServer.Nome)]
public class MigrationsTests(SqlServerFixture sqlServer)
{
    [Fact]
    public async Task Migrations_aplicam_os_scripts_de_database()
    {
        var banco = sqlServer.NovoBanco();
        await using var contexto = Contexto(banco);

        await contexto.Database.MigrateAsync();

        Assert.Equal(1, await Escalar(banco, "SELECT COUNT(*) FROM sys.schemas WHERE name = 'seguranca'"));
    }

    [Fact]
    public async Task Script_idempotente_roda_duas_vezes_no_mesmo_banco()
    {
        var banco = sqlServer.NovoBanco();
        await CriarBancoVazio(banco);
        await using var contexto = Contexto(banco);
        var script = contexto.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);

        await Executar(banco, script);
        await Executar(banco, script);

        Assert.Empty(await contexto.Database.GetPendingMigrationsAsync());
        Assert.Equal(1, await Escalar(banco, "SELECT COUNT(*) FROM sys.schemas WHERE name = 'seguranca'"));
    }

    private static SaasEsteticaDbContext Contexto(string banco) =>
        new(new DbContextOptionsBuilder<SaasEsteticaDbContext>().ConfigurarPersistencia(banco, TimeProvider.System).Options);

    private static async Task CriarBancoVazio(string banco)
    {
        var nome = new SqlConnectionStringBuilder(banco).InitialCatalog;
        await Executar(new SqlConnectionStringBuilder(banco) { InitialCatalog = "master" }.ConnectionString, $"CREATE DATABASE [{nome}]");
    }

    // O script usa GO entre os lotes, como o sqlcmd. O SqlClient não entende GO, então cada lote vai separado.
    private static async Task Executar(string banco, string script)
    {
        await using var conexao = new SqlConnection(banco);
        await conexao.OpenAsync();
        var lotes = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
            .Where(lote => !string.IsNullOrWhiteSpace(lote));

        await using var comando = conexao.CreateCommand();
        foreach (var lote in lotes)
        {
            comando.CommandText = lote;
            await comando.ExecuteNonQueryAsync();
        }
    }

    private static async Task<object?> Escalar(string banco, string sql)
    {
        await using var conexao = new SqlConnection(banco);
        await conexao.OpenAsync();
        await using var comando = new SqlCommand(sql, conexao);
        return await comando.ExecuteScalarAsync();
    }
}
