using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace SaasEstetica.IntegrationTests.Infraestrutura;

/// <summary>
/// Um SQL Server real em container para toda a coleção de testes. Cada teste cria o próprio banco.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    // Mesma imagem do compose.yaml.
    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    /// <summary>Connection string para um banco novo, com nome único. O banco só existe depois que alguém o cria.</summary>
    public string NovoBanco() =>
        new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = $"teste_{Guid.NewGuid():N}",
        }.ConnectionString;
}

[CollectionDefinition(Nome)]
public sealed class ColecaoSqlServer : ICollectionFixture<SqlServerFixture>
{
    public const string Nome = "SQL Server";
}
