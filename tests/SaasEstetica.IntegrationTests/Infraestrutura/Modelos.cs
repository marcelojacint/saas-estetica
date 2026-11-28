using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using SaasEstetica.Infrastructure;
using SaasEstetica.Infrastructure.Persistencia;
using SaasEstetica.IntegrationTests.Isolamento;
using SaasEstetica.IntegrationTests.Persistencia;

namespace SaasEstetica.IntegrationTests.Infraestrutura;

/// <summary>Modelos do EF montados sem abrir conexão, pelo nome (que serve de dado de teoria no xUnit).</summary>
public static class Modelos
{
    public const string Aplicacao = nameof(SaasEsteticaDbContext);
    public const string DeTeste = nameof(ContextoDeTeste);
    public const string ComFalhas = nameof(ContextoComFalhas);
    public const string SemConvencao = nameof(ContextoSemConvencao);

    // O provedor precisa existir para montar o modelo, mas nenhuma conexão é aberta.
    private const string SemBanco = "Server=127.0.0.1;Database=modelo";

    private static readonly ConcurrentDictionary<string, IModel> Montados = new();

    public static IModel De(string contexto) => Montados.GetOrAdd(contexto, Montar);

    private static IModel Montar(string contexto)
    {
        using DbContext instancia = contexto switch
        {
            Aplicacao => new SaasEsteticaDbContext(Opcoes<SaasEsteticaDbContext>(), new TenantFixo()),
            DeTeste => new ContextoDeTeste(Opcoes<ContextoDeTeste>(), new TenantFixo()),
            ComFalhas => new ContextoComFalhas(Opcoes<ContextoComFalhas>(), new TenantFixo()),
            SemConvencao => new ContextoSemConvencao(Opcoes<ContextoSemConvencao>()),
            _ => throw new ArgumentOutOfRangeException(nameof(contexto), contexto, "Modelo desconhecido."),
        };
        return instancia.Model;
    }

    private static DbContextOptions<TContexto> Opcoes<TContexto>()
        where TContexto : DbContext =>
        new DbContextOptionsBuilder<TContexto>().ConfigurarPersistencia(SemBanco, TimeProvider.System).Options;
}
