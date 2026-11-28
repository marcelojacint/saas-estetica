using SaasEstetica.IntegrationTests.Persistencia;

namespace SaasEstetica.IntegrationTests.Isolamento;

/// <summary>
/// Um exemplo de cada entidade ITenantOwned, para o teste de isolamento gravar nos tenants A e B.
/// Entidade nova do tenant entra aqui (AGENTS.md, regra 1); o teste falha enquanto faltar.
/// O exemplo devolve tudo o que precisa ser gravado, na ordem: um agendamento, por exemplo, vem junto
/// com a cliente, a profissional e o serviço dele. Cada chamada cria objetos novos.
/// </summary>
public static class ExemplosDeIsolamento
{
    public static IReadOnlyDictionary<Type, Func<IEnumerable<object>>> Todos { get; } = new Dictionary<Type, Func<IEnumerable<object>>>
    {
        [typeof(RegistroDoTenant)] = () => [new RegistroDoTenant("exemplo de isolamento")],
    };
}
