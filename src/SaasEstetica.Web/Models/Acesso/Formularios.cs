using System.ComponentModel.DataAnnotations;

namespace SaasEstetica.Web.Models.Acesso;

// Os campos não usam [Required]: as regras ficam nos casos de uso e voltam como notificações.

public sealed class EntrarPeloEndereco
{
    [Display(Name = "Endereço do seu espaço")]
    public string? Endereco { get; set; }

    public string? ReturnUrl { get; set; }
}

public sealed class EntrarNoPainel
{
    [Display(Name = "E-mail")]
    public string? Email { get; set; }

    [Display(Name = "Senha")]
    public string? Senha { get; set; }

    [Display(Name = "Manter conectada neste aparelho")]
    public bool ManterConectada { get; set; }

    public string? ReturnUrl { get; set; }
}

public sealed class EsqueciASenha
{
    [Display(Name = "E-mail")]
    public string? Email { get; set; }

    public bool Enviado { get; set; }
}

public sealed class NovaSenha
{
    public Guid Usuario { get; set; }

    public string? Token { get; set; }

    [Display(Name = "Senha nova")]
    public string? Senha { get; set; }

    [Display(Name = "Repita a senha nova")]
    public string? Confirmacao { get; set; }
}
