using Microsoft.AspNetCore.Mvc;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Web.Models.Acesso;
using SaasEstetica.Web.Tenancy;

namespace SaasEstetica.Web.Controllers;

/// <summary>/entrar: pergunta o endereço do espaço e manda para o login dele (spec 040, FR-003).</summary>
[Route("entrar")]
public sealed class EntrarController(ICatalogoDeTenants catalogo) : Controller
{
    [HttpGet("")]
    public IActionResult Index(string? returnUrl) => View(new EntrarPeloEndereco { ReturnUrl = returnUrl });

    [HttpPost("")]
    public async Task<IActionResult> Index(EntrarPeloEndereco modelo, CancellationToken cancellationToken)
    {
        var endereco = modelo.Endereco?.Trim().Trim('/').ToLowerInvariant() ?? "";
        var tenant = SlugRouteConstraint.Valido(endereco) ? await catalogo.BuscarPorSlugAsync(endereco, cancellationToken) : null;
        if (tenant is null)
        {
            ModelState.AddModelError(nameof(modelo.Endereco), "Não encontramos esse endereço.");
            return View(modelo);
        }

        var login = $"/{tenant.Slug}/painel/entrar";
        return Redirect(Url.IsLocalUrl(modelo.ReturnUrl) ? $"{login}?returnUrl={Uri.EscapeDataString(modelo.ReturnUrl)}" : login);
    }
}
