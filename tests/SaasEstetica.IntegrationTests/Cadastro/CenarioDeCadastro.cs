using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Cadastro;

/// <summary>
/// Base dos testes de aceitação da spec 037: aplicação de verdade, banco no Testcontainers e o relógio parado,
/// para conferir o início e o fim do teste grátis. A Carla cadastra o Studio Bella.
/// </summary>
[Collection(ColecaoSqlServer.Nome)]
public abstract partial class CenarioDeCadastro : IAsyncLifetime
{
    protected const string EmailDaCarla = "carla@exemplo.com";
    protected const string SenhaDaCarla = "senha-da-carla";

    protected CenarioDeCadastro(SqlServerFixture sqlServer, Action<IServiceCollection>? ajustes = null)
    {
        // Sem fração de segundo, para comparar com o banco sem arredondamento.
        var agora = DateTimeOffset.UtcNow;
        Relogio = new RelogioFixo(new DateTimeOffset(agora.Ticks - agora.Ticks % TimeSpan.TicksPerSecond, TimeSpan.Zero));
        Aplicacao = new AplicacaoDeTeste(sqlServer.NovoBanco(), servicos =>
        {
            servicos.RemoveAll<TimeProvider>();
            servicos.AddSingleton<TimeProvider>(Relogio);
            ajustes?.Invoke(servicos);
        });
    }

    protected AplicacaoDeTeste Aplicacao { get; }

    protected RelogioFixo Relogio { get; }

    public Task InitializeAsync() => Aplicacao.AplicarMigrations();

    public async Task DisposeAsync() => await Aplicacao.DisposeAsync();

    protected static Dictionary<string, string> DadosDaCarla(string endereco = "studio-bella") => new()
    {
        ["NomeDoEstabelecimento"] = "Studio Bella",
        ["Endereco"] = endereco,
        ["Nome"] = "Carla Souza",
        ["Email"] = EmailDaCarla,
        ["Celular"] = "(11) 98765-4321",
        ["Senha"] = SenhaDaCarla,
        ["Aceite"] = "true",
    };

    protected static Task<HttpResponseMessage> Cadastrar(HttpClient navegador, IDictionary<string, string> campos) =>
        Formularios.Enviar(navegador, "/cadastro", campos);

    protected static Dictionary<string, string> Com(Dictionary<string, string> campos, string campo, string valor)
    {
        campos[campo] = valor;
        return campos;
    }

    protected async Task<Guid?> TenantDe(string endereco) =>
        await Sql.Escalar(Aplicacao.Banco, $"SELECT Id FROM Tenants WHERE Slug = '{endereco}'") as Guid?;

    protected async Task<int> QuantosTenants() => (int)(await Sql.Escalar(Aplicacao.Banco, "SELECT COUNT(*) FROM Tenants"))!;

    /// <summary>Conta as linhas de todos os tenants, com a sessão da Plataforma (a RLS esconderia tudo de uma sessão vazia).</summary>
    protected async Task<int> LinhasEmTodosOsTenants(string tabela) =>
        (int)(await Sql.Escalar(Aplicacao.Banco, $"EXEC sp_set_session_context N'Plataforma', 1; SELECT COUNT(*) FROM {tabela};"))!;

    protected async Task<int> ContarNoTenant(Guid tenant, string sql) => (int)(await Sql.EscalarNaSessao(Aplicacao.Banco, tenant, sql))!;

    protected string Instante(TimeSpan depois = default) =>
        (Relogio.GetUtcNow() + depois).ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture);

    /// <summary>O caminho do último link de confirmação que chegou para o e-mail.</summary>
    protected string LinkDeConfirmacao(string email = EmailDaCarla)
    {
        var mensagem = Aplicacao.Emails.Enviados.Last(e => e.Para == email);
        return new Uri(Link().Match(mensagem.Texto).Value).PathAndQuery;
    }

    [GeneratedRegex(@"https://localhost/\S+")]
    private static partial Regex Link();
}
