using System.Net.Mail;
using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Comum;
using SaasEstetica.Application.Documentos;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Domain.Tenants;

namespace SaasEstetica.Application.Cadastro;

/// <summary>O formulário de cadastro, como a dona preencheu.</summary>
public sealed record PedidoDeCadastro
{
    public string? NomeDoEstabelecimento { get; init; }
    public string? Endereco { get; init; }
    public string? Nome { get; init; }
    public string? Email { get; init; }
    public string? Celular { get; init; }
    public string? Senha { get; init; }
    public bool Aceite { get; init; }
}

/// <summary>Dados já validados e normalizados, prontos para gravar.</summary>
public sealed record NovoEstabelecimento(
    string Endereco, string NomeDoEstabelecimento, string NomeDaDona, string Email, string Celular, string Senha,
    IReadOnlyList<VersaoDeDocumento> Documentos);

public enum SituacaoDoCadastro
{
    Criado,
    EnderecoEmUso,
    SenhaCurta,
    SenhaIgualAoEmail,
}

public sealed record ResultadoDoCadastro(SituacaoDoCadastro Situacao, PedidoDeConfirmacao? Confirmacao = null);

/// <summary>
/// Grava, numa transação só, o estabelecimento em Teste, a conta da dona, a assinatura de teste e os aceites
/// (spec 037, FR-011). Quem implementa é a Infrastructure, que define o tenant novo num escopo próprio.
/// </summary>
public interface ICadastroDeEstabelecimentos
{
    Task<ResultadoDoCadastro> CadastrarAsync(NovoEstabelecimento novo, CancellationToken cancellationToken);
}

/// <summary>
/// Cadastro público do estabelecimento (spec 037): valida o formulário, grava tudo e manda o link de
/// confirmação. Todos os erros de campo voltam juntos, para a dona corrigir de uma vez.
/// </summary>
public sealed class CadastrarEstabelecimento(ICatalogoDeTenants catalogo, ICadastroDeEstabelecimentos cadastros, EmailDeConfirmacao confirmacao)
{
    private const int TamanhoDoNomeDoEstabelecimento = 120;
    private const int TamanhoDoNome = 100;
    private const int TamanhoDoEmail = 256;

    public async Task<Resultado> ExecutarAsync(PedidoDeCadastro pedido, CancellationToken cancellationToken)
    {
        var erros = new List<Notificacao>();
        var nomeDoEstabelecimento = Obrigatorio(erros, nameof(PedidoDeCadastro.NomeDoEstabelecimento), pedido.NomeDoEstabelecimento,
            "Informe o nome do seu espaço.", TamanhoDoNomeDoEstabelecimento);
        var endereco = Endereco(erros, pedido.Endereco, nomeDoEstabelecimento);
        var nome = Obrigatorio(erros, nameof(PedidoDeCadastro.Nome), pedido.Nome, "Informe o seu nome.", TamanhoDoNome);
        var email = Email(erros, pedido.Email);
        var celular = Celular(erros, pedido.Celular);
        Senha(erros, pedido.Senha, email);
        if (!pedido.Aceite)
            erros.Add(new(nameof(PedidoDeCadastro.Aceite), "Para criar a conta, aceite os termos de uso e a política de privacidade."));

        if (erros.Count > 0)
            return Resultado.Falha([.. erros]);

        if (await catalogo.BuscarPorSlugAsync(endereco, cancellationToken) is not null)
            return EnderecoEmUso(endereco);

        var novo = new NovoEstabelecimento(endereco, nomeDoEstabelecimento, nome, email, celular!, pedido.Senha!, DocumentosLegais.Vigentes);
        var resultado = await cadastros.CadastrarAsync(novo, cancellationToken);
        return resultado.Situacao switch
        {
            SituacaoDoCadastro.Criado => await EnviarConfirmacao(resultado.Confirmacao!, novo, cancellationToken),
            SituacaoDoCadastro.EnderecoEmUso => EnderecoEmUso(endereco),
            SituacaoDoCadastro.SenhaCurta => Resultado.Falha(nameof(PedidoDeCadastro.Senha), RegrasDaSenha.MensagemCurta),
            _ => Resultado.Falha(nameof(PedidoDeCadastro.Senha), RegrasDaSenha.MensagemIgualAoEmail),
        };
    }

    // O cadastro já está gravado. Se o e-mail não sair, a dona recebe outro link quando entrar com e-mail e senha.
    private async Task<Resultado> EnviarConfirmacao(PedidoDeConfirmacao pedido, NovoEstabelecimento novo, CancellationToken cancellationToken)
    {
        try
        {
            await confirmacao.EnviarAsync(pedido, novo.Endereco, novo.NomeDoEstabelecimento, cancellationToken);
        }
        catch (FalhaNoEnvioDeEmailException)
        {
            // O EnvioDeEmailSmtp já registrou a falha no log.
        }

        return Resultado.Ok();
    }

    private static Resultado EnderecoEmUso(string endereco) => Resultado.Falha(nameof(PedidoDeCadastro.Endereco),
        $"Esse endereço já está em uso. Experimente acrescentar o bairro ou a cidade, como {endereco}-centro.");

    private static string Obrigatorio(List<Notificacao> erros, string campo, string? valor, string mensagemVazio, int tamanhoMaximo)
    {
        var texto = valor?.Trim() ?? "";
        if (texto.Length == 0)
            erros.Add(new(campo, mensagemVazio));
        else if (texto.Length > tamanhoMaximo)
            erros.Add(new(campo, $"Use até {tamanhoMaximo} caracteres."));
        return texto;
    }

    // Sem endereço, vale a sugestão a partir do nome (FR-002).
    private static string Endereco(List<Notificacao> erros, string? digitado, string nomeDoEstabelecimento)
    {
        var endereco = string.IsNullOrWhiteSpace(digitado) ? EnderecoDoEstabelecimento.Sugerir(nomeDoEstabelecimento) : digitado.Trim();
        string? mensagem = endereco.Length == 0
            ? "Escolha o endereço da sua página."
            : EnderecoDoEstabelecimento.Validar(endereco) switch
            {
                ProblemaNoEndereco.Formato => "Use só letras minúsculas sem acento, números e hífen.",
                ProblemaNoEndereco.Tamanho => $"O endereço precisa ter de {EnderecoDoEstabelecimento.TamanhoMinimo} a {EnderecoDoEstabelecimento.TamanhoMaximo} caracteres.",
                ProblemaNoEndereco.Reservado => "Esse endereço não está disponível. Escolha outro.",
                _ => null,
            };
        if (mensagem is not null)
            erros.Add(new(nameof(PedidoDeCadastro.Endereco), mensagem));
        return endereco;
    }

    private static string Email(List<Notificacao> erros, string? digitado)
    {
        var email = digitado?.Trim() ?? "";
        if (email.Length == 0)
            erros.Add(new(nameof(PedidoDeCadastro.Email), "Informe o e-mail."));
        else if (!EmailValido(email))
            erros.Add(new(nameof(PedidoDeCadastro.Email), "Confira o e-mail. Ele precisa ser como nome@exemplo.com."));
        return email;
    }

    // Só o endereço, sem nome na frente ("Carla <carla@x.com>"), e com domínio que tenha ponto.
    private static bool EmailValido(string email) =>
        email.Length <= TamanhoDoEmail
        && MailAddress.TryCreate(email, out var endereco)
        && endereco.Address == email
        && endereco.Host.Contains('.', StringComparison.Ordinal)
        && !endereco.Host.StartsWith('.')
        && !endereco.Host.EndsWith('.');

    private static string? Celular(List<Notificacao> erros, string? digitado)
    {
        if (string.IsNullOrWhiteSpace(digitado))
        {
            erros.Add(new(nameof(PedidoDeCadastro.Celular), "Informe o celular com DDD."));
            return null;
        }

        var celular = Domain.Comum.Celular.Normalizar(digitado);
        if (celular is null)
            erros.Add(new(nameof(PedidoDeCadastro.Celular), "Confira o celular. Ele precisa ter DDD e 9 dígitos, como (11) 98765-4321."));
        return celular;
    }

    private static void Senha(List<Notificacao> erros, string? senha, string email)
    {
        if (string.IsNullOrEmpty(senha))
            erros.Add(new(nameof(PedidoDeCadastro.Senha), "Crie uma senha."));
        else if (senha.Length < RegrasDaSenha.TamanhoMinimo)
            erros.Add(new(nameof(PedidoDeCadastro.Senha), RegrasDaSenha.MensagemCurta));
        else if (RegrasDaSenha.IgualAoEmail(senha, email))
            erros.Add(new(nameof(PedidoDeCadastro.Senha), RegrasDaSenha.MensagemIgualAoEmail));
    }
}
