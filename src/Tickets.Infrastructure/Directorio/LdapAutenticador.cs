using System.DirectoryServices.Protocols;
using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tickets.Application;
using Tickets.Application.Abstracciones;

namespace Tickets.Infrastructure.Directorio;

/// <summary>
/// Valida credenciales haciendo un "bind" con el usuario y contraseña que escribió la persona.
/// System.DirectoryServices.Protocols funciona en Windows, Linux y macOS (a diferencia de System.DirectoryServices).
/// </summary>
internal class LdapAutenticador(IOptions<LdapOptions> opciones, ILogger<LdapAutenticador> log) : IDirectorioAutenticador
{
    private const int CredencialesInvalidas = 49;

    public Task<DatosDirectorio?> ValidarAsync(string login, string password, CancellationToken ct = default) =>
        Task.Run(() => Validar(login, password), ct);

    private DatosDirectorio? Validar(string login, string password)
    {
        // ¡Importante! Un bind con contraseña vacía es un bind ANÓNIMO y muchos servidores lo aceptan.
        if (string.IsNullOrEmpty(password))
            return null;

        var o = opciones.Value;
        using var conexion = new LdapConnection(new LdapDirectoryIdentifier(o.Servidor, o.Puerto))
        {
            AuthType = AuthType.Basic,
            Timeout = TimeSpan.FromSeconds(o.TimeoutSegundos)
        };
        conexion.SessionOptions.ProtocolVersion = 3;
        conexion.SessionOptions.SecureSocketLayer = o.UsarSsl;

        try
        {
            if (o.UsarStartTls)
                conexion.SessionOptions.StartTransportLayerSecurity(null);

            conexion.Bind(new NetworkCredential(string.Format(o.FormatoBind, login), password));
        }
        catch (LdapException ex) when (ex.ErrorCode == CredencialesInvalidas)
        {
            log.LogInformation("Credenciales inválidas para {Login}", login);
            return null;
        }

        // Ya autenticado: leer nombre y correo con la misma conexión
        var filtro = $"({o.AtributoLogin}={Escapar(login)})";
        var respuesta = (SearchResponse)conexion.SendRequest(
            new SearchRequest(o.BaseBusqueda, filtro, SearchScope.Subtree, "displayName", "mail"));

        var entrada = respuesta.Entries.Cast<SearchResultEntry>().FirstOrDefault();
        return new DatosDirectorio(
            login,
            Atributo(entrada, "displayName") ?? login,
            Atributo(entrada, "mail"));
    }

    private static string? Atributo(SearchResultEntry? entrada, string nombre) =>
        entrada?.Attributes[nombre]?.GetValues(typeof(string)).Cast<string>().FirstOrDefault();

    /// <summary>Escapa caracteres especiales de filtros LDAP (RFC 4515) para evitar "LDAP injection".</summary>
    internal static string Escapar(string valor)
    {
        var sb = new StringBuilder(valor.Length);
        foreach (var c in valor)
            sb.Append(c switch
            {
                '\\' => @"\5c",
                '*' => @"\2a",
                '(' => @"\28",
                ')' => @"\29",
                '\0' => @"\00",
                _ => c.ToString()
            });
        return sb.ToString();
    }
}

/// <summary>Para desarrollar sin LDAP. Acepta cualquier contraseña no vacía de los usuarios de prueba.</summary>
internal class DirectorioFalso : IDirectorioAutenticador
{
    public static readonly string[] UsuariosPrueba = ["creador1", "revisor1", "ejecutor1", "ejecutor2"];

    public Task<DatosDirectorio?> ValidarAsync(string login, string password, CancellationToken ct = default) =>
        Task.FromResult(
            UsuariosPrueba.Contains(login) && !string.IsNullOrEmpty(password)
                ? new DatosDirectorio(login, $"Usuario {login}", $"{login}@ejemplo.local")
                : null);
}
