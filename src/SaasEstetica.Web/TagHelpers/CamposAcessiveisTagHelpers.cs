using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace SaasEstetica.Web.TagHelpers;

/// <summary>
/// Completa o que os tag helpers do ASP.NET fazem num campo com erro de validação: marca o campo com
/// aria-invalid e o liga à mensagem de erro por aria-describedby, para o leitor de tela ler os dois juntos.
/// </summary>
[HtmlTargetElement("input", Attributes = "asp-for")]
[HtmlTargetElement("select", Attributes = "asp-for")]
[HtmlTargetElement("textarea", Attributes = "asp-for")]
public sealed class CampoComErroTagHelper : TagHelper
{
    [HtmlAttributeName("asp-for")]
    public ModelExpression For { get; set; } = null!;

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    // Roda depois dos tag helpers do ASP.NET, que geram o id do campo.
    public override int Order => int.MaxValue;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var nome = ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(For.Name);
        if (!ViewContext.ViewData.ModelState.TryGetValue(nome, out var estado) || estado.Errors.Count == 0)
            return;

        var id = output.Attributes["id"]?.Value?.ToString() ?? MensagemDeErroTagHelper.IdDoCampo(nome);
        var descricao = output.Attributes["aria-describedby"]?.Value?.ToString();

        output.Attributes.SetAttribute("aria-invalid", "true");
        output.Attributes.SetAttribute("aria-describedby", $"{descricao} {MensagemDeErroTagHelper.IdDaMensagem(id)}".Trim());
    }
}

/// <summary>Dá à mensagem de &lt;span asp-validation-for&gt; o id que o <see cref="CampoComErroTagHelper"/> referencia.</summary>
[HtmlTargetElement("span", Attributes = "asp-validation-for")]
public sealed class MensagemDeErroTagHelper : TagHelper
{
    [HtmlAttributeName("asp-validation-for")]
    public ModelExpression For { get; set; } = null!;

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public static string IdDoCampo(string nome) => TagBuilder.CreateSanitizedId(nome, "_");

    public static string IdDaMensagem(string idDoCampo) => $"{idDoCampo}-erro";

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var nome = ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(For.Name);
        output.Attributes.SetAttribute("id", IdDaMensagem(IdDoCampo(nome)));
    }
}
