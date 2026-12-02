using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Tickets.Application;
using Tickets.Application.Abstracciones;
using Tickets.Application.Evidencias;
using Tickets.Application.Servicios;
using Tickets.Domain;
using Tickets.Infrastructure.Datos;
using Tickets.Infrastructure.Repositorios;

namespace Tickets.Tests;

/// <summary>
/// Prueba el servicio con los repositorios REALES sobre EF InMemory.
/// (InMemory no es SQL Server: no valida FKs ni rowversion. Para eso, pruebas de integración contra Docker.)
/// </summary>
public class TicketServiceTests : IDisposable
{
    private readonly TicketsDbContext _db;
    private readonly FakeTimeProvider _reloj = new(Fabrica.Inicio);
    private readonly AlmacenEnMemoria _almacen = new();
    private readonly TicketService _servicio;
    private readonly VencimientoService _vencimientos;
    private readonly Usuario _creador, _otroCreador, _revisor, _ejecutor;

    public TicketServiceTests()
    {
        _db = new TicketsDbContext(new DbContextOptionsBuilder<TicketsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        _db.Areas.AddRange(new Area("Sistemas"), new Area("Mantenimiento"));
        _db.SaveChanges();
        var sistemas = _db.Areas.Single(a => a.Nombre == "Sistemas");

        _creador = new Usuario("creador1", "Creador", null, Rol.Creador);
        _otroCreador = new Usuario("creador2", "Otro", null, Rol.Creador);
        _revisor = new Usuario("revisor1", "Revisor", null, Rol.Revisor);
        _ejecutor = new Usuario("ejecutor1", "Ejecutor", null, Rol.Ejecutor, sistemas.Id);
        _db.Usuarios.AddRange(_creador, _otroCreador, _revisor, _ejecutor);
        _db.SaveChanges();

        var tickets = new TicketRepository(_db);
        var unidad = new UnidadDeTrabajo(_db);
        _servicio = new TicketService(
            tickets, new UsuarioRepository(_db), new AreaRepository(_db), _almacen, unidad,
            new ValidadorEvidencias(Options.Create(new EvidenciasOptions())),
            _reloj, Options.Create(new TicketsOptions()), Options.Create(new EvidenciasOptions()));
        _vencimientos = new VencimientoService(tickets, unidad, _reloj);
    }

    private int AreaSistemas => _db.Areas.Single(a => a.Nombre == "Sistemas").Id;

    private static ArchivoSubido Png(string nombre = "captura.png") =>
        new(nombre, 8, () => new MemoryStream([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]));

    [Fact]
    public async Task Ciclo_completo_con_reapertura_y_evidencias()
    {
        var id = await _servicio.CrearAsync(_creador.Id, "VPN no conecta", "Desde casa", [Png()]);
        await _servicio.AsignarAreaAsync(id, _revisor.Id, AreaSistemas, "Revisar VPN");
        await _servicio.TomarAsync(id, _ejecutor.Id);
        await _servicio.CerrarAsync(id, _ejecutor.Id, "Se renovó el certificado");
        await _servicio.ReabrirAsync(id, _creador.Id, "Sigue sin conectar");

        _db.ChangeTracker.Clear(); // leer de la "base", no de la memoria del contexto
        var (t, _) = await _servicio.ObtenerDetalleAsync(id, _revisor.Id);

        Assert.Equal(EstadoTicket.Abierto, t.Estado);
        Assert.Single(t.Evidencias);
        Assert.Single(_almacen.Archivos);
        Assert.Equal(6, t.Movimientos.Count); // creado, evidencia, asignado, tomado, cerrado, reabierto
        Assert.Contains(t.Movimientos, m => m.Tipo == TipoMovimiento.Reabierto && m.Usuario!.Login == "creador1");
    }

    [Fact]
    public async Task Un_creador_no_ve_tickets_de_otro()
    {
        var id = await _servicio.CrearAsync(_creador.Id, "Título", "Descripción", []);

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerDetalleAsync(id, _otroCreador.Id));
        Assert.Empty(await _servicio.ListarAsync(_otroCreador.Id, null, false));
        Assert.Single(await _servicio.ListarAsync(_revisor.Id, null, false));
    }

    [Fact]
    public async Task Si_una_evidencia_es_invalida_no_se_crea_nada_ni_quedan_archivos()
    {
        var falso = new ArchivoSubido("virus.pdf", 4, () => new MemoryStream([0x4D, 0x5A, 0, 0]));

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _servicio.CrearAsync(_creador.Id, "Título", "Descripción", [Png(), falso]));

        Assert.Empty(_db.Tickets);
        Assert.Empty(_almacen.Archivos); // el png ya guardado se eliminó
    }

    [Fact]
    public async Task El_proceso_de_vencimiento_marca_los_tickets_pasadas_24_horas()
    {
        var id = await _servicio.CrearAsync(_creador.Id, "Título", "Descripción", []);

        _reloj.Advance(TimeSpan.FromHours(23));
        Assert.Equal(0, await _vencimientos.MarcarVencidosAsync());

        _reloj.Advance(TimeSpan.FromHours(2));
        Assert.Equal(1, await _vencimientos.MarcarVencidosAsync());
        Assert.Equal(0, await _vencimientos.MarcarVencidosAsync());

        var lista = await _servicio.ListarAsync(_revisor.Id, null, soloVencidos: true);
        Assert.Equal(id, Assert.Single(lista).Id);
    }

    public void Dispose() => _db.Dispose();

    private class AlmacenEnMemoria : IAlmacenEvidencias
    {
        public Dictionary<string, byte[]> Archivos { get; } = [];

        public async Task<string> GuardarAsync(Stream contenido, string extension, CancellationToken ct = default)
        {
            using var ms = new MemoryStream();
            await contenido.CopyToAsync(ms, ct);
            var clave = Guid.NewGuid() + extension;
            Archivos[clave] = ms.ToArray();
            return clave;
        }

        public Stream Abrir(string clave) => new MemoryStream(Archivos[clave]);
        public void Eliminar(string clave) => Archivos.Remove(clave);
    }
}
