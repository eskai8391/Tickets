namespace Tickets.Infrastructure.Directorio;

public class LdapOptions
{
    public const string Seccion = "Ldap";

    /// <summary>Solo en Development: no consulta LDAP, acepta a los usuarios de prueba.</summary>
    public bool UsarFalso { get; set; }

    public string Servidor { get; set; } = "";          // dc01.empresa.local
    public int Puerto { get; set; } = 636;              // 636 = LDAPS (cifrado). 389 solo con StartTls
    public bool UsarSsl { get; set; } = true;
    public bool UsarStartTls { get; set; }

    /// <summary>Cómo se arma el usuario para el bind. AD acepta UPN: "{0}@empresa.local"</summary>
    public string FormatoBind { get; set; } = "{0}@empresa.local";

    public string BaseBusqueda { get; set; } = "";      // DC=empresa,DC=local
    public string AtributoLogin { get; set; } = "sAMAccountName";
    public int TimeoutSegundos { get; set; } = 10;
}
