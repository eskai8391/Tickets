using Microsoft.EntityFrameworkCore;
using Tickets.Domain;

namespace Tickets.Infrastructure.Datos;

/// <summary>Usuarios de prueba para Development. Las áreas vienen en la migración (HasData).</summary>
public static class SemillaDesarrollo
{
    public static async Task EjecutarAsync(TicketsDbContext db, CancellationToken ct = default)
    {
        await db.Database.MigrateAsync(ct);

        if (await db.Usuarios.AnyAsync(ct))
            return;

        db.Usuarios.AddRange(
            new Usuario("creador1", "Usuario creador1", "creador1@ejemplo.local", Rol.Creador),
            new Usuario("revisor1", "Usuario revisor1", "revisor1@ejemplo.local", Rol.Revisor),
            new Usuario("ejecutor1", "Usuario ejecutor1", "ejecutor1@ejemplo.local", Rol.Ejecutor, areaId: 1),
            new Usuario("ejecutor2", "Usuario ejecutor2", "ejecutor2@ejemplo.local", Rol.Ejecutor, areaId: 2));
        await db.SaveChangesAsync(ct);
    }
}
