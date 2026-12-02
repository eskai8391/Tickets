using Microsoft.EntityFrameworkCore;
using Tickets.Application.Abstracciones;
using Tickets.Domain;
using Tickets.Infrastructure.Datos;

namespace Tickets.Infrastructure.Repositorios;

internal class UsuarioRepository(TicketsDbContext db) : IUsuarioRepository
{
    public Task<Usuario?> ObtenerAsync(int id, CancellationToken ct = default) =>
        db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<Usuario?> ObtenerPorLoginAsync(string login, CancellationToken ct = default) =>
        db.Usuarios.FirstOrDefaultAsync(u => u.Login == login, ct);

    public void Agregar(Usuario usuario) => db.Usuarios.Add(usuario);
}

internal class AreaRepository(TicketsDbContext db) : IAreaRepository
{
    public Task<Area?> ObtenerAsync(int id, CancellationToken ct = default) =>
        db.Areas.FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<IReadOnlyList<Area>> ListarActivasAsync(CancellationToken ct = default) =>
        await db.Areas.AsNoTracking().Where(a => a.Activa).OrderBy(a => a.Nombre).ToListAsync(ct);
}
