using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Logging;
using SaasEstetica.Application.Tenancy;
using SaasEstetica.Domain;

namespace SaasEstetica.Infrastructure.Persistencia.Interceptadores;

/// <summary>
/// Segunda barreira de isolamento (docs/arquitetura.md, seção 3.3). Na gravação de uma entidade
/// <see cref="ITenantOwned"/>: preenche o TenantId na inclusão e recusa gravar sem tenant, em outro
/// tenant ou trocando o TenantId. Cada recusa vai para o log de segurança e vira exceção.
/// </summary>
public sealed partial class TenantInterceptor : SaveChangesInterceptor
{
    /// <summary>Categoria dos logs de segurança, para filtrar e alertar.</summary>
    public const string CategoriaDoLog = "SaasEstetica.Seguranca";

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Conferir(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Conferir(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private static void Conferir(DbContext? contexto)
    {
        if (contexto is not SaasEsteticaDbContext banco)
            return;

        var gravacoes = banco.ChangeTracker.Entries<ITenantOwned>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        foreach (var entrada in gravacoes)
        {
            var tenantId = entrada.Property(e => e.TenantId);

            if (banco.TenantIdAtual is not { } atual)
                throw Violacao(banco, entrada, null, "gravação sem tenant");

            if (entrada.State == EntityState.Added)
            {
                if (tenantId.CurrentValue == Guid.Empty)
                    tenantId.CurrentValue = atual;
                else if (tenantId.CurrentValue != atual)
                    throw Violacao(banco, entrada, atual, "inclusão em outro tenant");
            }
            else if (tenantId.OriginalValue != atual)
            {
                throw Violacao(banco, entrada, atual, "alteração ou exclusão em outro tenant");
            }
            else if (tenantId.CurrentValue != tenantId.OriginalValue)
            {
                throw Violacao(banco, entrada, atual, "troca de TenantId");
            }
        }
    }

    private static ViolacaoDeIsolamentoException Violacao(DbContext contexto, EntityEntry<ITenantOwned> entrada, Guid? tenantAtual, string motivo)
    {
        // Só ids e o tipo da entidade: nada de dado pessoal no log (AGENTS.md, regra 6).
        var log = contexto.GetService<ILoggerFactory>().CreateLogger(CategoriaDoLog);
        var entidadeId = (entrada.Entity as Entidade)?.Id;
        RegistrarViolacao(log, motivo, entrada.Metadata.ClrType.Name, entidadeId, tenantAtual, entrada.Property(e => e.TenantId).OriginalValue);
        return new ViolacaoDeIsolamentoException($"Violação de isolamento de tenant: {motivo}.");
    }

    [LoggerMessage(EventId = 1001, Level = LogLevel.Error,
        Message = "Violação de isolamento de tenant: {Motivo}. Entidade {Entidade} {EntidadeId}; tenant atual {TenantAtual}; tenant do registro {TenantDoRegistro}")]
    private static partial void RegistrarViolacao(ILogger log, string motivo, string entidade, Guid? entidadeId, Guid? tenantAtual, Guid tenantDoRegistro);
}
