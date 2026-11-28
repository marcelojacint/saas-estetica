using System.ComponentModel.DataAnnotations;

namespace SaasEstetica.Web.Models.Guia;

/// <summary>Formulário de exemplo do guia de componentes.</summary>
public sealed class ExemploDeFormulario
{
    [Display(Name = "Nome da cliente")]
    public string? Nome { get; set; }

    [Display(Name = "Celular")]
    public string? Celular { get; set; }

    [Display(Name = "E-mail (opcional)")]
    public string? Email { get; set; }

    [Display(Name = "Serviço")]
    public string? Servico { get; set; }

    [Display(Name = "Observações")]
    public string? Observacoes { get; set; }

    [Display(Name = "Aceita receber lembretes por e-mail")]
    public bool AceitaLembretes { get; set; } = true;
}
