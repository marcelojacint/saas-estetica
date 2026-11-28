using SaasEstetica.Domain.Tenants;
using SaasEstetica.Infrastructure.Persistencia;

namespace SaasEstetica.IntegrationTests.Infraestrutura;

/// <summary>Empresas no catálogo (Tenants), que toda tabela do estabelecimento referencia por chave estrangeira.</summary>
public static class EmpresasDeTeste
{
    public static async Task<Guid> Criar(SaasEsteticaDbContext contexto, string nome = "Empresa de teste")
    {
        var empresa = new Tenant($"empresa-{Guid.NewGuid():N}", nome);
        contexto.Tenants.Add(empresa);
        await contexto.SaveChangesAsync();
        return empresa.Id;
    }
}
