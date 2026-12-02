namespace Tickets.Domain;

/// <summary>
/// Una entrada de la traza (bitácora) del ticket. Es inmutable: solo se agregan, nunca se editan ni borran.
/// Así, al reabrir un ticket queda registrado quién, cuándo, por qué y en qué estado estaba.
/// </summary>
public class MovimientoTicket
{
    private MovimientoTicket() { } // EF Core

    internal MovimientoTicket(TipoMovimiento tipo, EstadoTicket? estadoAnterior, EstadoTicket estadoNuevo,
                              int? usuarioId, int? areaId, DateTimeOffset fecha, string? comentario)
    {
        Tipo = tipo;
        EstadoAnterior = estadoAnterior;
        EstadoNuevo = estadoNuevo;
        UsuarioId = usuarioId;
        AreaId = areaId;
        Fecha = fecha;
        Comentario = comentario;
    }

    public long Id { get; private set; }
    public int TicketId { get; private set; }
    public TipoMovimiento Tipo { get; private set; }
    public EstadoTicket? EstadoAnterior { get; private set; }
    public EstadoTicket EstadoNuevo { get; private set; }

    /// <summary>null = lo hizo el sistema (por ejemplo, al marcar un ticket como vencido).</summary>
    public int? UsuarioId { get; private set; }
    public Usuario? Usuario { get; private set; }

    /// <summary>Área que tenía el ticket en ese momento.</summary>
    public int? AreaId { get; private set; }
    public Area? Area { get; private set; }

    public DateTimeOffset Fecha { get; private set; }

    /// <summary>Motivo de reapertura, resolución al cerrar, comentario al asignar, nombre de la evidencia…</summary>
    public string? Comentario { get; private set; }
}
