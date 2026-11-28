namespace SaasEstetica.Application.Comum;

/// <summary>Regra de negócio violada (AGENTS.md, regra 3). A chave é o nome do campo, ou <see cref="Geral"/> para a tela toda.</summary>
public sealed record Notificacao(string Chave, string Mensagem)
{
    public const string Geral = "";
}

/// <summary>Resposta de um caso de uso: sucesso, ou as notificações que impediram a operação.</summary>
public sealed class Resultado
{
    private static readonly Resultado Sem = new([]);

    private Resultado(IReadOnlyList<Notificacao> notificacoes) => Notificacoes = notificacoes;

    public IReadOnlyList<Notificacao> Notificacoes { get; }

    public bool Sucesso => Notificacoes.Count == 0;

    public static Resultado Ok() => Sem;

    public static Resultado Falha(params Notificacao[] notificacoes) =>
        notificacoes.Length > 0 ? new Resultado(notificacoes) : throw new ArgumentException("Falha precisa de ao menos uma notificação.", nameof(notificacoes));

    public static Resultado Falha(string chave, string mensagem) => Falha(new Notificacao(chave, mensagem));
}
