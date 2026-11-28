using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SaasEstetica.Infrastructure;
using SaasEstetica.IntegrationTests.Infraestrutura;

namespace SaasEstetica.IntegrationTests.Persistencia;

[Collection(ColecaoSqlServer.Nome)]
public class ConvencoesDeGravacaoTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private static readonly DateTimeOffset Agora = new(2026, 11, 27, 18, 30, 0, TimeSpan.Zero);

    private readonly RelogioFixo _relogio = new(Agora);
    private readonly string _banco = sqlServer.NovoBanco();

    public async Task InitializeAsync()
    {
        await using var contexto = NovoContexto();
        await contexto.Database.EnsureCreatedAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Insert_preenche_CriadoEm_em_utc_e_deixa_AtualizadoEm_vazio()
    {
        var entidade = await Gravar(new EntidadeDeTeste("Limpeza de pele"));

        var gravada = await Ler(entidade.Id);

        Assert.Equal(Agora, gravada.CriadoEm);
        Assert.Equal(TimeSpan.Zero, gravada.CriadoEm.Offset);
        Assert.Null(gravada.AtualizadoEm);
    }

    [Fact]
    public async Task Update_preenche_AtualizadoEm_e_mantem_CriadoEm()
    {
        var entidade = await Gravar(new EntidadeDeTeste("Limpeza de pele"));
        _relogio.Avancar(TimeSpan.FromHours(2));

        await using (var contexto = NovoContexto())
        {
            var gravada = await contexto.Entidades.SingleAsync(e => e.Id == entidade.Id);
            gravada.Renomear("Limpeza de pele profunda");
            await contexto.SaveChangesAsync();
        }

        var atualizada = await Ler(entidade.Id);
        Assert.Equal(Agora, atualizada.CriadoEm);
        Assert.Equal(Agora.AddHours(2), atualizada.AtualizadoEm);
    }

    [Fact]
    public async Task Data_com_fuso_e_gravada_em_utc()
    {
        var entidade = await Gravar(new EntidadeDeTeste("Drenagem")
        {
            AgendadoPara = new DateTimeOffset(2026, 12, 1, 14, 0, 0, TimeSpan.FromHours(-3)),
        });

        // Lê direto do banco, sem o EF, para ver o offset que ficou na coluna.
        var gravado = (DateTimeOffset)(await Escalar("SELECT AgendadoPara FROM EntidadesDeTeste WHERE Id = @id", entidade.Id))!;

        Assert.Equal(TimeSpan.Zero, gravado.Offset);
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 17, 0, 0, TimeSpan.Zero), gravado);
    }

    [Fact]
    public async Task O_id_gerado_na_aplicacao_e_o_que_vai_para_o_banco()
    {
        var entidade = new EntidadeDeTeste("Massagem");
        var idCriado = entidade.Id;

        await Gravar(entidade);

        Assert.Equal(idCriado, entidade.Id);
        Assert.Equal(1, await Escalar("SELECT COUNT(*) FROM EntidadesDeTeste WHERE Id = @id", idCriado));
    }

    private ContextoDeTeste NovoContexto() =>
        new(new DbContextOptionsBuilder<ContextoDeTeste>().ConfigurarPersistencia(_banco, _relogio).Options, new TenantFixo());

    private async Task<EntidadeDeTeste> Gravar(EntidadeDeTeste entidade)
    {
        await using var contexto = NovoContexto();
        contexto.Add(entidade);
        await contexto.SaveChangesAsync();
        return entidade;
    }

    private async Task<EntidadeDeTeste> Ler(Guid id)
    {
        await using var contexto = NovoContexto();
        return await contexto.Entidades.SingleAsync(e => e.Id == id);
    }

    private async Task<object?> Escalar(string sql, Guid id)
    {
        await using var conexao = new SqlConnection(_banco);
        await conexao.OpenAsync();
        await using var comando = new SqlCommand(sql, conexao);
        comando.Parameters.AddWithValue("@id", id);
        return await comando.ExecuteScalarAsync();
    }
}
