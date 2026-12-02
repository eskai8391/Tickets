using Tickets.Application.Servicios;

namespace Tickets.Web.Infraestructura;

/// <summary>Cada 5 minutos marca como vencidos los tickets que pasaron su límite (deja registro en la traza).</summary>
public class VencimientosWorker(IServiceScopeFactory scopes, ILogger<VencimientosWorker> log) : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Intervalo);
        do
        {
            try
            {
                // Un BackgroundService es singleton; el DbContext es scoped → se crea un scope por vuelta
                using var scope = scopes.CreateScope();
                var marcados = await scope.ServiceProvider.GetRequiredService<VencimientoService>()
                                                          .MarcarVencidosAsync(stoppingToken);
                if (marcados > 0)
                    log.LogInformation("Tickets marcados como vencidos: {Cantidad}", marcados);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Error al marcar tickets vencidos");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
