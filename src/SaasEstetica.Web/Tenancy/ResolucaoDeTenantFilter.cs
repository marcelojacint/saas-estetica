using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Domain.Tenants;

namespace SaasEstetica.Web.Tenancy;

/// <summary>
/// Descobre o tenant de cada requisição antes da action. Área pública: pelo slug da URL. Painel: pela
/// claim tenant_id. Plataforma e páginas fora das áreas: nenhum (a Plataforma pode pedir acesso a todos).
/// </summary>
public sealed class ResolucaoDeTenantFilter(
    ICatalogoDeTenants catalogo, TenantDaRequisicao tenantDaRequisicao, IContasDaEquipe contas, IOptions<IdentityOptions> identidade)
    : IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(ResourceExecutingContext contexto, ResourceExecutionDelegate proximo)
    {
        var area = contexto.RouteData.Values["area"] as string;
        var bloqueio = area switch
        {
            AreasDoSite.Publico => await PeloSlug(contexto),
            AreasDoSite.Painel => await PelaClaim(contexto),
            AreasDoSite.Plataforma => NaAreaDaPlataforma(contexto),
            _ => null,
        };

        if (bloqueio is not null)
        {
            contexto.Result = bloqueio;
            return;
        }

        await proximo();
    }

    private async Task<IActionResult?> PeloSlug(ResourceExecutingContext contexto)
    {
        var slug = contexto.RouteData.Values["slug"] as string;
        var tenant = slug is null ? null : await catalogo.BuscarPorSlugAsync(slug, contexto.HttpContext.RequestAborted);
        if (tenant is null)
            return new NotFoundResult();

        // Página neutra: quem visita não fica sabendo o motivo (inadimplência ou cancelamento).
        if (tenant.Status is StatusDoTenant.Suspenso or StatusDoTenant.Cancelado)
            return new ViewResult { ViewName = "EstabelecimentoIndisponivel" };

        tenantDaRequisicao.Definir(tenant);
        return null;
    }

    // Sem tenant. A requisição só ganha o direito de pedir o acesso a todos os tenants (IAcessoDaPlataforma).
    private IActionResult? NaAreaDaPlataforma(ResourceExecutingContext contexto)
    {
        tenantDaRequisicao.EntrarNaAreaDaPlataforma(contexto.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        return null;
    }

    private async Task<IActionResult?> PelaClaim(ResourceExecutingContext contexto)
    {
        var claim = contexto.HttpContext.User.FindFirst(ClaimsDoTenant.TenantId)?.Value;
        var tenant = Guid.TryParse(claim, out var id)
            ? await catalogo.BuscarPorIdAsync(id, contexto.HttpContext.RequestAborted)
            : null;
        if (tenant is null)
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        tenantDaRequisicao.Definir(tenant);
        return await SessaoValida(contexto) ? null : await EncerrarSessao(contexto, tenant.Slug);
    }

    // A sessão do cookie vale enquanto o carimbo de segurança da conta for o da hora do login: trocar a senha
    // derruba as outras sessões (spec 040, FR-011). Fica aqui, e não no cookie, porque só agora o tenant
    // existe e a conta pode ser lida (filtro de tenant e RLS). Outras autenticações (como a dos testes) não têm carimbo.
    private async Task<bool> SessaoValida(ResourceExecutingContext contexto)
    {
        var usuario = contexto.HttpContext.User;
        if (usuario.Identity?.AuthenticationType != IdentityConstants.ApplicationScheme)
            return true;

        var carimbo = usuario.FindFirst(identidade.Value.ClaimsIdentity.SecurityStampClaimType)?.Value;
        return Guid.TryParse(usuario.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var usuarioId)
            && carimbo is not null
            && await contas.SessaoValidaAsync(usuarioId, carimbo, contexto.HttpContext.RequestAborted);
    }

    private static async Task<IActionResult> EncerrarSessao(ResourceExecutingContext contexto, string slug)
    {
        await contexto.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        return new RedirectResult($"/{slug}/painel/entrar");
    }
}
