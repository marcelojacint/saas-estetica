using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Infrastructure;
using SaasEstetica.IntegrationTests.Infraestrutura;
using SaasEstetica.IntegrationTests.Persistencia;

namespace SaasEstetica.IntegrationTests.Isolamento;

/// <summary>Primeira (filtro de consulta) e segunda (interceptador de gravação) barreiras de isolamento no EF Core.</summary>
[Collection(ColecaoSqlServer.Nome)]
public class FiltroEInterceptadorDeTenantTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private Guid _tenantA;
    private Guid _tenantB;
    private readonly string _banco = sqlServer.NovoBanco();

    public async Task InitializeAsync()
    {
        await using var contexto = Contexto(tenant: null);
        await contexto.Database.EnsureCreatedAsync();
        _tenantA = await EmpresasDeTeste.Criar(contexto, "Empresa A");
        _tenantB = await EmpresasDeTeste.Criar(contexto, "Empresa B");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Consulta_so_enxerga_os_dados_do_tenant_atual()
    {
        await Gravar(_tenantA, new RegistroDoTenant("do A"));
        await Gravar(_tenantB, new RegistroDoTenant("do B"));

        await using var comoA = Contexto(_tenantA);
        var descricoes = await comoA.Registros.Select(r => r.Descricao).ToListAsync();

        Assert.Equal(["do A"], descricoes);
    }

    [Fact]
    public async Task Sem_tenant_a_consulta_nao_enxerga_nada()
    {
        await Gravar(_tenantA, new RegistroDoTenant("do A"));

        await using var semTenant = Contexto(tenant: null);

        Assert.Empty(await semTenant.Registros.ToListAsync());
    }

    [Fact]
    public async Task Insert_preenche_o_TenantId_com_o_tenant_atual()
    {
        var registro = await Gravar(_tenantA, new RegistroDoTenant("novo"));

        Assert.Equal(_tenantA, registro.TenantId);
        Assert.Equal(_tenantA, await Sql.Escalar(_banco, $"SELECT TenantId FROM RegistrosDoTenant WHERE Id = '{registro.Id}'"));
    }

    [Fact]
    public async Task Insert_sem_tenant_e_recusado()
    {
        await Assert.ThrowsAsync<ViolacaoDeIsolamentoException>(() => Gravar(tenant: null, new RegistroDoTenant("sem dono")));
    }

    [Fact]
    public async Task Insert_com_o_TenantId_de_outro_tenant_e_recusado()
    {
        await using var comoA = Contexto(_tenantA);
        var registro = new RegistroDoTenant("para o B");
        comoA.Add(registro);
        comoA.Entry(registro).Property(r => r.TenantId).CurrentValue = _tenantB;

        await Assert.ThrowsAsync<ViolacaoDeIsolamentoException>(() => comoA.SaveChangesAsync());
    }

    [Fact]
    public async Task Update_de_registro_de_outro_tenant_e_recusado_e_vai_para_o_log_de_seguranca()
    {
        var doB = await Gravar(_tenantB, new RegistroDoTenant("do B"));

        await using var comoA = Contexto(_tenantA);
        comoA.Attach(doB);
        doB.Descrever("alterado pelo A");

        await Assert.ThrowsAsync<ViolacaoDeIsolamentoException>(() => comoA.SaveChangesAsync());
        Assert.Equal("do B", await Sql.Escalar(_banco, $"SELECT Descricao FROM RegistrosDoTenant WHERE Id = '{doB.Id}'"));
        Assert.Contains(LogsDeTeste.Registros, l =>
            l.Categoria == LogDeSeguranca.Categoria && l.Nivel == LogLevel.Error && l.Mensagem.Contains(doB.Id.ToString()));
    }

    [Fact]
    public async Task Delete_de_registro_de_outro_tenant_e_recusado()
    {
        var doB = await Gravar(_tenantB, new RegistroDoTenant("do B"));

        await using var comoA = Contexto(_tenantA);
        comoA.Remove(doB);

        await Assert.ThrowsAsync<ViolacaoDeIsolamentoException>(() => comoA.SaveChangesAsync());
        Assert.Equal(1, await Sql.Escalar(_banco, $"SELECT COUNT(*) FROM RegistrosDoTenant WHERE Id = '{doB.Id}'"));
    }

    [Fact]
    public async Task Trocar_o_TenantId_e_recusado()
    {
        var doA = await Gravar(_tenantA, new RegistroDoTenant("do A"));

        await using var comoA = Contexto(_tenantA);
        var registro = await comoA.Registros.SingleAsync(r => r.Id == doA.Id);
        comoA.Entry(registro).Property(r => r.TenantId).CurrentValue = _tenantB;

        await Assert.ThrowsAsync<ViolacaoDeIsolamentoException>(() => comoA.SaveChangesAsync());
    }

    [Fact]
    public async Task Update_do_proprio_tenant_continua_funcionando()
    {
        var doA = await Gravar(_tenantA, new RegistroDoTenant("do A"));

        await using (var comoA = Contexto(_tenantA))
        {
            var registro = await comoA.Registros.SingleAsync(r => r.Id == doA.Id);
            registro.Descrever("alterado pelo próprio A");
            await comoA.SaveChangesAsync();
        }

        Assert.Equal("alterado pelo próprio A", await Sql.Escalar(_banco, $"SELECT Descricao FROM RegistrosDoTenant WHERE Id = '{doA.Id}'"));
    }

    private ContextoDeTeste Contexto(Guid? tenant) =>
        new(new DbContextOptionsBuilder<ContextoDeTeste>()
                .ConfigurarPersistencia(_banco, TimeProvider.System)
                .UseLoggerFactory(LogsDeTeste.Fabrica)
                .Options,
            new TenantFixo(tenant));

    private async Task<RegistroDoTenant> Gravar(Guid? tenant, RegistroDoTenant registro)
    {
        await using var contexto = Contexto(tenant);
        contexto.Add(registro);
        await contexto.SaveChangesAsync();
        return registro;
    }
}
