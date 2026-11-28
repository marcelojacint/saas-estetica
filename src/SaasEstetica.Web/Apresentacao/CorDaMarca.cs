using System.Globalization;
using System.Text.RegularExpressions;

namespace SaasEstetica.Web.Apresentacao;

/// <summary>
/// A cor principal do estabelecimento, pronta para a página pública: o fundo dos botões, o texto que vai
/// em cima dele e um destaque para links e bordas sobre branco. Os três têm contraste AA (4.5:1).
/// </summary>
public sealed partial record CorDaMarca(string Fundo, string TextoSobreFundo, string Destaque)
{
    private const string Branco = "#ffffff";
    private const string TextoEscuro = "#231d1a"; // --cor-texto
    private const string Preto = "#000000";
    private const double ContrasteMinimo = 4.5;

    /// <summary>--cor-primaria do produto, usada quando o estabelecimento não escolheu cor ou a cor é inválida.</summary>
    public static CorDaMarca Padrao { get; } = De("#9f1d54");

    /// <summary>Aceita só #rrggbb. Qualquer outra coisa vira <see cref="Padrao"/>, então o valor é seguro para CSS.</summary>
    public static CorDaMarca De(string? cor)
    {
        if (cor is null || !HexValido().IsMatch(cor))
            return Padrao;

        var fundo = cor.ToLowerInvariant();
        return new CorDaMarca(fundo, TextoSobre(fundo), DestaqueSobreBranco(fundo));
    }

    /// <summary>Razão de contraste da WCAG 2.1, de 1 a 21.</summary>
    public static double Contraste(string cor1, string cor2)
    {
        var (l1, l2) = (Luminancia(cor1), Luminancia(cor2));
        return (Math.Max(l1, l2) + 0.05) / (Math.Min(l1, l2) + 0.05);
    }

    // Branco ou o texto escuro do produto, o que der mais contraste. Se nenhum chegar a 4.5:1
    // (cores de luminância média), o preto chega: preto ou branco sempre passam de 4.58:1.
    private static string TextoSobre(string fundo)
    {
        var melhor = Contraste(Branco, fundo) >= Contraste(TextoEscuro, fundo) ? Branco : TextoEscuro;
        return Contraste(melhor, fundo) >= ContrasteMinimo ? melhor : Preto;
    }

    // Escurece a cor aos poucos, mantendo o tom, até ela poder ser texto sobre branco.
    private static string DestaqueSobreBranco(string cor)
    {
        var (r, g, b) = Canais(cor);
        var atual = cor;
        while (Contraste(atual, Branco) < ContrasteMinimo)
        {
            (r, g, b) = ((int)(r * 0.9), (int)(g * 0.9), (int)(b * 0.9));
            atual = $"#{r:x2}{g:x2}{b:x2}";
        }

        return atual;
    }

    private static double Luminancia(string cor)
    {
        var (r, g, b) = Canais(cor);
        return 0.2126 * Linear(r) + 0.7152 * Linear(g) + 0.0722 * Linear(b);

        static double Linear(int canal)
        {
            var c = canal / 255d;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
    }

    private static (int R, int G, int B) Canais(string cor) =>
        (Canal(cor, 1), Canal(cor, 3), Canal(cor, 5));

    private static int Canal(string cor, int inicio) =>
        int.Parse(cor.AsSpan(inicio, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    // \z em vez de $: o $ aceitaria uma quebra de linha no fim.
    [GeneratedRegex(@"\A#[0-9a-fA-F]{6}\z")]
    private static partial Regex HexValido();
}
