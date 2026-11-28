namespace SaasEstetica.Application.Acesso;

/// <summary>
/// Senha da equipe (spec 040, FR-012): pelo menos 8 caracteres e diferente do e-mail, sem regra de composição.
/// O Identity aplica as mesmas regras na gravação; aqui elas servem para mostrar o erro junto com os outros campos.
/// </summary>
public static class RegrasDaSenha
{
    public const int TamanhoMinimo = 8;

    public const string MensagemCurta = "A senha precisa ter pelo menos 8 caracteres.";

    public const string MensagemIgualAoEmail = "A senha não pode ser igual ao e-mail.";

    /// <summary>Sem diferença de maiúsculas nem dos espaços nas pontas.</summary>
    public static bool IgualAoEmail(string? senha, string? email) =>
        string.Equals(senha?.Trim(), email?.Trim(), StringComparison.OrdinalIgnoreCase);
}
