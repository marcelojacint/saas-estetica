using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using SaasEstetica.Application.Acesso;
using SaasEstetica.IntegrationTests.Infraestrutura;
using SaasEstetica.Web.Autorizacao;

namespace SaasEstetica.IntegrationTests.Autorizacao;

/// <summary>A matriz de permissões (Politicas.Matriz) vira políticas nomeadas, e o docs/permissoes.md mostra a mesma coisa.</summary>
public class MatrizDePermissoesTests
{
    private static readonly IAuthorizationService Autorizacao =
        new ServiceCollection().AddLogging().AddPoliticasDeAcesso().BuildServiceProvider().GetRequiredService<IAuthorizationService>();

    public static TheoryData<string, Papel> TodasAsCombinacoes()
    {
        var dados = new TheoryData<string, Papel>();
        foreach (var politica in Politicas.Matriz.Keys)
            foreach (var papel in Enum.GetValues<Papel>())
                dados.Add(politica, papel);
        return dados;
    }

    [Theory]
    [MemberData(nameof(TodasAsCombinacoes))]
    public async Task Politica_libera_exatamente_os_papeis_da_matriz(string politica, Papel papel)
    {
        var resultado = await Autorizacao.AuthorizeAsync(Logado(papel), politica);

        Assert.Equal(Politicas.Matriz[politica].Contains(papel), resultado.Succeeded);
    }

    [Fact]
    public async Task Ninguem_sem_login_passa_em_politica_alguma()
    {
        foreach (var politica in Politicas.Matriz.Keys)
            Assert.False((await Autorizacao.AuthorizeAsync(new ClaimsPrincipal(new ClaimsIdentity()), politica)).Succeeded, politica);
    }

    [Fact]
    public async Task Profissional_ve_a_propria_agenda_e_nao_a_de_todos()
    {
        Assert.True((await Autorizacao.AuthorizeAsync(Logado(Papel.Profissional), Politicas.PodeVerPropriaAgenda)).Succeeded);
        Assert.False((await Autorizacao.AuthorizeAsync(Logado(Papel.Profissional), Politicas.PodeVerTodaAgenda)).Succeeded);
    }

    [Fact]
    public async Task Recepcao_nao_acessa_a_assinatura()
    {
        Assert.False((await Autorizacao.AuthorizeAsync(Logado(Papel.Recepcao), Politicas.PodeGerenciarAssinatura)).Succeeded);
    }

    [Fact]
    public async Task Cliente_e_plataforma_nao_usam_o_painel_do_estabelecimento()
    {
        Assert.False((await Autorizacao.AuthorizeAsync(Logado(Papel.Cliente), Politicas.PodeUsarOPainel)).Succeeded);
        Assert.False((await Autorizacao.AuthorizeAsync(Logado(Papel.Plataforma), Politicas.PodeUsarOPainel)).Succeeded);
    }

    [Fact]
    public void Documento_de_permissoes_mostra_a_mesma_matriz_do_codigo()
    {
        var documento = DocumentoDePermissoes.Ler(Path.Join(Sql.RaizDoRepositorio(), "docs", "permissoes.md"));

        Assert.Equal(Politicas.Matriz.Keys.Order(), documento.Keys.Order());
        foreach (var (politica, papeis) in Politicas.Matriz)
            Assert.Equal(papeis.Order(), documento[politica].Order());
    }

    private static ClaimsPrincipal Logado(Papel papel) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.Role, papel.ToString())], "Teste"));
}

/// <summary>Lê a tabela do docs/permissoes.md: uma linha por política, ✅ nas colunas dos papéis que ela libera.</summary>
internal static class DocumentoDePermissoes
{
    private static readonly Papel[] Colunas = [Papel.Dono, Papel.Recepcao, Papel.Profissional, Papel.Cliente, Papel.Plataforma];

    public static Dictionary<string, Papel[]> Ler(string caminho) =>
        File.ReadLines(caminho)
            .Where(l => l.StartsWith("| `Pode", StringComparison.Ordinal))
            .Select(l => l.Split('|', StringSplitOptions.TrimEntries))
            .ToDictionary(
                celulas => celulas[1].Trim('`'),
                celulas => Colunas.Where((_, i) => celulas[i + 2] == "✅").ToArray());
}
