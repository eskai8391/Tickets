using Tickets.Domain;

namespace Tickets.Tests;

/// <summary>Crea objetos de prueba. Los Id tienen "private set", así que se asignan por reflexión.</summary>
internal static class Fabrica
{
    public static readonly DateTimeOffset Inicio = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    public static readonly TimeSpan Caducidad = TimeSpan.FromHours(24);

    public static Area Sistemas = ConId(new Area("Sistemas"), 1);
    public static Area Mantenimiento = ConId(new Area("Mantenimiento"), 2);

    public static Usuario Creador(int id = 10) => ConId(new Usuario($"creador{id}", "Creador", null, Rol.Creador), id);
    public static Usuario Revisor(int id = 20) => ConId(new Usuario($"revisor{id}", "Revisor", null, Rol.Revisor), id);
    public static Usuario Ejecutor(int id = 30, int areaId = 1) =>
        ConId(new Usuario($"ejecutor{id}", "Ejecutor", null, Rol.Ejecutor, areaId), id);

    public static Ticket TicketNuevo(Usuario? creador = null) =>
        Ticket.Crear("No enciende la impresora", "Piso 2, junto a recepción", creador ?? Creador(), Inicio, Caducidad);

    public static T ConId<T>(T entidad, int id)
    {
        typeof(T).GetProperty("Id")!.SetValue(entidad, id);
        return entidad;
    }
}
