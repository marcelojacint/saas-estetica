using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using SaasEstetica.Domain.Tenants;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Acesso;

/// <summary>Base dos testes de aceitação da spec 040: aplicação de verdade, banco no Testcontainers e o Studio Bella com a Ana.</summary>
[Collection(ColecaoSqlServer.Nome)]
public abstract partial class CenarioDeAcesso(SqlServerFixture sqlServer, Action<IServiceCollection>? ajustes = null) : IAsyncLifetime
{
    protected const string EmailDaAna = "ana@exemplo.com";
    protected const string SenhaDaAna = "senha-da-ana-1";

    protected AplicacaoDeTeste Aplicacao { get; } = new(sqlServer.NovoBanco(), ajustes);

    protected Tenant StudioBella { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Aplicacao.AplicarMigrations();
        StudioBella = await Aplicacao.CriarTenant("Studio Bella");
        Assert.True((await Aplicacao.CriarUsuario(StudioBella, EmailDaAna, SenhaDaAna)).Succeeded);
    }

    public async Task DisposeAsync() => await Aplicacao.DisposeAsync();

    protected static string LoginDe(Tenant tenant) => $"/{tenant.Slug}/painel/entrar";

    protected static Task<HttpResponseMessage> Entrar(HttpClient navegador, Tenant tenant, string email, string senha, bool manterConectada = false, string? returnUrl = null)
    {
        var pagina = returnUrl is null ? LoginDe(tenant) : $"{LoginDe(tenant)}?returnUrl={Uri.EscapeDataString(returnUrl)}";
        var campos = new Dictionary<string, string> { ["Email"] = email, ["Senha"] = senha, ["ManterConectada"] = manterConectada ? "true" : "false" };
        if (returnUrl is not null)
            campos["ReturnUrl"] = returnUrl;
        return Formularios.Enviar(navegador, pagina, campos);
    }

    /// <summary>Pede a recuperação e devolve o caminho do link que chegou por e-mail.</summary>
    protected async Task<string> LinkDeRecuperacao(HttpClient navegador, Tenant tenant, string email)
    {
        var antes = Aplicacao.Emails.Enviados.Count;
        await Formularios.Enviar(navegador, $"/{tenant.Slug}/painel/esqueci-a-senha", new Dictionary<string, string> { ["Email"] = email });
        var email_ = Assert.Single(Aplicacao.Emails.Enviados.Skip(antes));
        return new Uri(Link().Match(email_.Texto).Value).PathAndQuery;
    }

    protected static Task<HttpResponseMessage> CriarSenhaNova(HttpClient navegador, string link, string senha, string? confirmacao = null) =>
        Formularios.Enviar(navegador, link, new Dictionary<string, string>
        {
            ["Senha"] = senha,
            ["Confirmacao"] = confirmacao ?? senha,
        });

    [GeneratedRegex(@"https://localhost/\S+")]
    private static partial Regex Link();
}
