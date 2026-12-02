using Microsoft.EntityFrameworkCore;
using Tickets.Application;
using Tickets.Application.Abstracciones;
using Tickets.Domain;
using Tickets.Infrastructure.Datos;

namespace Tickets.Infrastructure.Repositorios;

internal class TicketRepository(TicketsDbContext db) : ITicketRepository
{
    public Task<Ticket?> ObtenerAsync(int id, CancellationToken ct = default) =>
        db.Tickets
          .Include(t => t.Creador)
          .Include(t => t.Area)
          .Include(t => t.Ejecutor)
          .Include(t => t.Movimientos).ThenInclude(m => m.Usuario)
          .Include(t => t.Movimientos).ThenInclude(m => m.Area)
          .Include(t => t.Evidencias).ThenInclude(e => e.SubidaPor)
          .AsSplitQuery()   // evita el "producto cartesiano" de varios Include de colecciones
          .FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IReadOnlyList<TicketResumenDto>> ListarAsync(FiltroTickets f, DateTimeOffset ahora,
                                                                  CancellationToken ct = default)
    {
        // IQueryable: cada Where se agrega al SQL; nada se ejecuta hasta ToListAsync
        var q = db.Tickets.AsNoTracking();
        if (f.Estado is not null) q = q.Where(t => t.Estado == f.Estado);
        if (f.CreadorId is not null) q = q.Where(t => t.CreadorId == f.CreadorId);
        if (f.AreaId is not null) q = q.Where(t => t.AreaId == f.AreaId);
        if (f.SoloVencidos) q = q.Where(t => t.Estado != EstadoTicket.Cerrado && t.VenceEn < ahora);

        return await q
            .OrderBy(t => t.Estado == EstadoTicket.Cerrado).ThenBy(t => t.VenceEn)
            .Select(t => new TicketResumenDto(
                t.Id, t.Titulo, t.Estado,
                t.Area != null ? t.Area.Nombre : null,
                t.Creador!.Nombre,
                t.Ejecutor != null ? t.Ejecutor.Nombre : null,
                t.CreadoEn, t.VenceEn,
                t.Estado != EstadoTicket.Cerrado && t.VenceEn < ahora,
                t.Reaperturas))
            .Take(500)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Ticket>> PorVencerAsync(DateTimeOffset ahora, int maximo, CancellationToken ct = default) =>
        await db.Tickets
            .Where(t => t.Estado != EstadoTicket.Cerrado && t.VencidoEn == null && t.VenceEn < ahora)
            .OrderBy(t => t.VenceEn)
            .Take(maximo)
            .ToListAsync(ct);

    public void Agregar(Ticket ticket) => db.Tickets.Add(ticket);
}
