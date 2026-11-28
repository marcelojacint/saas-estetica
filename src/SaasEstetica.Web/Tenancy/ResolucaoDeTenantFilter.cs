using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Domain.Tenants;

namespace SaasEstetica.Web.Tenancy;

/// <summary>
/// Descobre o tenant de cada requisição antes da action. Área pública: pelo slug da URL. Painel: pela
/// claim tenant_id. Plataforma e páginas fora das áreas: nenhum (a Plataforma pode pedir acesso a todos).
/// </summary>
public sealed class ResolucaoDeTenantFilter(ICatalogoDeTenants catalogo, TenantDaRequisicao tenantDaRequisicao) : IAsyncResourceFilter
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
        return null;
    }
}
