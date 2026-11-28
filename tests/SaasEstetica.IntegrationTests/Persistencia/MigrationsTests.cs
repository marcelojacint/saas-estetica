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

        Assert.Equal(1, await Sql.Escalar(banco, "SELECT COUNT(*) FROM sys.schemas WHERE name = 'seguranca'"));
    }

    [Fact]
    public async Task Script_idempotente_roda_duas_vezes_no_mesmo_banco()
    {
        var banco = sqlServer.NovoBanco();
        await Sql.CriarBancoVazio(banco);
        await using var contexto = Contexto(banco);
        var script = contexto.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);

        await Sql.Executar(banco, script);
        await Sql.Executar(banco, script);

        Assert.Empty(await contexto.Database.GetPendingMigrationsAsync());
        Assert.Equal(1, await Sql.Escalar(banco, "SELECT COUNT(*) FROM sys.schemas WHERE name = 'seguranca'"));
    }

    private static SaasEsteticaDbContext Contexto(string banco) =>
        new(new DbContextOptionsBuilder<SaasEsteticaDbContext>().ConfigurarPersistencia(banco, TimeProvider.System).Options, new TenantFixo());
}
