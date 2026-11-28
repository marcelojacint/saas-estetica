using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SaasEstetica.Web.Apresentacao;
using SaasEstetica.Web.Models.Guia;

namespace SaasEstetica.Web.Controllers;

/// <summary>
/// Guia de componentes do DESIGN.md, com o layout do painel e o público. Existe em desenvolvimento e
/// em homologação, para o QA conferir; em produção responde 404.
/// </summary>
[Route("guia")]
public sealed class GuiaController(IWebHostEnvironment ambiente) : Controller
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (ambiente.IsProduction())
            context.Result = NotFound();
    }

    [HttpGet("")]
    public IActionResult Index()
    {
        this.Avisar(TipoAviso.Sucesso, "Cliente salva.");
        this.Avisar(TipoAviso.Erro, "Não foi possível salvar o agendamento. Alguém reservou esse horário agora há pouco.");

        // Um erro de validação de verdade, para o guia mostrar o campo como o ASP.NET renderiza.
        ModelState.AddModelError(nameof(ExemploDeFormulario.Celular), "Informe o celular com DDD.");
        return View(new ExemploDeFormulario { Nome = "Mariana Costa", Celular = "9 9876-5432" });
    }

    [HttpGet("pagina-publica")]
    public IActionResult PaginaPublica(string? cor, bool semLogo = false)
    {
        var logo = semLogo ? null : Url.Content("~/img/exemplo-logo.svg");
        ViewData[IdentidadeVisual.ChaveViewData] = new IdentidadeVisual("Studio Exemplo", logo, CorDaMarca.De(cor));
        return View(model: cor);
    }
}
