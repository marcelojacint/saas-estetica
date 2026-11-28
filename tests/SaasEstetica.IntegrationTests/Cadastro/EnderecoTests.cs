using System.Net;
using Microsoft.Extensions.DependencyInjection;
using SaasEstetica.Application.Cadastro;
using SaasEstetica.Application.Documentos;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Cadastro;

/// <summary>Spec 037, User Story 2: escolher um endereço válido e livre.</summary>
public class EnderecoTests(SqlServerFixture sqlServer) : CenarioDeCadastro(sqlServer)
{
    [Fact]
    public async Task Endereco_em_uso_e_recusado_com_uma_dica()
    {
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());

        var resposta = await Cadastrar(Aplicacao.Navegador(), Com(DadosDaCarla(), "Email", "outra@exemplo.com"));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains("Esse endereço já está em uso. Experimente acrescentar o bairro ou a cidade, como studio-bella-centro.",
            await resposta.Content.ReadAsStringAsync());
        Assert.Equal(1, await QuantosTenants());
    }

    [Theory]
    [InlineData("Studio Bella")]
    [InlineData("studio_bella")]
    [InlineData("estética")]
    public async Task Endereco_fora_do_formato_e_recusado(string endereco)
    {
        var resposta = await Cadastrar(Aplicacao.Navegador(), DadosDaCarla(endereco));

        Assert.Contains("Use só letras minúsculas sem acento, números e hífen.", await resposta.Content.ReadAsStringAsync());
        Assert.Equal(0, await QuantosTenants());
    }

    [Theory]
    [InlineData("painel")]
    [InlineData("plataforma")]
    [InlineData("api")]
    public async Task Palavra_reservada_e_recusada(string endereco)
    {
        var resposta = await Cadastrar(Aplicacao.Navegador(), DadosDaCarla(endereco));

        Assert.Contains("Esse endereço não está disponível. Escolha outro.", await resposta.Content.ReadAsStringAsync());
        Assert.Equal(0, await QuantosTenants());
    }

    [Fact]
    public async Task Endereco_vazio_usa_a_sugestao_do_nome()
    {
        var campos = Com(Com(DadosDaCarla(""), "NomeDoEstabelecimento", "Espaço Lírio"), "Email", "lirio@exemplo.com");

        var resposta = await Cadastrar(Aplicacao.Navegador(), campos);

        Assert.Equal("/cadastro/confirme-seu-email", Formularios.Destino(resposta));
        Assert.NotNull(await TenantDe("espaco-lirio"));
    }

    [Fact]
    public async Task Sugestao_volta_preenchida_quando_falta_corrigir_outro_campo()
    {
        var campos = Com(Com(DadosDaCarla(""), "NomeDoEstabelecimento", "Espaço Lírio"), "Celular", "1234");

        var pagina = await (await Cadastrar(Aplicacao.Navegador(), campos)).Content.ReadAsStringAsync();

        Assert.Contains("value=\"espaco-lirio\"", pagina);
    }

    [Fact]
    public async Task Dois_cadastros_ao_mesmo_tempo_com_o_mesmo_endereco_criam_um_estabelecimento_so()
    {
        var respostas = await Task.WhenAll(
            Cadastrar(Aplicacao.Navegador(), DadosDaCarla()),
            Cadastrar(Aplicacao.Navegador(), Com(DadosDaCarla(), "Email", "outra@exemplo.com")));

        Assert.Equal(1, await QuantosTenants());
        Assert.Single(respostas, r => r.StatusCode == HttpStatusCode.Found);
        var recusada = Assert.Single(respostas, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Contains("Esse endereço já está em uso.", await recusada.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Endereco_tomado_entre_a_conferencia_e_a_gravacao_volta_como_em_uso()
    {
        // A conferência do caso de uso não pega a corrida; quem garante é o índice único (R3). Aqui a porta
        // recebe o mesmo endereço duas vezes, como se os dois cadastros tivessem passado pela conferência juntos.
        await Cadastrar(Aplicacao.Navegador(), DadosDaCarla());
        using var escopo = Aplicacao.Services.CreateScope();
        var cadastros = escopo.ServiceProvider.GetRequiredService<ICadastroDeEstabelecimentos>();

        var resultado = await cadastros.CadastrarAsync(
            new NovoEstabelecimento("studio-bella", "Outro Studio Bella", "Outra Dona", "outra@exemplo.com", "+5511912345678", "senha-da-outra", DocumentosLegais.Vigentes),
            CancellationToken.None);

        Assert.Equal(SituacaoDoCadastro.EnderecoEmUso, resultado.Situacao);
        Assert.Equal(1, await QuantosTenants());
        Assert.Equal(1, await LinhasEmTodosOsTenants("Usuarios"));
    }
}
