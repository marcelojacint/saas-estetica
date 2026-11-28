using Microsoft.AspNetCore.Mvc;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Web.Apresentacao;
using SaasEstetica.Web.Tenancy;

namespace SaasEstetica.Web.Areas.Publico.Controllers;

/// <summary>Página pública do estabelecimento em /{slug}. O conteúdo completo chega no card E10-01.</summary>
[Area(AreasDoSite.Publico)]
[Route("{slug:slug}")]
public sealed class EstabelecimentoController(ITenantContext tenant) : Controller
{
    [HttpGet("")]
    public IActionResult Index()
    {
        // O ResolucaoDeTenantFilter só deixa chegar aqui com o tenant definido.
        var atual = tenant.Atual!;
        ViewData[IdentidadeVisual.ChaveViewData] = new IdentidadeVisual(atual.Nome, null, CorDaMarca.Padrao);
        ViewData["Title"] = atual.Nome;
        return View();
    }
}
