using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Domain.Tenants;
using SaasEstetica.Infrastructure.Persistencia;
using SaasEstetica.Web.Tenancy;

namespace SaasEstetica.IntegrationTests.Infraestrutura;

/// <summary>
/// A aplicação de verdade, com banco no SQL Server do Testcontainers, autenticação de teste e
/// os controllers de teste deste assembly (áreas Painel e Plataforma, que ainda não têm páginas).
/// </summary>
public sealed class AplicacaoDeTeste(string banco) : WebApplicationFactory<Program>
{
    public string Banco { get; } = banco;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Ambiente próprio: o appsettings.Development.json (banco do compose) fica de fora.
        builder.UseEnvironment("Testes");
        builder.UseSetting("ConnectionStrings:SaasEstetica", Banco);
        builder.ConfigureTestServices(servicos =>
        {
            servicos.AddControllersWithViews().AddApplicationPart(typeof(AplicacaoDeTeste).Assembly);
            servicos.AddAuthentication(AutenticacaoDeTeste.Esquema)
                .AddScheme<AuthenticationSchemeOptions, AutenticacaoDeTeste>(AutenticacaoDeTeste.Esquema, null);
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
