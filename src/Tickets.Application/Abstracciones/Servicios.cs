namespace Tickets.Application.Abstracciones;

/// <summary>Valida usuario/contraseña contra el directorio (LDAP / Active Directory).</summary>
public interface IDirectorioAutenticador
{
    /// <returns>Los datos del usuario si las credenciales son válidas; null si no.</returns>
    Task<DatosDirectorio?> ValidarAsync(string login, string password, CancellationToken ct = default);
}

/// <summary>Dónde se guardan físicamente los archivos de evidencia (disco, carpeta compartida, blob…).</summary>
public interface IAlmacenEvidencias
{
    /// <returns>La clave con la que se podrá recuperar el archivo.</returns>
    Task<string> GuardarAsync(Stream contenido, string extension, CancellationToken ct = default);
    Stream Abrir(string clave);
    void Eliminar(string clave);
}
