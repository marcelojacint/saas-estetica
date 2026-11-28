using System.ComponentModel.DataAnnotations;
using SaasEstetica.Application.Cadastro;

namespace SaasEstetica.Web.Models.Cadastro;

// Os campos não usam [Required]: as regras ficam no caso de uso e voltam como notificações.
public sealed class FormularioDeCadastro
{
    [Display(Name = "Nome do seu espaço")]
    public string? NomeDoEstabelecimento { get; set; }

    [Display(Name = "Endereço da sua página")]
    public string? Endereco { get; set; }

    [Display(Name = "Seu nome")]
    public string? Nome { get; set; }

    [Display(Name = "E-mail")]
    public string? Email { get; set; }

    [Display(Name = "Celular")]
    public string? Celular { get; set; }

    [Display(Name = "Crie uma senha")]
    public string? Senha { get; set; }

    public bool Aceite { get; set; }

    public PedidoDeCadastro ParaPedido() => new()
    {
        NomeDoEstabelecimento = NomeDoEstabelecimento,
        Endereco = Endereco,
        Nome = Nome,
        Email = Email,
        Celular = Celular,
        Senha = Senha,
        Aceite = Aceite,
    };
}
