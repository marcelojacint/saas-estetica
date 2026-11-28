using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Web.Autorizacao;
using SaasEstetica.Web.Tenancy;

namespace SaasEstetica.Web.Areas.Painel.Controllers;

/// <summary>Início do painel. Por enquanto só confirma que a pessoa entrou no estabelecimento certo (spec 040).</summary>
[Area(AreasDoSite.Painel)]
[Authorize(Policy = Politicas.PodeUsarOPainel)]
[Route("painel")]
public sealed class InicioController(ITenantContext tenant) : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View(model: tenant.Atual!.Nome);

    [HttpPost("sair")]
    public async Task<IActionResult> Sair([FromServices] Sair sair)
    {
        var slug = tenant.Atual!.Slug;
        await sair.ExecutarAsync();
        return Redirect($"/{slug}/painel/entrar");
    }
}
