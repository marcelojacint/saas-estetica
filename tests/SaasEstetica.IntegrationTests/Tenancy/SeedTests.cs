using System.Net;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Tenancy;

[Collection(ColecaoSqlServer.Nome)]
public class SeedTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly AplicacaoDeTeste _aplicacao = new(sqlServer.NovoBanco());

    public Task InitializeAsync() => _aplicacao.AplicarMigrations();

    public async Task DisposeAsync() => await _aplicacao.DisposeAsync();

    [Fact]
    public async Task Seed_cria_o_estabelecimento_de_demonstracao_e_pode_rodar_de_novo()
    {
        var seed = await File.ReadAllTextAsync(Path.Join(Sql.RaizDoRepositorio(), "database", "seed", "demonstracao.sql"));

        await Sql.Executar(_aplicacao.Banco, seed);
        await Sql.Executar(_aplicacao.Banco, seed);

        Assert.Equal(1, await Sql.Escalar(_aplicacao.Banco, "SELECT COUNT(*) FROM Tenants WHERE Slug = 'studio-demonstracao'"));
        var resposta = await _aplicacao.CreateClient().GetAsync("/studio-demonstracao");
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains("Studio Demonstração", await resposta.Content.ReadAsStringAsync());
    }
}
