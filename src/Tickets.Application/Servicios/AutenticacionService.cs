using System.Text.RegularExpressions;
using Tickets.Application.Abstracciones;
using Tickets.Domain;

namespace Tickets.Application.Servicios;

/// <summary>
/// LDAP solo responde "¿la contraseña es correcta?". El rol y el área se guardan en la tabla Usuarios.
/// La primera vez que alguien entra se registra como Creador; un administrador le cambia el rol después.
/// </summary>
public partial class AutenticacionService(IDirectorioAutenticador directorio, IUsuarioRepository usuarios, IUnitOfWork unidad)
{
    [GeneratedRegex(@"^[a-z0-9._-]{1,64}$")]
    private static partial Regex LoginValido();

    public async Task<Usuario?> IniciarSesionAsync(string login, string password, CancellationToken ct = default)
    {
        login = Normalizar(login);
        if (!LoginValido().IsMatch(login) || string.IsNullOrEmpty(password))
            return null;

        var datos = await directorio.ValidarAsync(login, password, ct);
        if (datos is null)
            return null;

        var usuario = await usuarios.ObtenerPorLoginAsync(login, ct);
        if (usuario is null)
        {
            usuario = new Usuario(login, datos.Nombre, datos.Email, Rol.Creador);
            usuarios.Agregar(usuario);
        }
        else
        {
            usuario.ActualizarDatosDirectorio(datos.Nombre, datos.Email);
        }

        if (!usuario.Activo)
            return null;

        await unidad.GuardarAsync(ct);
        return usuario;
    }

    /// <summary>"EMPRESA\JPerez" o "jperez@empresa.local" → "jperez"</summary>
    public static string Normalizar(string? login)
    {
        login = (login ?? "").Trim().ToLowerInvariant();
        var barra = login.LastIndexOf('\\');
        if (barra >= 0) login = login[(barra + 1)..];
        var arroba = login.IndexOf('@');
        if (arroba >= 0) login = login[..arroba];
        return login;
    }
}
