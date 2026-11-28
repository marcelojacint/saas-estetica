using SaasEstetica.Domain;

namespace SaasEstetica.UnitTests.Domain;

public class EntidadeTests
{
    private sealed class EntidadeQualquer : Entidade;

    [Fact]
    public void Entidade_nova_ja_nasce_com_guid_versao_7()
    {
        var entidade = new EntidadeQualquer();

        Assert.Equal(7, entidade.Id.Version);
    }

    [Fact]
    public void Cada_entidade_nova_recebe_um_id_diferente()
    {
        Assert.NotEqual(new EntidadeQualquer().Id, new EntidadeQualquer().Id);
    }
}
