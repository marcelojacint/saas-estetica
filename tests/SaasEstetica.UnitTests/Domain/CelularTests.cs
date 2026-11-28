using SaasEstetica.Domain.Comum;

namespace SaasEstetica.UnitTests.Domain;

/// <summary>Spec 037, FR-006: celular brasileiro com DDD, guardado como +55DDNNNNNNNNN.</summary>
public class CelularTests
{
    [Theory]
    [InlineData("(11) 98765-4321")]
    [InlineData("11987654321")]
    [InlineData("+55 11 98765-4321")]
    [InlineData("55 (11) 98765 4321")]
    [InlineData(" 11 9 8765-4321 ")]
    public void Celular_com_ddd_e_normalizado(string digitado) =>
        Assert.Equal("+5511987654321", Celular.Normalizar(digitado));

    [Theory]
    [InlineData("(21) 99876-5432", "+5521998765432")]
    [InlineData("(99) 91234-5678", "+5599912345678")]
    public void Normaliza_outros_ddds(string digitado, string esperado) =>
        Assert.Equal(esperado, Celular.Normalizar(digitado));

    [Theory]
    [InlineData("1234")]
    [InlineData("(11) 3456-7890")]   // fixo, 10 dígitos
    [InlineData("(11) 88765-4321")]  // não começa com 9
    [InlineData("(01) 98765-4321")]  // DDD com zero
    [InlineData("(10) 98765-4321")]  // DDD com zero
    [InlineData("119876543210")]     // 12 dígitos
    [InlineData("+1 415 98765-4321")] // 13 dígitos sem o 55
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Numero_que_nao_e_celular_brasileiro_e_recusado(string? digitado) =>
        Assert.Null(Celular.Normalizar(digitado));
}
