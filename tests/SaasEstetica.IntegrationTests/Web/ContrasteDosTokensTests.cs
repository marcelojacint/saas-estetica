using System.Text.RegularExpressions;
using SaasEstetica.Web.Apresentacao;

namespace SaasEstetica.IntegrationTests.Web;

/// <summary>
/// Lê as cores de wwwroot/css/tokens.css e confere o contraste WCAG AA de cada par que os componentes usam.
/// Quem mudar uma cor no tokens.css descobre aqui se quebrou algum par. Pares novos entram na lista.
/// </summary>
public partial class ContrasteDosTokensTests
{
    private const double Texto = 4.5;    // 1.4.3: texto
    private const double NaoTexto = 3.0; // 1.4.11: bordas de campo, ícones e anel de foco

    public static TheoryData<string, string, double> Pares => new()
    {
        { "texto", "fundo", Texto },
        { "texto", "superficie", Texto },
        { "texto", "superficie-suave", Texto },
        { "texto-suave", "fundo", Texto },
        { "texto-suave", "superficie", Texto },
        { "texto-suave", "superficie-suave", Texto },
        { "primaria", "superficie", Texto },
        { "primaria", "fundo", Texto },
        { "primaria-escura", "primaria-suave", Texto },
        { "sobre-primaria", "primaria", Texto },
        { "sobre-primaria", "primaria-escura", Texto },
        { "superficie", "erro", Texto },
        { "superficie", "erro-escura", Texto },
        { "superficie", "texto", Texto },
        { "erro", "superficie", Texto },
        { "erro", "erro-fundo", Texto },
        { "sucesso", "sucesso-fundo", Texto },
        { "alerta", "alerta-fundo", Texto },
        { "informacao", "informacao-fundo", Texto },
        { "texto", "sucesso-fundo", Texto },
        { "texto", "informacao-fundo", Texto },
        { "texto", "alerta-fundo", Texto },
        { "texto", "erro-fundo", Texto },
        { "texto-suave", "sucesso-fundo", NaoTexto },
        { "texto-suave", "informacao-fundo", NaoTexto },
        { "texto-suave", "alerta-fundo", NaoTexto },
        { "texto-suave", "erro-fundo", NaoTexto },
        { "borda-campo", "superficie", NaoTexto },
        { "borda-campo", "fundo", NaoTexto },
    };

    [Theory]
    [MemberData(nameof(Pares))]
    public void Par_de_cores_tem_contraste_AA(string frente, string fundo, double minimo)
    {
        var cores = LerCores();

        var contraste = CorDaMarca.Contraste(cores[frente], cores[fundo]);

        Assert.True(contraste >= minimo, $"--cor-{frente} sobre --cor-{fundo}: {contraste:0.00}:1, mínimo {minimo}:1");
    }

    [Fact]
    public void Cor_primaria_dos_tokens_e_a_cor_padrao_da_marca()
    {
        Assert.Equal(LerCores()["primaria"], CorDaMarca.Padrao.Fundo);
    }

    private static Dictionary<string, string> LerCores()
    {
        var css = File.ReadAllText(Path.Combine(RaizDoRepositorio(), "src", "SaasEstetica.Web", "wwwroot", "css", "tokens.css"));
        return CorHex().Matches(css).ToDictionary(m => m.Groups["nome"].Value, m => m.Groups["hex"].Value.ToLowerInvariant());
    }

    private static string RaizDoRepositorio()
    {
        for (var pasta = new DirectoryInfo(AppContext.BaseDirectory); pasta is not null; pasta = pasta.Parent)
        {
            if (File.Exists(Path.Combine(pasta.FullName, "SaasEstetica.slnx")))
                return pasta.FullName;
        }

        throw new InvalidOperationException("SaasEstetica.slnx não encontrado acima da pasta dos testes.");
    }

    [GeneratedRegex(@"--cor-(?<nome>[a-z-]+):\s*(?<hex>#[0-9a-fA-F]{6})\s*;")]
    private static partial Regex CorHex();
}
