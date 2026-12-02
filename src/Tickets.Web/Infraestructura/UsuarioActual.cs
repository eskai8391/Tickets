using System.Security.Claims;

namespace Tickets.Web.Infraestructura;

public static class UsuarioActual
{
    /// <summary>Id de la tabla Usuarios, guardado como claim al iniciar sesión.</summary>
    public static int Id(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? throw new InvalidOperationException("Sesión sin identificador de usuario."));
}
