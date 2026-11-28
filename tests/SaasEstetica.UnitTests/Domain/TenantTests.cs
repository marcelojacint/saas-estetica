using SaasEstetica.Domain.Tenants;

namespace SaasEstetica.UnitTests.Domain;

public class TenantTests
{
    [Fact]
    public void Estabelecimento_novo_comeca_em_teste_no_fuso_de_brasilia()
    {
        var tenant = new Tenant("studio-bella", "Studio Bella");

        Assert.Equal(StatusDoTenant.Teste, tenant.Status);
        Assert.Equal("America/Sao_Paulo", tenant.Fuso);
    }

    [Fact]
    public void Status_zero_nao_e_um_status_valido()
    {
        // O banco guarda o status como tinyint; 0 não pode virar um status por acidente.
        Assert.False(Enum.IsDefined((StatusDoTenant)0));
    }
}
