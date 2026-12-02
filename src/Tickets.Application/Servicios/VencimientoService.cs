using Tickets.Application.Abstracciones;

namespace Tickets.Application.Servicios;

/// <summary>Marca como vencidos los tickets que pasaron su fecha límite. Lo ejecuta un proceso periódico.</summary>
public class VencimientoService(ITicketRepository tickets, IUnitOfWork unidad, TimeProvider reloj)
{
    public async Task<int> MarcarVencidosAsync(CancellationToken ct = default)
    {
        var ahora = reloj.GetUtcNow();
        var pendientes = await tickets.PorVencerAsync(ahora, maximo: 200, ct);

        var marcados = pendientes.Count(t => t.MarcarVencido(ahora));
        if (marcados > 0)
            await unidad.GuardarAsync(ct);
        return marcados;
    }
}
