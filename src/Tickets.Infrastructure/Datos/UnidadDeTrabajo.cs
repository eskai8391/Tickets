using Microsoft.EntityFrameworkCore;
using Tickets.Application.Abstracciones;
using Tickets.Domain;

namespace Tickets.Infrastructure.Datos;

internal class UnidadDeTrabajo(TicketsDbContext db) : IUnitOfWork
{
    public async Task GuardarAsync(CancellationToken ct = default)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ReglaNegocioException("Otra persona modificó el ticket mientras lo editabas. Recarga la página e inténtalo de nuevo.");
        }
    }
}
