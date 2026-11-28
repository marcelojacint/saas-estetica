using SaasEstetica.Web.Apresentacao;

namespace SaasEstetica.IntegrationTests.Web;

public class CorDaMarcaTests
{
    private const string Branco = "#ffffff";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("vermelho")]
    [InlineData("#fff")]
    [InlineData("#12345g")]
    [InlineData("#9f1d54; background: url(x)")]
    public void Cor_invalida_usa_a_cor_padrao(string? cor)
    {
        Assert.Equal(CorDaMarca.Padrao, CorDaMarca.De(cor));
    }

    [Fact]
    public void Cor_valida_e_normalizada_para_minusculas()
    {
        Assert.Equal("#9f1d54", CorDaMarca.De("#9F1D54").Fundo);
    }

    [Theory]
    [InlineData("#9f1d54", Branco)]
    [InlineData("#1d56b8", Branco)]
    [InlineData("#f5d0e6", "#231d1a")]
    [InlineData("#ffe066", "#231d1a")]
    public void Texto_sobre_a_cor_da_marca_e_o_mais_legivel(string cor, string texto)
    {
        Assert.Equal(texto, CorDaMarca.De(cor).TextoSobreFundo);
    }

    [Fact]
    public void Qualquer_cor_tem_texto_com_contraste_AA()
    {
        foreach (var cor in AmostraDeCores())
        {
            var marca = CorDaMarca.De(cor);
            Assert.True(CorDaMarca.Contraste(marca.TextoSobreFundo, marca.Fundo) >= 4.5, $"{marca.TextoSobreFundo} sobre {cor}");
        }
    }

    [Fact]
    public void Destaque_sobre_branco_tem_contraste_AA_e_so_escurece_quando_precisa()
    {
        foreach (var cor in AmostraDeCores())
        {
            var marca = CorDaMarca.De(cor);
            Assert.True(CorDaMarca.Contraste(marca.Destaque, Branco) >= 4.5, $"destaque {marca.Destaque} de {cor}");

            if (CorDaMarca.Contraste(cor, Branco) >= 4.5)
                Assert.Equal(cor, marca.Destaque);
        }
    }

    // 4.096 cores, de 17 em 17 em cada canal.
    private static IEnumerable<string> AmostraDeCores() =>
        from r in Enumerable.Range(0, 16)
        from g in Enumerable.Range(0, 16)
        from b in Enumerable.Range(0, 16)
        select $"#{r * 17:x2}{g * 17:x2}{b * 17:x2}";
}
