using System.Net;
using System.Text.RegularExpressions;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Tenancy;

[Collection(ColecaoSqlServer.Nome)]
public partial class SeedTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly AplicacaoDeTeste _aplicacao = new(sqlServer.NovoBanco());

    public Task InitializeAsync() => _aplicacao.AplicarMigrations();

    public async Task DisposeAsync() => await _aplicacao.DisposeAsync();

    [Fact]
    public async Task Seed_cria_o_estabelecimento_de_demonstracao_e_pode_rodar_de_novo()
    {
        await RodarSeedDuasVezes();

        Assert.Equal(1, await Sql.Escalar(_aplicacao.Banco, "SELECT COUNT(*) FROM Tenants WHERE Slug = 'studio-demonstracao'"));
        var resposta = await _aplicacao.CreateClient().GetAsync("/studio-demonstracao");
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains("Studio Demonstração", await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Conta_de_demonstracao_nasce_sem_senha_e_ganha_uma_pelo_esqueci_a_senha()
    {
        await RodarSeedDuasVezes();
        var tenantDemo = Guid.Parse("0192f0c3-0000-7000-8000-00000000de30");
        Assert.Equal(1, await Sql.EscalarNaSessao(_aplicacao.Banco, tenantDemo, "SELECT COUNT(*) FROM Usuarios WHERE PasswordHash IS NULL AND Nome <> N''"));

        // O caminho do README: pedir a recuperação, abrir o link do e-mail, criar a senha e entrar.
        var navegador = _aplicacao.Navegador();
        await Formularios.Enviar(navegador, "/studio-demonstracao/painel/esqueci-a-senha", new Dictionary<string, string> { ["Email"] = "dona@demonstracao.local" });
        var link = new Uri(Link().Match(Assert.Single(_aplicacao.Emails.Enviados).Texto).Value).PathAndQuery;
        await Formularios.Enviar(navegador, link, new Dictionary<string, string> { ["Senha"] = "senha-da-demonstracao", ["Confirmacao"] = "senha-da-demonstracao" });

        var login = await Formularios.Enviar(navegador, "/studio-demonstracao/painel/entrar",
            new Dictionary<string, string> { ["Email"] = "dona@demonstracao.local", ["Senha"] = "senha-da-demonstracao" });
        Assert.Equal("/painel", Formularios.Destino(login));
        Assert.Contains("Studio Demonstração", await navegador.GetStringAsync("/painel"));
    }

    [Fact]
    public async Task Studio_de_demonstracao_tem_assinatura_em_teste()
    {
        await RodarSeedDuasVezes();
        var tenantDemo = Guid.Parse("0192f0c3-0000-7000-8000-00000000de30");

        Assert.Equal(1, await Sql.EscalarNaSessao(_aplicacao.Banco, tenantDemo,
            "SELECT COUNT(*) FROM Assinaturas WHERE Situacao = 1 AND TesteTerminaEm = DATEADD(day, 14, TesteComecaEm)"));
    }

    private async Task RodarSeedDuasVezes()
    {
        var seed = await File.ReadAllTextAsync(Path.Join(Sql.RaizDoRepositorio(), "database", "seed", "demonstracao.sql"));
        await Sql.Executar(_aplicacao.Banco, seed);
        await Sql.Executar(_aplicacao.Banco, seed);
    }

    [GeneratedRegex(@"https://localhost/\S+")]
    private static partial Regex Link();
}
