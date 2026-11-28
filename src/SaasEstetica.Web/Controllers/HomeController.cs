using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SaasEstetica.Web.Models;

namespace SaasEstetica.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();

    /// <summary>Página dos códigos 4xx e 5xx sem corpo, como o 404 de um slug que não existe (UseStatusCodePagesWithReExecute).</summary>
    [Route("erro/{codigo:int}")]
    public IActionResult Status(int codigo) => View(codigo);

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
