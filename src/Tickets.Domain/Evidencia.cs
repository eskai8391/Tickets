namespace Tickets.Domain;

/// <summary>
/// Metadatos de un archivo adjunto. El archivo vive fuera de la base de datos (disco o blob);
/// aquí se guarda la clave para encontrarlo y el hash para verificar que no cambió.
/// </summary>
public class Evidencia
{
    private Evidencia() { } // EF Core

    internal Evidencia(string nombreOriginal, string claveAlmacen, string contentType,
                       long tamanoBytes, string sha256, int subidaPorId, DateTimeOffset subidaEn)
    {
        NombreOriginal = nombreOriginal;
        ClaveAlmacen = claveAlmacen;
        ContentType = contentType;
        TamanoBytes = tamanoBytes;
        Sha256 = sha256;
        SubidaPorId = subidaPorId;
        SubidaEn = subidaEn;
    }

    public int Id { get; private set; }
    public int TicketId { get; private set; }
    public string NombreOriginal { get; private set; } = "";
    public string ClaveAlmacen { get; private set; } = "";
    public string ContentType { get; private set; } = "";
    public long TamanoBytes { get; private set; }
    public string Sha256 { get; private set; } = "";
    public int SubidaPorId { get; private set; }
    public Usuario? SubidaPor { get; private set; }
    public DateTimeOffset SubidaEn { get; private set; }
}
