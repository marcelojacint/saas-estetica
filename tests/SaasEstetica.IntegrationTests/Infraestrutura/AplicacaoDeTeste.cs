using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Domain.Tenants;
using SaasEstetica.Infrastructure.Identidade;
using SaasEstetica.Infrastructure.Persistencia;
using SaasEstetica.Web.Autorizacao;
using SaasEstetica.Web.Tenancy;

namespace SaasEstetica.IntegrationTests.Infraestrutura;

/// <summary>
/// A aplicação de verdade, com banco no SQL Server do Testcontainers, autenticação de teste e
/// os controllers de teste deste assembly (áreas Painel e Plataforma, que ainda não têm páginas).
/// </summary>
public sealed class AplicacaoDeTeste(string banco, Action<IServiceCollection>? ajustes = null) : WebApplicationFactory<Program>
{
    // Cada aplicação observa o appsettings e o wwwroot. Com inotify, as dezenas de aplicações da suíte, somadas ao
    // editor e ao desktop, passam do limite do Linux (128 instâncias por usuário) e os testes falham ao renderizar
    // uma página. Com polling, os observadores não gastam inotify. Vale antes da primeira aplicação subir.
    static AplicacaoDeTeste() => Environment.SetEnvironmentVariable("DOTNET_USE_POLLING_FILE_WATCHER", "true");

    public string Banco { get; } = banco;

    /// <summary>E-mails que a aplicação enviou (no lugar do SMTP).</summary>
    public CaixaDeEmailFalsa Emails { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Ambiente próprio: o appsettings.Development.json (banco do compose) fica de fora.
        builder.UseEnvironment("Testes");
        builder.UseSetting("ConnectionStrings:SaasEstetica", Banco);
        builder.UseSetting("Produto:UrlBase", "https://localhost");
        // Todos os testes saem do mesmo "IP"; o limite de cadastros tem teste próprio, com limite baixo.
        builder.UseSetting("LimiteDeCadastros:PermitidosPorJanela", "1000");
        builder.ConfigureTestServices(servicos =>
        {
            servicos.AddControllersWithViews().AddApplicationPart(typeof(AplicacaoDeTeste).Assembly);

            // Com o cabeçalho de teste, entra a autenticação de teste; sem ele, o cookie de verdade do Identity.
            servicos.AddAuthentication(o => o.DefaultScheme = "TesteOuCookie")
                .AddPolicyScheme("TesteOuCookie", null, o => o.ForwardDefaultSelector = contexto =>
                    contexto.Request.Headers.ContainsKey(AutenticacaoDeTeste.Cabecalho) ? AutenticacaoDeTeste.Esquema : IdentityConstants.ApplicationScheme)
                .AddScheme<AuthenticationSchemeOptions, AutenticacaoDeTeste>(AutenticacaoDeTeste.Esquema, null);

            servicos.RemoveAll<IEnvioDeEmail>();
            servicos.AddSingleton<IEnvioDeEmail>(Emails);
            ajustes?.Invoke(servicos);
        });
    }

    public async Task AplicarMigrations()
    {
        using var escopo = Services.CreateScope();
        await escopo.ServiceProvider.GetRequiredService<SaasEsteticaDbContext>().Database.MigrateAsync();
    }

    public async Task<Tenant> CriarTenant(string nome, StatusDoTenant status = StatusDoTenant.Ativo)
    {
        var tenant = new Tenant($"studio-{Guid.NewGuid():N}", nome);
        using var escopo = Services.CreateScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<SaasEsteticaDbContext>();
        contexto.Add(tenant);
        await contexto.SaveChangesAsync();
        await contexto.Database.ExecuteSqlInterpolatedAsync($"UPDATE Tenants SET Status = {(byte)status} WHERE Id = {tenant.Id}");
        return tenant;
    }

    /// <summary>
    /// Navegador de teste: HTTPS (o cookie de sessão é Secure), guarda cookies e não segue redirecionamentos,
    /// para o teste ver para onde cada resposta manda.
    /// </summary>
    public HttpClient Navegador() =>
        CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    /// <summary>Cria uma conta da equipe no tenant, já com o e-mail confirmado e a senha informada, pelo UserManager da aplicação.</summary>
    public async Task<IdentityResult> CriarUsuario(Tenant tenant, string email, string senha, Papel papel = Papel.Dono)
    {
        using var escopo = Services.CreateScope();
        escopo.ServiceProvider.GetRequiredService<TenantDaRequisicao>()
            .Definir(new TenantAtual(tenant.Id, tenant.Slug, tenant.Nome, tenant.Status, tenant.Fuso));
        var usuario = new Usuario(email, "Pessoa da equipe", papel) { EmailConfirmed = true };
        return await escopo.ServiceProvider.GetRequiredService<UserManager<Usuario>>().CreateAsync(usuario, senha);
    }

    /// <summary>Cliente que se apresenta como alguém logado no tenant informado.</summary>
    public HttpClient ClienteDoTenant(string tenantId)
    {
        var cliente = CreateClient();
        cliente.DefaultRequestHeaders.Add(AutenticacaoDeTeste.Cabecalho, tenantId);
        return cliente;
    }
}

/// <summary>Autentica quem manda o cabeçalho X-Teste-Tenant, com a claim tenant_id igual ao valor dele.</summary>
public sealed class AutenticacaoDeTeste(IOptionsMonitor<AuthenticationSchemeOptions> opcoes, ILoggerFactory logs, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(opcoes, logs, encoder)
{
    public const string Esquema = "Teste";
    public const string Cabecalho = "X-Teste-Tenant";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Cabecalho, out var tenantId))
            return Task.FromResult(AuthenticateResult.NoResult());

        var identidade = new ClaimsIdentity([new Claim(ClaimsDoTenant.TenantId, tenantId.ToString())], Esquema);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidade), Esquema)));
    }
}

[Area(AreasDoSite.Painel)]
[Route("painel/teste/tenant")]
public sealed class TenantNoPainelController(ITenantContext tenant, IAcessoDaPlataforma acesso) : Controller
{
    [HttpGet]
    public string Get() => tenant.Atual?.Slug ?? "sem tenant";

    [HttpGet("acesso")]
    public string Acesso()
    {
        acesso.Habilitar("teste de integração");
        return tenant.AcessoDaPlataforma ? "acesso habilitado" : "acesso desligado";
    }
}

/// <summary>Páginas protegidas por políticas, para os testes de permissão com login de verdade.</summary>
[Area(AreasDoSite.Painel)]
[Route("painel/teste/permissoes")]
public sealed class PermissoesNoPainelController : Controller
{
    [HttpGet("assinatura")]
    [Authorize(Policy = Politicas.PodeGerenciarAssinatura)]
    public string Assinatura() => "assinatura";

    [HttpGet("agenda-de-todos")]
    [Authorize(Policy = Politicas.PodeVerTodaAgenda)]
    public string AgendaDeTodos() => "agenda de todos";

    [HttpGet("minha-agenda")]
    [Authorize(Policy = Politicas.PodeVerPropriaAgenda)]
    public string MinhaAgenda() => "minha agenda";
}

[Area(AreasDoSite.Plataforma)]
[Route("plataforma/teste/tenant")]
public sealed class TenantNaPlataformaController(ITenantContext tenant, IAcessoDaPlataforma acesso) : Controller
{
    [HttpGet]
    public string Get() => tenant.Atual?.Slug ?? "sem tenant";

    [HttpGet("acesso")]
    public string Acesso()
    {
        acesso.Habilitar("teste de integração");
        return tenant.AcessoDaPlataforma ? "acesso habilitado" : "acesso desligado";
    }
}
