using Microsoft.AspNetCore.Mvc;
using SaasEstetica.Application.Documentos;

namespace SaasEstetica.Web.Controllers;

/// <summary>Termos de uso e política de privacidade em vigor (spec 037, FR-010). O versionamento completo é do E12-01.</summary>
public sealed class DocumentosController : Controller
{
    [HttpGet("termos")]
    public IActionResult Termos() => View(DocumentosLegais.TermosDeUso);

    [HttpGet("privacidade")]
    public IActionResult Privacidade() => View(DocumentosLegais.PoliticaDePrivacidade);
}
