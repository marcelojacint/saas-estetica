using SaasEstetica.Application.Acesso;
using SaasEstetica.Application.Cadastro;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Domain.Tenants;

namespace SaasEstetica.UnitTests.Cadastro;

internal sealed class CatalogoFalso : ICatalogoDeTenants
{
    public HashSet<string> EmUso { get; } = [];

    public Task<TenantAtual?> BuscarPorSlugAsync(string slug, CancellationToken cancellationToken) =>
        Task.FromResult(EmUso.Contains(slug) ? new TenantAtual(Guid.CreateVersion7(), slug, slug, StatusDoTenant.Ativo, Tenant.FusoPadrao) : null);

    public Task<TenantAtual?> BuscarPorIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult<TenantAtual?>(null);
}

internal sealed class CadastrosFalsos : ICadastroDeEstabelecimentos
{
    public SituacaoDoCadastro Situacao { get; set; } = SituacaoDoCadastro.Criado;
    public Guid UsuarioId { get; } = Guid.CreateVersion7();
    public NovoEstabelecimento? Recebido { get; private set; }

    public Task<ResultadoDoCadastro> CadastrarAsync(NovoEstabelecimento novo, CancellationToken cancellationToken)
    {
        Recebido = novo;
        return Task.FromResult(Situacao == SituacaoDoCadastro.Criado
            ? new ResultadoDoCadastro(Situacao, new PedidoDeConfirmacao(UsuarioId, novo.Email, novo.NomeDaDona, "TOKEN"))
            : new ResultadoDoCadastro(Situacao));
    }
}
