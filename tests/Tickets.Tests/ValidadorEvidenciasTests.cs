using Microsoft.Extensions.Options;
using Tickets.Application;
using Tickets.Application.Evidencias;
using Tickets.Domain;

namespace Tickets.Tests;

public class ValidadorEvidenciasTests
{
    private readonly ValidadorEvidencias _validador = new(Options.Create(new EvidenciasOptions { TamanoMaximoBytes = 1024 }));

    private static ArchivoSubido Archivo(string nombre, byte[] contenido) =>
        new(nombre, contenido.Length, () => new MemoryStream(contenido));

    [Fact]
    public void Acepta_un_pdf_real_y_decide_el_content_type()
    {
        var (ext, tipo) = _validador.Validar(Archivo("Reporte.PDF", "%PDF-1.7 ..."u8.ToArray()));

        Assert.Equal(".pdf", ext);
        Assert.Equal("application/pdf", tipo);
    }

    [Fact]
    public void Rechaza_un_ejecutable_renombrado_a_pdf()
    {
        var exe = new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03 }; // "MZ" = ejecutable de Windows
        Assert.Throws<ReglaNegocioException>(() => _validador.Validar(Archivo("factura.pdf", exe)));
    }

    [Theory]
    [InlineData("script.exe")]
    [InlineData("pagina.html")]
    [InlineData("sin-extension")]
    public void Rechaza_extensiones_fuera_de_la_lista(string nombre)
    {
        Assert.Throws<ReglaNegocioException>(() => _validador.Validar(Archivo(nombre, "hola"u8.ToArray())));
    }

    [Fact]
    public void Rechaza_vacios_y_demasiado_grandes()
    {
        Assert.Throws<ReglaNegocioException>(() => _validador.Validar(Archivo("a.txt", [])));
        Assert.Throws<ReglaNegocioException>(() => _validador.Validar(Archivo("a.txt", new byte[2048])));
    }
}
