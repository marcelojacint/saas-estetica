using SaasEstetica.Application.Tenancy;

namespace SaasEstetica.Web.Tenancy;

/// <summary>Implementação do ITenantContext para requisições web, preenchida pelo ResolucaoDeTenantFilter.</summary>
public sealed class TenantDaRequisicao : ITenantContext
{
    public TenantAtual? Atual { get; private set; }

    /// <summary>Uma vez por requisição. Trocar o tenant no meio do caminho é tratado como falha de segurança.</summary>
    public void Definir(TenantAtual tenant) =>
        Atual = Atual is null ? tenant : throw new InvalidOperationException("O tenant desta requisição já foi definido.");
}
