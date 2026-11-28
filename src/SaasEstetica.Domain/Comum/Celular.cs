namespace SaasEstetica.Domain.Comum;

/// <summary>Celular brasileiro com DDD, guardado sempre como +55DDNNNNNNNNN, para comparar e para mandar mensagem.</summary>
public static class Celular
{
    /// <summary>Aceita máscara, espaços e o +55 na frente. Nulo quando não é um celular brasileiro.</summary>
    public static string? Normalizar(string? digitado)
    {
        if (string.IsNullOrWhiteSpace(digitado))
            return null;

        var digitos = new string([.. digitado.Where(char.IsAsciiDigit)]);
        if (digitos.Length == 13 && digitos.StartsWith("55", StringComparison.Ordinal))
            digitos = digitos[2..];

        // DDD de 11 a 99 sem zero (não existe DDD 10, 20...) e o número do celular começa por 9.
        var celular = digitos.Length == 11 && digitos[0] != '0' && digitos[1] != '0' && digitos[2] == '9';
        return celular ? $"+55{digitos}" : null;
    }
}
