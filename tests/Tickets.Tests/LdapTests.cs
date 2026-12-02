using Tickets.Application.Servicios;
using Tickets.Infrastructure.Directorio;

namespace Tickets.Tests;

public class LdapTests
{
    [Theory]
    [InlineData("jperez", "jperez")]
    [InlineData("*)(uid=*", @"\2a\29\28uid=\2a")]
    public void Escapa_caracteres_especiales_del_filtro(string entrada, string esperado) =>
        Assert.Equal(esperado, LdapAutenticador.Escapar(entrada));

    [Theory]
    [InlineData(@"EMPRESA\JPerez", "jperez")]
    [InlineData("jperez@empresa.local", "jperez")]
    [InlineData("  JPerez ", "jperez")]
    public void Normaliza_el_login(string entrada, string esperado) =>
        Assert.Equal(esperado, AutenticacionService.Normalizar(entrada));
}
