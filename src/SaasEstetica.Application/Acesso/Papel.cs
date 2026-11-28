namespace SaasEstetica.Application.Acesso;

/// <summary>
/// Papel da conta no estabelecimento (PRD, seção 4). Cada conta tem um papel; a dona que também atende
/// continua Dono e ganha a coluna na agenda pelo cadastro de profissional. Guardado como tinyint; 0 não vale.
/// O que cada papel pode fazer está nas políticas (docs/permissoes.md), nunca em checagem solta de papel.
/// </summary>
public enum Papel : byte
{
    Dono = 1,
    Recepcao = 2,
    Profissional = 3,
    Cliente = 4,
    Plataforma = 5,
}
