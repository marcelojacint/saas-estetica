using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace SaasEstetica.Web.TagHelpers;

/// <summary>
/// &lt;icone nome="agenda" /&gt; vira um SVG do sprite wwwroot/img/icones.svg. O ícone é decorativo
/// (aria-hidden): o texto ao lado, ou o aria-label do botão, é quem diz o que ele significa.
/// </summary>
[HtmlTargetElement("icone", Attributes = "nome", TagStructure = TagStructure.WithoutEndTag)]
public sealed class IconeTagHelper(HtmlEncoder encoder) : TagHelper
{
    public string Nome { get; set; } = "";

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "svg";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("icone", encoder);
        output.Attributes.SetAttribute("aria-hidden", "true");
        output.Attributes.SetAttribute("focusable", "false");

        var sprite = ViewContext.HttpContext.Request.PathBase.Add("/img/icones.svg");
        output.Content.SetHtmlContent($"<use href=\"{encoder.Encode($"{sprite}#{Nome}")}\"></use>");
    }
}
