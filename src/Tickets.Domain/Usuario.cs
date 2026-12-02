namespace Tickets.Domain;

/// <summary>
/// Usuario local. La contraseña NO se guarda: se valida contra LDAP.
/// Aquí solo viven el rol y el área, que son datos propios de esta aplicación.
/// </summary>
public class Usuario
{
    private Usuario() { } // EF Core

    public Usuario(string login, string nombre, string? email, Rol rol, int? areaId = null)
    {
        if (string.IsNullOrWhiteSpace(login))
            throw new ReglaNegocioException("El login es obligatorio.");
        if (rol == Rol.Ejecutor && areaId is null)
            throw new ReglaNegocioException("Un ejecutor debe pertenecer a un área.");

        Login = login.Trim().ToLowerInvariant();
        Nombre = nombre;
        Email = email;
        Rol = rol;
        AreaId = areaId;
        Activo = true;
    }

    public int Id { get; private set; }
    public string Login { get; private set; } = "";
    public string Nombre { get; private set; } = "";
    public string? Email { get; private set; }
    public Rol Rol { get; private set; }
    public int? AreaId { get; private set; }
    public Area? Area { get; private set; }
    public bool Activo { get; private set; }

    /// <summary>Sincroniza los datos que vienen del directorio en cada inicio de sesión.</summary>
    public void ActualizarDatosDirectorio(string nombre, string? email)
    {
        Nombre = nombre;
        Email = email;
    }
}
