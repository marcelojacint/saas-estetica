using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SaasEstetica.Domain;

namespace SaasEstetica.Infrastructure.Persistencia.Interceptadores;

/// <summary>Preenche CriadoEm na inclusão e AtualizadoEm na alteração, com a hora UTC do relógio.</summary>
public sealed class AuditoriaInterceptor(TimeProvider relogio) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Preencher(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Preencher(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void Preencher(DbContext? contexto)
    {
        if (contexto is null)
            return;

        var agora = relogio.GetUtcNow();
        foreach (var entrada in contexto.ChangeTracker.Entries<Entidade>())
        {
            switch (entrada.State)
            {
                case EntityState.Added:
                    entrada.Property(e => e.CriadoEm).CurrentValue = agora;
                    entrada.Property(e => e.AtualizadoEm).CurrentValue = null;
                    break;

                case EntityState.Modified:
                    entrada.Property(e => e.CriadoEm).IsModified = false;
                    entrada.Property(e => e.AtualizadoEm).CurrentValue = agora;
                    break;
            }
        }
    }
}
