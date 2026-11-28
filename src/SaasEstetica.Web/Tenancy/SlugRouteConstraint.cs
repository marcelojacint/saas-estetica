using System.Text.RegularExpressions;

namespace SaasEstetica.Web.Tenancy;

/// <summary>{slug:slug} na rota: minúsculas, números e hífen entre eles, até 60 caracteres.</summary>
public sealed partial class SlugRouteConstraint : IRouteConstraint
{
    public const string Nome = "slug";

    public bool Match(HttpContext? httpContext, IRouter? route, string routeKey, RouteValueDictionary values, RouteDirection routeDirection) =>
        values.TryGetValue(routeKey, out var valor) && valor is string slug && Valido(slug);

    public static bool Valido(string slug) => slug.Length is > 0 and <= 60 && Formato().IsMatch(slug);

    [GeneratedRegex(@"\A[a-z0-9]+(?:-[a-z0-9]+)*\z")]
    private static partial Regex Formato();
}
