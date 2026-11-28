using SaasEstetica.Domain.Tenants;

namespace SaasEstetica.UnitTests.Domain;

/// <summary>Spec 037, FR-002 a FR-004: sugestão do endereço a partir do nome, formato e palavras reservadas.</summary>
public class EnderecoDoEstabelecimentoTests
{
    [Theory]
    [InlineData("Studio Bella", "studio-bella")]
    [InlineData("Espaço Lírio & Cia", "espaco-lirio-cia")]
    [InlineData("  --Clínica   Estética--  ", "clinica-estetica")]
    [InlineData("Ateliê 2 Irmãs", "atelie-2-irmas")]
    [InlineData("STUDIO_BELLA.com", "studio-bella-com")]
    [InlineData("✨✨", "")]
    [InlineData("   ", "")]
    [InlineData(null, "")]
    public void Sugere_o_endereco_a_partir_do_nome(string? nome, string esperado) =>
        Assert.Equal(esperado, EnderecoDoEstabelecimento.Sugerir(nome));

    [Fact]
    public void Sugestao_de_nome_comprido_fica_em_60_caracteres_sem_hifen_no_fim()
    {
        var nome = new string('a', 59) + " bella studio";

        var sugestao = EnderecoDoEstabelecimento.Sugerir(nome);

        Assert.Equal(new string('a', 59), sugestao);
        Assert.Null(EnderecoDoEstabelecimento.Validar(sugestao));
    }

    [Theory]
    [InlineData("studio-bella")]
    [InlineData("abc")]
    [InlineData("a1b")]
    [InlineData("2-irmas")]
    public void Endereco_no_formato_e_aceito(string endereco) =>
        Assert.Null(EnderecoDoEstabelecimento.Validar(endereco));

    [Fact]
    public void Endereco_de_60_caracteres_e_aceito() =>
        Assert.Null(EnderecoDoEstabelecimento.Validar(new string('a', 60)));

    [Theory]
    [InlineData("Studio-Bella")]
    [InlineData("studio bella")]
    [InlineData("estética")]
    [InlineData("studio_bella")]
    [InlineData("-studio")]
    [InlineData("studio-")]
    [InlineData("studio--bella")]
    [InlineData("")]
    public void Endereco_fora_do_formato_e_recusado(string endereco) =>
        Assert.Equal(ProblemaNoEndereco.Formato, EnderecoDoEstabelecimento.Validar(endereco));

    [Theory]
    [InlineData("ab")]
    [InlineData("a")]
    public void Endereco_curto_e_recusado(string endereco) =>
        Assert.Equal(ProblemaNoEndereco.Tamanho, EnderecoDoEstabelecimento.Validar(endereco));

    [Fact]
    public void Endereco_de_61_caracteres_e_recusado() =>
        Assert.Equal(ProblemaNoEndereco.Tamanho, EnderecoDoEstabelecimento.Validar(new string('a', 61)));

    [Theory]
    [InlineData("painel")]
    [InlineData("plataforma")]
    [InlineData("api")]
    [InlineData("entrar")]
    [InlineData("cadastro")]
    [InlineData("termos")]
    [InlineData("privacidade")]
    [InlineData("webhooks")]
    [InlineData("conta")]
    public void Palavra_reservada_e_recusada(string endereco) =>
        Assert.Equal(ProblemaNoEndereco.Reservado, EnderecoDoEstabelecimento.Validar(endereco));

    [Fact]
    public void Palavras_reservadas_estao_no_formato_de_endereco()
    {
        // Uma palavra reservada fora do formato nunca seria usada como endereço e só esconderia um erro de digitação na lista.
        var foraDoFormato = EnderecoDoEstabelecimento.Reservados
            .Where(p => !System.Text.RegularExpressions.Regex.IsMatch(p, @"\A[a-z0-9]+(?:-[a-z0-9]+)*\z"));

        Assert.Empty(foraDoFormato);
    }

    [Fact]
    public void Problema_zero_nao_e_um_problema_valido() =>
        Assert.False(Enum.IsDefined((ProblemaNoEndereco)0));
}
