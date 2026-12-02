namespace Tickets.Application;

public class TicketsOptions
{
    public const string Seccion = "Tickets";

    /// <summary>Horas que tiene un ticket para cerrarse desde que se abre (o reabre).</summary>
    public int HorasCaducidad { get; set; } = 24;

    public TimeSpan Caducidad => TimeSpan.FromHours(HorasCaducidad);
}

public class EvidenciasOptions
{
    public const string Seccion = "Evidencias";

    public long TamanoMaximoBytes { get; set; } = 10 * 1024 * 1024; // 10 MB
    public int MaximoPorTicket { get; set; } = 20;

    /// <summary>Lista blanca. Lo que no esté aquí se rechaza.</summary>
    public string[] ExtensionesPermitidas { get; set; } =
        [".pdf", ".png", ".jpg", ".jpeg", ".gif", ".txt", ".csv", ".docx", ".xlsx", ".pptx", ".zip", ".mp4"];
}
