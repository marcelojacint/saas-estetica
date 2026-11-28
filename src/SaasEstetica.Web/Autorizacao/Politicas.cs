using Microsoft.AspNetCore.Authorization;
using SaasEstetica.Application.Acesso;

namespace SaasEstetica.Web.Autorizacao;

/// <summary>
/// Políticas de autorização por papel. A <see cref="Matriz"/> é a fonte: dela saem as políticas registradas,
/// e o teste MatrizDePermissoesTests confere que o docs/permissoes.md mostra a mesma coisa.
/// Controllers usam [Authorize(Policy = Politicas.X)]; nunca [Authorize(Roles = ...)] nem IsInRole solto.
/// </summary>
public static class Politicas
{
    public const string PodeUsarOPainel = nameof(PodeUsarOPainel);
    public const string PodeVerTodaAgenda = nameof(PodeVerTodaAgenda);
    public const string PodeVerPropriaAgenda = nameof(PodeVerPropriaAgenda);
    public const string PodeGerenciarAgendamentos = nameof(PodeGerenciarAgendamentos);
    public const string PodeConcluirAtendimento = nameof(PodeConcluirAtendimento);
    public const string PodeGerenciarClientes = nameof(PodeGerenciarClientes);
    public const string PodeVerHistoricoDaCliente = nameof(PodeVerHistoricoDaCliente);
    public const string PodeGerenciarServicos = nameof(PodeGerenciarServicos);
    public const string PodeGerenciarEquipe = nameof(PodeGerenciarEquipe);
    public const string PodeGerenciarEstabelecimento = nameof(PodeGerenciarEstabelecimento);
    public const string PodeGerenciarAssinatura = nameof(PodeGerenciarAssinatura);
    public const string PodeVerRelatorios = nameof(PodeVerRelatorios);
    public const string PodeUsarAreaDaCliente = nameof(PodeUsarAreaDaCliente);
    public const string PodeUsarAPlataforma = nameof(PodeUsarAPlataforma);

    private static readonly Papel[] Equipe = [Papel.Dono, Papel.Recepcao, Papel.Profissional];
    private static readonly Papel[] DonoERecepcao = [Papel.Dono, Papel.Recepcao];
    private static readonly Papel[] SoDono = [Papel.Dono];

    public static IReadOnlyDictionary<string, Papel[]> Matriz { get; } = new Dictionary<string, Papel[]>
    {
        [PodeUsarOPainel] = Equipe,
        [PodeVerTodaAgenda] = DonoERecepcao,
        [PodeVerPropriaAgenda] = Equipe,
        [PodeGerenciarAgendamentos] = DonoERecepcao,
        [PodeConcluirAtendimento] = Equipe,
        [PodeGerenciarClientes] = DonoERecepcao,
        [PodeVerHistoricoDaCliente] = Equipe,
        [PodeGerenciarServicos] = SoDono,
        [PodeGerenciarEquipe] = SoDono,
        [PodeGerenciarEstabelecimento] = SoDono,
        [PodeGerenciarAssinatura] = SoDono,
        [PodeVerRelatorios] = SoDono,
        [PodeUsarAreaDaCliente] = [Papel.Cliente],
        [PodeUsarAPlataforma] = [Papel.Plataforma],
    };

    public static IServiceCollection AddPoliticasDeAcesso(this IServiceCollection services)
    {
        var autorizacao = services.AddAuthorizationBuilder();
        foreach (var (politica, papeis) in Matriz)
            autorizacao.AddPolicy(politica, p => p.RequireAuthenticatedUser().RequireRole(papeis.Select(papel => papel.ToString())));
        return services;
    }
}
