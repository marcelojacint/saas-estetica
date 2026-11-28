using SaasEstetica.Application.Cadastro;
using SaasEstetica.Application.Comum;
using SaasEstetica.Application.Documentos;
using SaasEstetica.Domain.Documentos;
using SaasEstetica.UnitTests.Acesso;
using SaasEstetica.Application.Acesso;

namespace SaasEstetica.UnitTests.Cadastro;

/// <summary>Spec 037, User Stories 1 e 2: validação do formulário, endereço e envio da confirmação.</summary>
public class CadastrarEstabelecimentoTests
{
    private static readonly PedidoDeCadastro PedidoValido = new()
    {
        NomeDoEstabelecimento = "  Studio Bella ",
        Endereco = "studio-bella",
        Nome = " Carla Souza ",
        Email = " carla@exemplo.com ",
        Celular = "(11) 98765-4321",
        Senha = "senha-da-carla",
        Aceite = true,
    };

    private readonly CatalogoFalso _catalogo = new();
    private readonly CadastrosFalsos _cadastros = new();
    private readonly EmailsFalsos _emails = new();

    private CadastrarEstabelecimento Cadastrar() =>
        new(_catalogo, _cadastros, new EmailDeConfirmacao(_emails, new EnderecosFalsos()));

    private Task<Resultado> Executar(PedidoDeCadastro pedido) => Cadastrar().ExecutarAsync(pedido, CancellationToken.None);

    [Fact]
    public async Task Cadastro_valido_cria_o_estabelecimento_com_os_dados_normalizados()
    {
        var resultado = await Executar(PedidoValido);

        Assert.True(resultado.Sucesso);
        var novo = Assert.IsType<NovoEstabelecimento>(_cadastros.Recebido);
        Assert.Equal("studio-bella", novo.Endereco);
        Assert.Equal("Studio Bella", novo.NomeDoEstabelecimento);
        Assert.Equal("Carla Souza", novo.NomeDaDona);
        Assert.Equal("carla@exemplo.com", novo.Email);
        Assert.Equal("+5511987654321", novo.Celular);
        Assert.Equal("senha-da-carla", novo.Senha);
        Assert.Equal(
            [new VersaoDeDocumento(DocumentoLegal.TermosDeUso, "0.1"), new VersaoDeDocumento(DocumentoLegal.PoliticaDePrivacidade, "0.1")],
            novo.Documentos);
    }

    [Fact]
    public async Task Depois_do_cadastro_a_dona_recebe_o_link_de_confirmacao()
    {
        await Executar(PedidoValido);

        var (para, assunto, texto) = Assert.Single(_emails.Enviados);
        Assert.Equal("carla@exemplo.com", para);
        Assert.Equal("Studio Bella: confirme seu e-mail para liberar o painel", assunto);
        Assert.Contains("Olá, Carla!", texto);
        Assert.Contains($"https://exemplo/studio-bella/painel/confirmar-email?usuario={_cadastros.UsuarioId}&token=TOKEN", texto);
        Assert.Contains("48 horas", texto);
        Assert.Contains("ignore este e-mail", texto);
    }

    [Fact]
    public async Task Falha_no_envio_do_email_nao_desfaz_o_cadastro()
    {
        _emails.ForaDoAr = true;

        var resultado = await Executar(PedidoValido);

        Assert.True(resultado.Sucesso);
        Assert.NotNull(_cadastros.Recebido);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Endereco_vazio_usa_a_sugestao_do_nome(string? endereco)
    {
        await Executar(PedidoValido with { NomeDoEstabelecimento = "Espaço Lírio & Cia", Endereco = endereco });

        Assert.Equal("espaco-lirio-cia", _cadastros.Recebido?.Endereco);
    }

    [Theory]
    [InlineData(nameof(PedidoDeCadastro.NomeDoEstabelecimento), "  ", "Informe o nome do seu espaço.")]
    [InlineData(nameof(PedidoDeCadastro.NomeDoEstabelecimento), "#121", "Use até 120 caracteres.")]
    [InlineData(nameof(PedidoDeCadastro.Endereco), "Studio-Bella", "Use só letras minúsculas sem acento, números e hífen.")]
    [InlineData(nameof(PedidoDeCadastro.Endereco), "estética", "Use só letras minúsculas sem acento, números e hífen.")]
    [InlineData(nameof(PedidoDeCadastro.Endereco), "ab", "O endereço precisa ter de 3 a 60 caracteres.")]
    [InlineData(nameof(PedidoDeCadastro.Endereco), "painel", "Esse endereço não está disponível. Escolha outro.")]
    [InlineData(nameof(PedidoDeCadastro.Nome), "", "Informe o seu nome.")]
    [InlineData(nameof(PedidoDeCadastro.Nome), "#101", "Use até 100 caracteres.")]
    [InlineData(nameof(PedidoDeCadastro.Email), "", "Informe o e-mail.")]
    [InlineData(nameof(PedidoDeCadastro.Email), "carla", "Confira o e-mail. Ele precisa ser como nome@exemplo.com.")]
    [InlineData(nameof(PedidoDeCadastro.Email), "carla@exemplo", "Confira o e-mail. Ele precisa ser como nome@exemplo.com.")]
    [InlineData(nameof(PedidoDeCadastro.Email), "Carla <carla@exemplo.com>", "Confira o e-mail. Ele precisa ser como nome@exemplo.com.")]
    [InlineData(nameof(PedidoDeCadastro.Email), "#257", "Confira o e-mail. Ele precisa ser como nome@exemplo.com.")]
    [InlineData(nameof(PedidoDeCadastro.Celular), "", "Informe o celular com DDD.")]
    [InlineData(nameof(PedidoDeCadastro.Celular), "1234", "Confira o celular. Ele precisa ter DDD e 9 dígitos, como (11) 98765-4321.")]
    [InlineData(nameof(PedidoDeCadastro.Senha), "", "Crie uma senha.")]
    [InlineData(nameof(PedidoDeCadastro.Senha), "1234567", "A senha precisa ter pelo menos 8 caracteres.")]
    [InlineData(nameof(PedidoDeCadastro.Senha), " CARLA@exemplo.com", "A senha não pode ser igual ao e-mail.")]
    public async Task Campo_invalido_volta_com_a_mensagem_e_nada_e_criado(string campo, string valor, string mensagem)
    {
        var resultado = await Executar(Com(campo, valor));

        Assert.Equal(new Notificacao(campo, mensagem), Assert.Single(resultado.Notificacoes));
        Assert.Null(_cadastros.Recebido);
        Assert.Empty(_emails.Enviados);
    }

    [Fact]
    public async Task Sem_o_aceite_nada_e_criado()
    {
        var resultado = await Executar(PedidoValido with { Aceite = false });

        Assert.Equal(
            new Notificacao(nameof(PedidoDeCadastro.Aceite), "Para criar a conta, aceite os termos de uso e a política de privacidade."),
            Assert.Single(resultado.Notificacoes));
        Assert.Null(_cadastros.Recebido);
    }

    [Fact]
    public async Task Todos_os_erros_voltam_de_uma_vez()
    {
        var resultado = await Executar(new PedidoDeCadastro());

        Assert.Equal(
            [nameof(PedidoDeCadastro.NomeDoEstabelecimento), nameof(PedidoDeCadastro.Endereco), nameof(PedidoDeCadastro.Nome),
             nameof(PedidoDeCadastro.Email), nameof(PedidoDeCadastro.Celular), nameof(PedidoDeCadastro.Senha), nameof(PedidoDeCadastro.Aceite)],
            resultado.Notificacoes.Select(n => n.Chave));
        Assert.Contains(new Notificacao(nameof(PedidoDeCadastro.Endereco), "Escolha o endereço da sua página."), resultado.Notificacoes);
    }

    [Fact]
    public async Task Endereco_em_uso_e_recusado_com_uma_dica()
    {
        _catalogo.EmUso.Add("studio-bella");

        var resultado = await Executar(PedidoValido);

        Assert.Equal(EnderecoEmUso("studio-bella"), Assert.Single(resultado.Notificacoes));
        Assert.Null(_cadastros.Recebido);
    }

    [Fact]
    public async Task Endereco_tomado_por_outro_cadastro_ao_mesmo_tempo_tem_a_mesma_mensagem()
    {
        _cadastros.Situacao = SituacaoDoCadastro.EnderecoEmUso;

        var resultado = await Executar(PedidoValido);

        Assert.Equal(EnderecoEmUso("studio-bella"), Assert.Single(resultado.Notificacoes));
        Assert.Empty(_emails.Enviados);
    }

    [Theory]
    [InlineData(SituacaoDoCadastro.SenhaCurta, "A senha precisa ter pelo menos 8 caracteres.")]
    [InlineData(SituacaoDoCadastro.SenhaIgualAoEmail, "A senha não pode ser igual ao e-mail.")]
    public async Task Senha_recusada_pelas_regras_da_conta_volta_no_campo(SituacaoDoCadastro situacao, string mensagem)
    {
        _cadastros.Situacao = situacao;

        var resultado = await Executar(PedidoValido);

        Assert.Equal(new Notificacao(nameof(PedidoDeCadastro.Senha), mensagem), Assert.Single(resultado.Notificacoes));
    }

    private static Notificacao EnderecoEmUso(string endereco) => new(nameof(PedidoDeCadastro.Endereco),
        $"Esse endereço já está em uso. Experimente acrescentar o bairro ou a cidade, como {endereco}-centro.");

    // "#121" vira um texto de 121 caracteres (e-mail com o domínio no fim).
    private static PedidoDeCadastro Com(string campo, string valor)
    {
        if (valor.StartsWith('#') && int.TryParse(valor[1..], out var tamanho))
            valor = campo == nameof(PedidoDeCadastro.Email) ? new string('a', tamanho - "@exemplo.com".Length) + "@exemplo.com" : new string('a', tamanho);

        return campo switch
        {
            nameof(PedidoDeCadastro.NomeDoEstabelecimento) => PedidoValido with { NomeDoEstabelecimento = valor },
            nameof(PedidoDeCadastro.Endereco) => PedidoValido with { Endereco = valor },
            nameof(PedidoDeCadastro.Nome) => PedidoValido with { Nome = valor },
            nameof(PedidoDeCadastro.Email) => PedidoValido with { Email = valor },
            nameof(PedidoDeCadastro.Celular) => PedidoValido with { Celular = valor },
            nameof(PedidoDeCadastro.Senha) => PedidoValido with { Senha = valor },
            _ => throw new ArgumentOutOfRangeException(nameof(campo)),
        };
    }
}
