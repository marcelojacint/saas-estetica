using Microsoft.AspNetCore.Mvc;
using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Web.Apresentacao;
using SaasEstetica.Web.Models.Acesso;
using SaasEstetica.Web.Tenancy;
using CasoEntrar = SaasEstetica.Application.Acesso.Entrar;

namespace SaasEstetica.Web.Areas.Publico.Controllers;

/// <summary>
/// Login, esqueci a senha e senha nova da equipe, no endereço do estabelecimento (spec 040).
/// Link para outra action leva o slug explícito: o roteamento não reaproveita o da página atual e, sem ele,
/// cairia na rota convencional (/AcessoDaEquipe/...).
/// </summary>
[Area(AreasDoSite.Publico)]
[Route("{slug:slug}/painel")]
public sealed class AcessoDaEquipeController(ITenantContext tenant) : Controller
{
    [HttpGet("entrar")]
    public IActionResult Entrar(string? returnUrl) => Pagina(new EntrarNoPainel { ReturnUrl = returnUrl });

    [HttpPost("entrar")]
    public async Task<IActionResult> Entrar(EntrarNoPainel modelo, [FromServices] CasoEntrar entrar, CancellationToken cancellationToken)
    {
        var resultado = await entrar.ExecutarAsync(modelo.Email, modelo.Senha, modelo.ManterConectada, cancellationToken);
        if (resultado.Sucesso)
            return LocalRedirect(Url.IsLocalUrl(modelo.ReturnUrl) ? modelo.ReturnUrl : "/painel");

        ModelState.AdicionarNotificacoes(resultado);
        modelo.Senha = null;
        return Pagina(modelo);
    }

    [HttpGet("esqueci-a-senha")]
    public IActionResult EsqueciASenha() => Pagina(new EsqueciASenha());

    [HttpPost("esqueci-a-senha")]
    public async Task<IActionResult> EsqueciASenha(EsqueciASenha modelo, [FromServices] PedirRecuperacaoDeSenha pedir, CancellationToken cancellationToken)
    {
        var resultado = await pedir.ExecutarAsync(modelo.Email, cancellationToken);
        ModelState.AdicionarNotificacoes(resultado);
        modelo.Enviado = resultado.Sucesso;
        return Pagina(modelo);
    }

    [HttpGet("nova-senha")]
    public IActionResult NovaSenha(Guid usuario, string? token) => Pagina(new NovaSenha { Usuario = usuario, Token = token });

    [HttpPost("nova-senha")]
    public async Task<IActionResult> NovaSenha(NovaSenha modelo, [FromServices] RedefinirSenha redefinir, CancellationToken cancellationToken)
    {
        var resultado = await redefinir.ExecutarAsync(modelo.Usuario, modelo.Token, modelo.Senha, modelo.Confirmacao, cancellationToken);
        if (resultado.Sucesso)
        {
            this.Avisar(TipoAviso.Sucesso, "Senha alterada. Entre com a senha nova.");
            return RedirectToAction(nameof(Entrar), new { slug = tenant.Atual!.Slug });
        }

        ModelState.AdicionarNotificacoes(resultado);
        modelo.Senha = modelo.Confirmacao = null;
        return Pagina(modelo);
    }

    /// <summary>Link do e-mail de confirmação (spec 037): confirma e leva ao login, sem abrir sessão.</summary>
    [HttpGet("confirmar-email")]
    public async Task<IActionResult> ConfirmarEmail(Guid usuario, string? token, [FromServices] ConfirmarEmail confirmar, CancellationToken cancellationToken)
    {
        var resultado = await confirmar.ExecutarAsync(usuario, token, cancellationToken);
        if (resultado.Sucesso)
        {
            this.Avisar(TipoAviso.Sucesso, "E-mail confirmado. Entre com o seu e-mail e a sua senha.");
            return RedirectToAction(nameof(Entrar), new { slug = tenant.Atual!.Slug });
        }

        ModelState.AdicionarNotificacoes(resultado);
        return Pagina(new object());
    }

    // As páginas usam o layout público com o nome do estabelecimento (o logo e a cor chegam no E05-01).
    private ViewResult Pagina(object modelo, [System.Runtime.CompilerServices.CallerMemberName] string acao = "")
    {
        ViewData[IdentidadeVisual.ChaveViewData] = new IdentidadeVisual(tenant.Atual!.Nome, null, CorDaMarca.Padrao);
        return View(acao, modelo);
    }
}
