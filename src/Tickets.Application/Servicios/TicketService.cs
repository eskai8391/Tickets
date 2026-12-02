using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Tickets.Application.Abstracciones;
using Tickets.Application.Evidencias;
using Tickets.Domain;

namespace Tickets.Application.Servicios;

/// <summary>
/// Casos de uso de tickets. Cada método:
///   1. carga lo que necesita con los repositorios,
///   2. le pide al dominio que haga el cambio (el dominio valida reglas),
///   3. guarda con la unidad de trabajo.
/// Aquí no hay SQL ni HTTP.
/// </summary>
public class TicketService(
    ITicketRepository tickets,
    IUsuarioRepository usuarios,
    IAreaRepository areas,
    IAlmacenEvidencias almacen,
    IUnitOfWork unidad,
    ValidadorEvidencias validador,
    TimeProvider reloj,
    IOptions<TicketsOptions> opcionesTickets,
    IOptions<EvidenciasOptions> opcionesEvidencias)
{
    private DateTimeOffset Ahora => reloj.GetUtcNow();
    private TimeSpan Caducidad => opcionesTickets.Value.Caducidad;

    public async Task<IReadOnlyList<TicketResumenDto>> ListarAsync(int usuarioId, EstadoTicket? estado,
                                                                  bool soloVencidos, CancellationToken ct = default)
    {
        var u = await UsuarioAsync(usuarioId, ct);

        // Cada rol ve solo lo que le corresponde
        var filtro = u.Rol switch
        {
            Rol.Revisor => new FiltroTickets(estado, SoloVencidos: soloVencidos),
            Rol.Ejecutor => new FiltroTickets(estado, AreaId: u.AreaId, SoloVencidos: soloVencidos),
            _ => new FiltroTickets(estado, CreadorId: u.Id, SoloVencidos: soloVencidos)
        };
        return await tickets.ListarAsync(filtro, Ahora, ct);
    }

    public async Task<(Ticket Ticket, Usuario Usuario)> ObtenerDetalleAsync(int ticketId, int usuarioId,
                                                                            CancellationToken ct = default)
    {
        var u = await UsuarioAsync(usuarioId, ct);
        var t = await TicketVisibleAsync(ticketId, u, ct);
        return (t, u);
    }

    public async Task<int> CrearAsync(int usuarioId, string titulo, string descripcion,
                                      IReadOnlyList<ArchivoSubido> archivos, CancellationToken ct = default)
    {
        var u = await UsuarioAsync(usuarioId, ct);
        var ticket = Ticket.Crear(titulo, descripcion, u, Ahora, Caducidad);

        // Se guardan primero los archivos; si algo falla después, se borran (no quedan huérfanos)
        var claves = new List<string>();
        try
        {
            foreach (var archivo in archivos)
                claves.Add(await AdjuntarAsync(ticket, u, archivo, ct));

            tickets.Agregar(ticket);
            await unidad.GuardarAsync(ct);
            return ticket.Id;
        }
        catch
        {
            claves.ForEach(almacen.Eliminar);
            throw;
        }
    }

    public async Task AsignarAreaAsync(int ticketId, int usuarioId, int areaId, string? comentario,
                                       CancellationToken ct = default)
    {
        var u = await UsuarioAsync(usuarioId, ct);
        var t = await TicketVisibleAsync(ticketId, u, ct);
        var area = await areas.ObtenerAsync(areaId, ct) ?? throw new ReglaNegocioException("El área no existe.");

        t.AsignarArea(area, u, comentario, Ahora);
        await unidad.GuardarAsync(ct);
    }

    public async Task TomarAsync(int ticketId, int usuarioId, CancellationToken ct = default)
    {
        var u = await UsuarioAsync(usuarioId, ct);
        var t = await TicketVisibleAsync(ticketId, u, ct);

        t.Tomar(u, Ahora);
        await unidad.GuardarAsync(ct);
    }

    public async Task CerrarAsync(int ticketId, int usuarioId, string resolucion, CancellationToken ct = default)
    {
        var u = await UsuarioAsync(usuarioId, ct);
        var t = await TicketVisibleAsync(ticketId, u, ct);

        t.Cerrar(u, resolucion, Ahora);
        await unidad.GuardarAsync(ct);
    }

    public async Task ReabrirAsync(int ticketId, int usuarioId, string motivo, CancellationToken ct = default)
    {
        var u = await UsuarioAsync(usuarioId, ct);
        var t = await TicketVisibleAsync(ticketId, u, ct);

        t.Reabrir(u, motivo, Ahora, Caducidad);
        await unidad.GuardarAsync(ct);
    }

    public async Task AgregarEvidenciasAsync(int ticketId, int usuarioId, IReadOnlyList<ArchivoSubido> archivos,
                                             CancellationToken ct = default)
    {
        if (archivos.Count == 0)
            throw new ReglaNegocioException("Selecciona al menos un archivo.");

        var u = await UsuarioAsync(usuarioId, ct);
        var t = await TicketVisibleAsync(ticketId, u, ct);

        var claves = new List<string>();
        try
        {
            foreach (var archivo in archivos)
                claves.Add(await AdjuntarAsync(t, u, archivo, ct));
            await unidad.GuardarAsync(ct);
        }
        catch
        {
            claves.ForEach(almacen.Eliminar);
            throw;
        }
    }

    public async Task<ArchivoDescarga> DescargarEvidenciaAsync(int ticketId, int evidenciaId, int usuarioId,
                                                               CancellationToken ct = default)
    {
        var u = await UsuarioAsync(usuarioId, ct);
        var t = await TicketVisibleAsync(ticketId, u, ct);
        var e = t.Evidencias.FirstOrDefault(x => x.Id == evidenciaId)
                ?? throw new NoEncontradoException("La evidencia no existe.");

        return new ArchivoDescarga(almacen.Abrir(e.ClaveAlmacen), e.ContentType, e.NombreOriginal);
    }

    // ───────────────────────── Auxiliares ─────────────────────────

    private async Task<string> AdjuntarAsync(Ticket t, Usuario u, ArchivoSubido archivo, CancellationToken ct)
    {
        if (t.Evidencias.Count >= opcionesEvidencias.Value.MaximoPorTicket)
            throw new ReglaNegocioException($"El ticket ya tiene el máximo de {opcionesEvidencias.Value.MaximoPorTicket} evidencias.");
        if (!t.PuedeAgregarEvidencia(u))
            throw new ReglaNegocioException("No puedes agregar evidencias a este ticket.");

        var (extension, contentType) = validador.Validar(archivo);

        string sha256;
        await using (var s = archivo.Abrir())
            sha256 = Convert.ToHexString(await SHA256.HashDataAsync(s, ct));

        string clave;
        await using (var s = archivo.Abrir())
            clave = await almacen.GuardarAsync(s, extension, ct);

        t.AgregarEvidencia(u, Path.GetFileName(archivo.Nombre), clave, contentType, archivo.Longitud, sha256, Ahora);
        return clave;
    }

    private async Task<Usuario> UsuarioAsync(int id, CancellationToken ct)
    {
        var u = await usuarios.ObtenerAsync(id, ct);
        if (u is null || !u.Activo)
            throw new ReglaNegocioException("Tu usuario no está activo en el sistema.");
        return u;
    }

    private async Task<Ticket> TicketVisibleAsync(int id, Usuario u, CancellationToken ct)
    {
        var t = await tickets.ObtenerAsync(id, ct);
        // Mismo error si no existe o si no lo puede ver: no se revela que existe
        if (t is null || !t.EsVisiblePara(u))
            throw new NoEncontradoException($"El ticket {id} no existe.");
        return t;
    }
}
