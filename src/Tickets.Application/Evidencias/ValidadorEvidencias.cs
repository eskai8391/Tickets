using Microsoft.Extensions.Options;
using Tickets.Domain;

namespace Tickets.Application.Evidencias;

/// <summary>
/// Reglas para aceptar un archivo:
///  1. Extensión en la lista blanca.
///  2. Tamaño mayor a 0 y menor al máximo.
///  3. Los primeros bytes ("firma" o magic number) corresponden a la extensión:
///     así un .exe renombrado a .pdf se rechaza.
/// El Content-Type lo decide el servidor según la extensión; nunca se confía en el que manda el navegador.
/// </summary>
public class ValidadorEvidencias(IOptions<EvidenciasOptions> opciones)
{
    private static readonly byte[] Pdf = "%PDF"u8.ToArray();
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47];
    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] Gif = "GIF8"u8.ToArray();
    private static readonly byte[] Zip = [0x50, 0x4B, 0x03, 0x04]; // docx/xlsx/pptx también son zip

    private static readonly Dictionary<string, (string ContentType, Func<byte[], bool> FirmaValida)> Tipos =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"]  = ("application/pdf", b => Empieza(b, Pdf)),
            [".png"]  = ("image/png", b => Empieza(b, Png)),
            [".jpg"]  = ("image/jpeg", b => Empieza(b, Jpg)),
            [".jpeg"] = ("image/jpeg", b => Empieza(b, Jpg)),
            [".gif"]  = ("image/gif", b => Empieza(b, Gif)),
            [".zip"]  = ("application/zip", b => Empieza(b, Zip)),
            [".docx"] = ("application/vnd.openxmlformats-officedocument.wordprocessingml.document", b => Empieza(b, Zip)),
            [".xlsx"] = ("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", b => Empieza(b, Zip)),
            [".pptx"] = ("application/vnd.openxmlformats-officedocument.presentationml.presentation", b => Empieza(b, Zip)),
            [".mp4"]  = ("video/mp4", b => b.Length >= 8 && b.AsSpan(4, 4).SequenceEqual("ftyp"u8)),
            [".txt"]  = ("text/plain", EsTexto),
            [".csv"]  = ("text/csv", EsTexto),
        };

    /// <returns>(extensión normalizada, content type)</returns>
    public (string Extension, string ContentType) Validar(ArchivoSubido archivo)
    {
        var o = opciones.Value;
        var nombre = Path.GetFileName(archivo.Nombre ?? "");
        var extension = Path.GetExtension(nombre).ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaNegocioException("El archivo no tiene nombre.");
        if (!o.ExtensionesPermitidas.Contains(extension, StringComparer.OrdinalIgnoreCase) || !Tipos.TryGetValue(extension, out var tipo))
            throw new ReglaNegocioException($"El tipo de archivo '{extension}' no está permitido.");
        if (archivo.Longitud <= 0)
            throw new ReglaNegocioException($"El archivo '{nombre}' está vacío.");
        if (archivo.Longitud > o.TamanoMaximoBytes)
            throw new ReglaNegocioException($"El archivo '{nombre}' pasa del máximo de {o.TamanoMaximoBytes / 1024 / 1024} MB.");

        var cabecera = new byte[16];
        int leidos;
        using (var s = archivo.Abrir())
            leidos = s.ReadAtLeast(cabecera, cabecera.Length, throwOnEndOfStream: false);

        if (!tipo.FirmaValida(cabecera[..leidos]))
            throw new ReglaNegocioException($"El contenido de '{nombre}' no corresponde a un archivo {extension}.");

        return (extension, tipo.ContentType);
    }

    private static bool Empieza(byte[] datos, byte[] firma) => datos.AsSpan().StartsWith(firma);

    // Texto plano: sin bytes nulos (un binario casi siempre los tiene al inicio)
    private static bool EsTexto(byte[] datos) => !datos.Contains((byte)0);
}
