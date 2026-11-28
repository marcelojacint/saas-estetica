using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SaasEstetica.Infrastructure.Identidade;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Cadastro;

/// <summary>
/// Spec 037, User Story 3, cenário 6: link de confirmação vencido. O token do Identity usa o relógio do sistema,
/// então aqui a validade cai para 1 segundo; Link_vale_48_horas confere a configuração real.
/// </summary>
public class ValidadeDaConfirmacaoTests(SqlServerFixture sqlServer)
    : CenarioDeCadastro(sqlServer, s => s.Configure<OpcoesDaConfirmacaoDeEmail>(o => o.TokenLifespan = TimeSpan.FromSeconds(1)))
{
    [Fact]
    public async Task Link_vencido_nao_confirma()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());

        await Task.Delay(TimeSpan.FromSeconds(2));
        var resposta = await Aplicacao.Navegador().GetAsync(LinkDeConfirmacao());

        Assert.Contains("Este link de confirmação não vale mais.", await resposta.Content.ReadAsStringAsync());
    }
}

public class ConfiguracaoDaConfirmacaoTests
{
    [Fact]
    public void Link_vale_48_horas_e_o_de_recuperacao_continua_com_1_hora()
    {
        using var aplicacao = new AplicacaoDeTeste("Server=127.0.0.1;Database=configuracao");
        var servicos = aplicacao.Services;

        Assert.Equal(TimeSpan.FromHours(48), servicos.GetRequiredService<IOptions<OpcoesDaConfirmacaoDeEmail>>().Value.TokenLifespan);
        Assert.Equal(TimeSpan.FromHours(1), servicos.GetRequiredService<IOptions<DataProtectionTokenProviderOptions>>().Value.TokenLifespan);
        Assert.Equal("ConfirmacaoDeEmail", servicos.GetRequiredService<IOptions<IdentityOptions>>().Value.Tokens.EmailConfirmationTokenProvider);
    }
}
