namespace SaasEstetica.Application.Tenancy;

/// <summary>
/// Tentativa de ler ou gravar dados fora do tenant atual. É violação de segurança, não regra de negócio,
/// por isso é exceção e não notificação (AGENTS.md, regra 3).
/// </summary>
public sealed class ViolacaoDeIsolamentoException(string mensagem) : Exception(mensagem);
