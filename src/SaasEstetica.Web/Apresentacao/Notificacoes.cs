using Microsoft.AspNetCore.Mvc.ModelBinding;
using SaasEstetica.Application.Comum;

namespace SaasEstetica.Web.Apresentacao;

public static class Notificacoes
{
    /// <summary>
    /// Leva as notificações do Resultado para a tela: as de campo aparecem junto do campo (e o leitor de tela
    /// as liga a ele); as gerais, no resumo do formulário (asp-validation-summary="ModelOnly").
    /// </summary>
    public static void AdicionarNotificacoes(this ModelStateDictionary modelState, Resultado resultado)
    {
        foreach (var notificacao in resultado.Notificacoes)
            modelState.AddModelError(notificacao.Chave, notificacao.Mensagem);
    }
}
