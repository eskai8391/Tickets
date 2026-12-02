using Microsoft.Extensions.Options;
using Tickets.Application.Abstracciones;

namespace Tickets.Infrastructure.Almacen;

public class AlmacenOptions
{
    public const string Seccion = "Almacen";

    /// <summary>Carpeta FUERA de wwwroot: los archivos solo se descargan a través del controller (con permisos).</summary>
    public string Carpeta { get; set; } = "App_Data/evidencias";
}

/// <summary>
/// Guarda cada archivo con un nombre aleatorio (GUID): el nombre original nunca se usa como ruta,
/// así no hay riesgo de "../../" ni de sobrescribir archivos.
/// </summary>
internal class AlmacenEvidenciasDisco(IOptions<AlmacenOptions> opciones) : IAlmacenEvidencias
{
    private string Raiz => Path.GetFullPath(opciones.Value.Carpeta);

    public async Task<string> GuardarAsync(Stream contenido, string extension, CancellationToken ct = default)
    {
        // Subcarpeta por mes para no tener miles de archivos en una sola carpeta
        var clave = $"{DateTime.UtcNow:yyyy-MM}/{Guid.NewGuid():N}{extension}";
        var ruta = Ruta(clave);
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);

        await using var destino = new FileStream(ruta, FileMode.CreateNew, FileAccess.Write);
        await contenido.CopyToAsync(destino, ct);
        return clave;
    }

    public Stream Abrir(string clave) => new FileStream(Ruta(clave), FileMode.Open, FileAccess.Read, FileShare.Read);

    public void Eliminar(string clave)
    {
        var ruta = Ruta(clave);
        if (File.Exists(ruta)) File.Delete(ruta);
    }

    private string Ruta(string clave)
    {
        var ruta = Path.GetFullPath(Path.Combine(Raiz, clave));
        if (!ruta.StartsWith(Raiz + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new InvalidOperationException("Clave de almacén inválida.");
        return ruta;
    }
}
