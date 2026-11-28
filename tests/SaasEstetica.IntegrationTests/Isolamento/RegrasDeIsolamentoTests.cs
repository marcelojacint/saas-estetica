using SaasEstetica.IntegrationTests.Infraestrutura;
using SaasEstetica.IntegrationTests.Persistencia;

namespace SaasEstetica.IntegrationTests.Isolamento;

/// <summary>
/// Regras de isolamento conferidas no modelo do EF, sem banco. Valem para o modelo da aplicação e para o de
/// teste; os modelos com falhas provam que cada regra pega o erro que deveria.
/// </summary>
public class RegrasDeIsolamentoTests
{
    public static TheoryData<string> Contextos => new(Modelos.Aplicacao, Modelos.DeTeste);

    [Theory]
    [MemberData(nameof(Contextos))]
    public void Toda_entidade_com_TenantId_implementa_ITenantOwned(string contexto)
    {
        Assert.Empty(RegrasDeIsolamento.ComTenantIdSemITenantOwned(Modelos.De(contexto)));
    }

    [Theory]
    [MemberData(nameof(Contextos))]
    public void Toda_entidade_do_tenant_tem_o_filtro_de_tenant(string contexto)
    {
        Assert.Empty(RegrasDeIsolamento.DoTenantSemFiltro(Modelos.De(contexto)));
    }

    [Theory]
    [MemberData(nameof(Contextos))]
    public void Toda_entidade_do_tenant_aponta_para_a_empresa(string contexto)
    {
        Assert.Empty(RegrasDeIsolamento.DoTenantSemChaveParaAEmpresa(Modelos.De(contexto)));
    }

    [Theory]
    [MemberData(nameof(Contextos))]
    public void Indices_unicos_e_chaves_alternativas_comecam_por_TenantId(string contexto)
    {
        Assert.Empty(RegrasDeIsolamento.UnicosSemTenantNaFrente(Modelos.De(contexto)));
    }

    [Theory]
    [MemberData(nameof(Contextos))]
    public void Toda_entidade_do_tenant_tem_exemplo_para_o_teste_de_isolamento(string contexto)
    {
        Assert.Empty(RegrasDeIsolamento.DoTenantSemExemplo(Modelos.De(contexto), ExemplosDeIsolamento.Todos.Keys));
    }

    [Fact]
    public void Modelo_de_teste_tem_ao_menos_uma_entidade_do_tenant()
    {
        // Sem isso, enquanto a aplicação não tiver entidades do tenant, os testes por entidade não testariam nada.
        Assert.Contains(RegrasDeIsolamento.DoTenant(Modelos.De(Modelos.DeTeste)), t => t.ClrType == typeof(RegistroDoTenant));
    }

    [Fact]
    public void Pega_entidade_com_TenantId_que_esqueceu_o_ITenantOwned()
    {
        Assert.Equal([nameof(EntidadeEsquecida)], RegrasDeIsolamento.ComTenantIdSemITenantOwned(Modelos.De(Modelos.ComFalhas)));
    }

    [Fact]
    public void Pega_entidade_do_tenant_sem_o_filtro_de_tenant()
    {
        Assert.Equal([nameof(RegistroForaDoContextoDaAplicacao)], RegrasDeIsolamento.DoTenantSemFiltro(Modelos.De(Modelos.SemConvencao)));
    }

    [Fact]
    public void Pega_entidade_do_tenant_sem_chave_para_a_empresa()
    {
        Assert.Equal([nameof(RegistroForaDoContextoDaAplicacao)], RegrasDeIsolamento.DoTenantSemChaveParaAEmpresa(Modelos.De(Modelos.SemConvencao)));
    }

    [Fact]
    public void Pega_indice_unico_sem_TenantId_na_frente_e_aceita_o_que_comeca_por_ele()
    {
        Assert.Equal([$"{nameof(ClienteComEmailUnicoGlobal)} (Email)"], RegrasDeIsolamento.UnicosSemTenantNaFrente(Modelos.De(Modelos.ComFalhas)));
    }

    [Fact]
    public void Pega_entidade_do_tenant_sem_exemplo()
    {
        var semExemplo = RegrasDeIsolamento.DoTenantSemExemplo(Modelos.De(Modelos.ComFalhas), ExemplosDeIsolamento.Todos.Keys);

        Assert.Equal([nameof(ClienteComEmailUnicoGlobal), nameof(ClienteComEmailUnicoPorTenant)], semExemplo.Order());
    }
}
