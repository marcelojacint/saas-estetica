using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace SaasEstetica.Infrastructure.Persistencia.Interceptadores;

/// <summary>
/// Converte para UTC toda data com fuso antes de gravar (AGENTS.md, regra 4). O instante não muda,
/// só o offset guardado na coluna datetimeoffset.
/// </summary>
public sealed class DatasEmUtcInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Normalizar(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Normalizar(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private static void Normalizar(DbContext? contexto)
    {
        if (contexto is null)
            return;

        var datasComFuso = contexto.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified)
            .SelectMany(e => e.Properties)
            .Where(p => p.CurrentValue is DateTimeOffset data && data.Offset != TimeSpan.Zero);

        foreach (var propriedade in datasComFuso.ToList())
            propriedade.CurrentValue = ((DateTimeOffset)propriedade.CurrentValue!).ToUniversalTime();
    }
}
