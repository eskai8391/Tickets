using Tickets.Domain;

namespace Tickets.Application;

public record TicketResumenDto(
    int Id,
    string Titulo,
    EstadoTicket Estado,
    string? Area,
    string Creador,
    string? Ejecutor,
    DateTimeOffset CreadoEn,
    DateTimeOffset VenceEn,
    bool Vencido,
    int Reaperturas);

public record FiltroTickets(
    EstadoTicket? Estado = null,
    int? CreadorId = null,
    int? AreaId = null,
    bool SoloVencidos = false);

/// <summary>Archivo recibido desde la web, sin depender de IFormFile (ASP.NET) en esta capa.</summary>
public record ArchivoSubido(string Nombre, long Longitud, Func<Stream> Abrir);

public record ArchivoDescarga(Stream Contenido, string ContentType, string NombreOriginal);

public record DatosDirectorio(string Login, string Nombre, string? Email);
