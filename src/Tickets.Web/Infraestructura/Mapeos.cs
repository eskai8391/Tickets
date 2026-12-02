using Tickets.Application;
using Tickets.Domain;

namespace Tickets.Web.Infraestructura;

public static class Mapeos
{
    public static IReadOnlyList<ArchivoSubido> ComoArchivos(this IEnumerable<IFormFile>? archivos) =>
        (archivos ?? []).Where(f => f.Length > 0)
                        .Select(f => new ArchivoSubido(f.FileName, f.Length, f.OpenReadStream))
                        .ToList();

    public static string Texto(this EstadoTicket e) => e switch
    {
        EstadoTicket.EnProgreso => "En progreso",
        _ => e.ToString()
    };

    public static string Color(this EstadoTicket e) => e switch
    {
        EstadoTicket.Abierto => "secondary",
        EstadoTicket.Asignado => "info",
        EstadoTicket.EnProgreso => "primary",
        _ => "success"
    };

    public static string Texto(this TipoMovimiento t) => t switch
    {
        TipoMovimiento.AsignadoArea => "Asignado a área",
        TipoMovimiento.EvidenciaAgregada => "Evidencia agregada",
        _ => t.ToString()
    };

    public static string Local(this DateTimeOffset fecha) => fecha.ToLocalTime().ToString("yyyy-MM-dd HH:mm");

    public static string Tamano(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:0.#} KB",
        _ => $"{bytes / 1024.0 / 1024.0:0.#} MB"
    };
}
