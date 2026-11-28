using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SaasEstetica.Application.Cadastro;
using SaasEstetica.Domain.Tenants;
using SaasEstetica.Web.Acesso;
using SaasEstetica.Web.Apresentacao;
using SaasEstetica.Web.Models.Cadastro;

namespace SaasEstetica.Web.Controllers;

/// <summary>Cadastro público do estabelecimento (spec 037). Fica fora das áreas: ainda não há estabelecimento na URL.</summary>
[Route("cadastro")]
public sealed class CadastroController : Controller
{
    private const string EmailCadastrado = "cadastro.email";
    private const string EnderecoCadastrado = "cadastro.endereco";

    [HttpGet("")]
    public IActionResult Index() => View(new FormularioDeCadastro());

    [HttpPost("")]
    [EnableRateLimiting(LimiteDeCadastros.Politica)]
    public async Task<IActionResult> Index(FormularioDeCadastro modelo, [FromServices] CadastrarEstabelecimento cadastrar, CancellationToken cancellationToken)
    {
        // Sem JavaScript, o endereço chega vazio e vale a sugestão; ela volta preenchida se faltar corrigir algo.
        if (string.IsNullOrWhiteSpace(modelo.Endereco))
        {
            modelo.Endereco = EnderecoDoEstabelecimento.Sugerir(modelo.NomeDoEstabelecimento);
            ModelState.Remove(nameof(modelo.Endereco));
        }

        var resultado = await cadastrar.ExecutarAsync(modelo.ParaPedido(), cancellationToken);
        if (resultado.Sucesso)
        {
            TempData[EmailCadastrado] = modelo.Email?.Trim();
            TempData[EnderecoCadastrado] = modelo.Endereco?.Trim();
            return RedirectToAction(nameof(ConfirmeSeuEmail));
        }

        ModelState.AdicionarNotificacoes(resultado);
        modelo.Senha = null;
        return View(modelo);
    }

    [HttpGet("confirme-seu-email")]
    public IActionResult ConfirmeSeuEmail() =>
        View(new ConfirmeSeuEmail(TempData[EmailCadastrado] as string, TempData[EnderecoCadastrado] as string));
}

/// <summary>Para onde o link foi e o login do espaço novo. Sem o TempData (página aberta de novo), a página fica genérica.</summary>
public sealed record ConfirmeSeuEmail(string? Email, string? Endereco);
