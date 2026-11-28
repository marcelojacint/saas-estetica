using System.Xml.Linq;

namespace SaasEstetica.UnitTests.Arquitetura;

/// <summary>
/// Regra de dependência entre camadas (docs/arquitetura.md, seção 2), conferida nos .csproj.
/// </summary>
public class DependenciasEntreCamadasTests
{
    // A Web referencia a Infrastructure só para registrar os serviços na injeção de dependência.
    private static readonly Dictionary<string, string[]> ReferenciasPermitidas = new()
    {
        ["SaasEstetica.Domain"] = [],
        ["SaasEstetica.Application"] = ["SaasEstetica.Domain"],
        ["SaasEstetica.Infrastructure"] = ["SaasEstetica.Application", "SaasEstetica.Domain"],
        ["SaasEstetica.Web"] = ["SaasEstetica.Application", "SaasEstetica.Infrastructure"],
    };

    public static TheoryData<string> Projetos => new(ReferenciasPermitidas.Keys);

    [Theory]
    [MemberData(nameof(Projetos))]
    public void Projeto_referencia_somente_as_camadas_permitidas(string projeto)
    {
        var referencias = Csproj(projeto)
            .Descendants("ProjectReference")
            .Select(r => NomeDoProjeto(r.Attribute("Include")!.Value));

        Assert.Empty(referencias.Except(ReferenciasPermitidas[projeto]));
    }

    [Fact]
    public void Domain_nao_depende_de_pacote_nem_de_framework()
    {
        var dependencias = Csproj("SaasEstetica.Domain")
            .Descendants()
            .Where(e => e.Name.LocalName is "PackageReference" or "FrameworkReference")
            .Select(e => e.Attribute("Include")?.Value);

        Assert.Empty(dependencias);
    }

    [Fact]
    public void Todo_projeto_em_src_tem_regra_de_dependencia()
    {
        var projetos = Directory
            .GetFiles(Path.Join(RaizDoRepositorio, "src"), "*.csproj", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension);

        Assert.All(projetos, projeto => Assert.Contains(projeto, ReferenciasPermitidas.Keys));
    }

    [Fact]
    public void Filtro_de_tenant_so_e_ignorado_em_codigo_da_Plataforma()
    {
        // AGENTS.md, regra 1. Código da Plataforma fica em pastas chamadas Plataforma (área do MVC, casos de uso etc.).
        var foraDaPlataforma = Directory
            .EnumerateFiles(Path.Join(RaizDoRepositorio, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(arquivo => !Pastas(arquivo).Intersect(["bin", "obj", "Plataforma"]).Any())
            .Where(arquivo => File.ReadAllText(arquivo).Contains(".IgnoreQueryFilters("))
            .Select(arquivo => Path.GetRelativePath(RaizDoRepositorio, arquivo));

        Assert.Empty(foraDaPlataforma);
    }

    private static string[] Pastas(string arquivo) =>
        Path.GetDirectoryName(arquivo)!.Split(Path.DirectorySeparatorChar);

    private static XDocument Csproj(string projeto) =>
        XDocument.Load(Path.Join(RaizDoRepositorio, "src", projeto, $"{projeto}.csproj"));

    // O Include vem com barra invertida ("..\Projeto\Projeto.csproj"), que no Linux não é separador.
    private static string NomeDoProjeto(string include) =>
        Path.GetFileNameWithoutExtension(include.Replace('\\', '/'));

    private static readonly string RaizDoRepositorio = EncontrarRaiz();

    private static string EncontrarRaiz()
    {
        for (var pasta = new DirectoryInfo(AppContext.BaseDirectory); pasta is not null; pasta = pasta.Parent)
        {
            if (File.Exists(Path.Join(pasta.FullName, "SaasEstetica.slnx")))
                return pasta.FullName;
        }

        throw new InvalidOperationException("SaasEstetica.slnx não encontrado acima da pasta dos testes.");
    }
}
