using Tickets.Domain;
using static Tickets.Tests.Fabrica;

namespace Tickets.Tests;

public class TicketTests
{
    private readonly Usuario _creador = Creador();
    private readonly Usuario _revisor = Revisor();
    private readonly Usuario _ejecutor = Ejecutor(areaId: 1);

    [Fact]
    public void Crear_queda_abierto_con_caducidad_de_24_horas_y_un_movimiento()
    {
        var t = TicketNuevo(_creador);

        Assert.Equal(EstadoTicket.Abierto, t.Estado);
        Assert.Equal(Inicio.AddHours(24), t.VenceEn);
        Assert.Single(t.Movimientos, m => m.Tipo == TipoMovimiento.Creado && m.UsuarioId == _creador.Id);
    }

    [Fact]
    public void Solo_el_rol_creador_puede_levantar_tickets()
    {
        Assert.Throws<ReglaNegocioException>(() => TicketNuevo(_ejecutor));
    }

    [Theory]
    [InlineData("", "descripción")]
    [InlineData("   ", "descripción")]
    [InlineData("título", "")]
    public void Crear_exige_titulo_y_descripcion(string titulo, string descripcion)
    {
        Assert.Throws<ReglaNegocioException>(() => Ticket.Crear(titulo, descripcion, _creador, Inicio, Caducidad));
    }

    [Fact]
    public void Flujo_completo_abierto_asignado_en_progreso_cerrado()
    {
        var t = TicketNuevo(_creador);

        t.AsignarArea(Sistemas, _revisor, "Es de impresoras", Inicio.AddHours(1));
        t.Tomar(_ejecutor, Inicio.AddHours(2));
        t.Cerrar(_ejecutor, "Se cambió el tóner", Inicio.AddHours(3));

        Assert.Equal(EstadoTicket.Cerrado, t.Estado);
        Assert.Equal(_ejecutor.Id, t.EjecutorId);
        Assert.Equal(
            [TipoMovimiento.Creado, TipoMovimiento.AsignadoArea, TipoMovimiento.Tomado, TipoMovimiento.Cerrado],
            t.Movimientos.Select(m => m.Tipo));
    }

    [Fact]
    public void Un_ejecutor_de_otra_area_no_puede_tomarlo()
    {
        var t = TicketNuevo(_creador);
        t.AsignarArea(Sistemas, _revisor, null, Inicio);

        var deMantenimiento = Ejecutor(id: 31, areaId: 2);

        Assert.False(t.PuedeTomar(deMantenimiento));
        Assert.Throws<ReglaNegocioException>(() => t.Tomar(deMantenimiento, Inicio));
    }

    [Fact]
    public void No_se_puede_cerrar_sin_tomarlo_ni_tomar_sin_asignar()
    {
        var t = TicketNuevo(_creador);

        Assert.Throws<ReglaNegocioException>(() => t.Tomar(_ejecutor, Inicio));
        Assert.Throws<ReglaNegocioException>(() => t.Cerrar(_ejecutor, "listo", Inicio));
    }

    [Fact]
    public void Solo_el_ejecutor_que_lo_tomo_puede_cerrarlo()
    {
        var t = TicketNuevo(_creador);
        t.AsignarArea(Sistemas, _revisor, null, Inicio);
        t.Tomar(_ejecutor, Inicio);

        var companero = Ejecutor(id: 32, areaId: 1);

        Assert.Throws<ReglaNegocioException>(() => t.Cerrar(companero, "listo", Inicio));
    }

    [Fact]
    public void Reabrir_conserva_la_traza_y_reinicia_asignacion_y_caducidad()
    {
        var t = TicketNuevo(_creador);
        t.AsignarArea(Sistemas, _revisor, null, Inicio.AddHours(1));
        t.Tomar(_ejecutor, Inicio.AddHours(2));
        t.Cerrar(_ejecutor, "Se cambió el tóner", Inicio.AddHours(3));

        var reapertura = Inicio.AddDays(2);
        t.Reabrir(_creador, "Volvió a fallar", reapertura, Caducidad);

        Assert.Equal(EstadoTicket.Abierto, t.Estado);
        Assert.Null(t.AreaId);
        Assert.Null(t.EjecutorId);
        Assert.Null(t.Resolucion);
        Assert.Equal(1, t.Reaperturas);
        Assert.Equal(reapertura + Caducidad, t.VenceEn);

        // La traza conserva todo: la resolución anterior y quién/por qué reabrió
        Assert.Contains(t.Movimientos, m => m.Tipo == TipoMovimiento.Cerrado && m.Comentario == "Se cambió el tóner");
        var mov = Assert.Single(t.Movimientos, m => m.Tipo == TipoMovimiento.Reabierto);
        Assert.Equal(_creador.Id, mov.UsuarioId);
        Assert.Equal("Volvió a fallar", mov.Comentario);
        Assert.Equal(EstadoTicket.Cerrado, mov.EstadoAnterior);
        Assert.Equal(EstadoTicket.Abierto, mov.EstadoNuevo);
        Assert.Equal(Sistemas.Id, mov.AreaId); // área que tenía antes de reabrir

        // Y se puede volver a asignar a otra área
        t.AsignarArea(Mantenimiento, _revisor, null, reapertura.AddHours(1));
        Assert.Equal(EstadoTicket.Asignado, t.Estado);
    }

    [Fact]
    public void Reabrir_exige_motivo_y_que_este_cerrado()
    {
        var t = TicketNuevo(_creador);
        Assert.Throws<ReglaNegocioException>(() => t.Reabrir(_creador, "motivo", Inicio, Caducidad));

        t.AsignarArea(Sistemas, _revisor, null, Inicio);
        t.Tomar(_ejecutor, Inicio);
        t.Cerrar(_ejecutor, "listo", Inicio);

        Assert.Throws<ReglaNegocioException>(() => t.Reabrir(_creador, "  ", Inicio, Caducidad));
    }

    [Fact]
    public void Otro_creador_no_puede_reabrir_ni_ver_el_ticket()
    {
        var t = TicketNuevo(_creador);
        var otro = Creador(id: 11);

        Assert.False(t.EsVisiblePara(otro));
        Assert.False(t.PuedeReabrir(otro));
    }

    [Fact]
    public void Vencimiento_se_marca_una_sola_vez_y_queda_en_la_traza()
    {
        var t = TicketNuevo(_creador);

        Assert.False(t.MarcarVencido(Inicio.AddHours(23)));
        Assert.True(t.MarcarVencido(Inicio.AddHours(25)));
        Assert.False(t.MarcarVencido(Inicio.AddHours(26)));   // no duplica

        Assert.True(t.EstaVencido(Inicio.AddHours(25)));
        var mov = Assert.Single(t.Movimientos, m => m.Tipo == TipoMovimiento.Vencido);
        Assert.Null(mov.UsuarioId); // lo hizo el sistema
    }

    [Fact]
    public void Un_ticket_cerrado_no_vence()
    {
        var t = TicketNuevo(_creador);
        t.AsignarArea(Sistemas, _revisor, null, Inicio);
        t.Tomar(_ejecutor, Inicio);
        t.Cerrar(_ejecutor, "listo", Inicio.AddHours(1));

        Assert.False(t.EstaVencido(Inicio.AddDays(5)));
        Assert.False(t.MarcarVencido(Inicio.AddDays(5)));
    }

    [Fact]
    public void No_se_agregan_evidencias_a_un_ticket_cerrado()
    {
        var t = TicketNuevo(_creador);
        t.AsignarArea(Sistemas, _revisor, null, Inicio);
        t.Tomar(_ejecutor, Inicio);
        t.Cerrar(_ejecutor, "listo", Inicio);

        Assert.Throws<ReglaNegocioException>(() =>
            t.AgregarEvidencia(_creador, "foto.png", "clave", "image/png", 10, new string('0', 64), Inicio));
    }
}
