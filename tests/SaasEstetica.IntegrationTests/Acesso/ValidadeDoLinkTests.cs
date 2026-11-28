using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Acesso;

/// <summary>
/// Spec 040, User Story 2, cenário 3: o link vencido é recusado. O token do Identity usa o relógio do sistema,
/// então aqui a validade cai para 1 segundo; o teste Link_vale_por_1_hora confere a configuração real.
/// </summary>
public class ValidadeDoLinkTests(SqlServerFixture sqlServer)
    : CenarioDeAcesso(sqlServer, s => s.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromSeconds(1)))
{
    [Fact]
    public async Task Link_vencido_e_recusado()
    {
        var navegador = Aplicacao.Navegador();
        var link = await LinkDeRecuperacao(navegador, StudioBella, EmailDaAna);

        await Task.Delay(TimeSpan.FromSeconds(2));
        var resposta = await CriarSenhaNova(navegador, link, "senha-nova-da-ana");

        Assert.Contains("Este link expirou ou já foi usado. Peça um novo.", await resposta.Content.ReadAsStringAsync());
    }
}
