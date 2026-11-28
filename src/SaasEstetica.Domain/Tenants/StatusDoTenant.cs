namespace SaasEstetica.Domain.Tenants;

/// <summary>Situação da assinatura do estabelecimento (PRD, seção 5.4). Guardado como tinyint; 0 não é válido.</summary>
public enum StatusDoTenant : byte
{
    Teste = 1,
    Ativo = 2,

    /// <summary>Inadimplente há 7 dias: painel só leitura e agendamento online pausado.</summary>
    Restrito = 3,

    /// <summary>Inadimplente há 30 dias: acesso bloqueado, dados preservados.</summary>
    Suspenso = 4,

    Cancelado = 5,
}
