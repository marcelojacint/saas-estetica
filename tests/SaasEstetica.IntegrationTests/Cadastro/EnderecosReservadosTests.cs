using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;
using SaasEstetica.Domain.Tenants;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Cadastro;

/// <summary>
/// Spec 037, FR-004: nenhum caminho do sistema pode virar endereço de estabelecimento. Lê as rotas registradas
/// e as pastas da raiz do wwwroot; página nova no primeiro nível precisa entrar em EnderecoDoEstabelecimento.Reservados.
/// </summary>
[Collection(ColecaoSqlServer.Nome)]
public partial class EnderecosReservadosTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly AplicacaoDeTeste _aplicacao = new(sqlServer.NovoBanco());

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _aplicacao.DisposeAsync();

    [Fact]
    public void Todo_primeiro_trecho_das_rotas_esta_reservado()
    {
        var primeiros = PrimeirosTrechosDasRotas();

        Assert.Contains("painel", primeiros);
        Assert.Contains("cadastro", primeiros);
        Assert.Empty(primeiros.Except(EnderecoDoEstabelecimento.Reservados));
    }

    [Fact]
    public void Toda_pasta_da_raiz_do_wwwroot_esta_reservada()
    {
        var ambiente = _aplicacao.Services.GetRequiredService<IWebHostEnvironment>();
        var pastas = ambiente.WebRootFileProvider.GetDirectoryContents("")
            .Select(item => item.Name)
            .Where(nome => FormatoDeEndereco().IsMatch(nome))
            .ToHashSet();

        Assert.Contains("css", pastas);
        Assert.Empty(pastas.Except(EnderecoDoEstabelecimento.Reservados));
    }

    // Rotas por atributo: o primeiro trecho literal. Rota convencional ({controller}/{action}): o nome do controller.
    // Trecho fora do formato de endereço (favicon.ico, _framework) nunca colide com um estabelecimento.
    private HashSet<string> PrimeirosTrechosDasRotas()
    {
        var rotas = _aplicacao.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();
        var primeiros = new HashSet<string>();
        foreach (var rota in rotas)
        {
            var trecho = rota.RoutePattern.PathSegments.FirstOrDefault();
            var nome = trecho?.Parts[0] switch
            {
                RoutePatternLiteralPart literal => literal.Content,
                RoutePatternParameterPart { Name: "controller" } => rota.RoutePattern.RequiredValues["controller"] as string,
                _ => null,
            };
            if (nome?.ToLowerInvariant() is { } minusculo && FormatoDeEndereco().IsMatch(minusculo))
                primeiros.Add(minusculo);
        }

        return primeiros;
    }

    [GeneratedRegex(@"\A[a-z0-9]+(?:-[a-z0-9]+)*\z")]
    private static partial Regex FormatoDeEndereco();
}
