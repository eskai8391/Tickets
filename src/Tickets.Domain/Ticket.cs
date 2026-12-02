namespace Tickets.Domain;

/// <summary>
/// Agregado principal. TODAS las reglas de estados y permisos viven aquí:
/// los servicios y controllers no cambian <see cref="Estado"/> directamente, llaman a un método.
///
///   Abierto ──AsignarArea──► Asignado ──Tomar──► EnProgreso ──Cerrar──► Cerrado
///      ▲                        │ (reasignar)                              │
///      └──────────────────────── Reabrir (motivo obligatorio) ◄────────────┘
/// </summary>
public class Ticket
{
    public const int TituloMax = 200;
    public const int DescripcionMax = 4000;
    public const int ComentarioMax = 2000;

    private readonly List<MovimientoTicket> _movimientos = [];
    private readonly List<Evidencia> _evidencias = [];

    private Ticket() { } // EF Core

    public int Id { get; private set; }
    public string Titulo { get; private set; } = "";
    public string Descripcion { get; private set; } = "";
    public EstadoTicket Estado { get; private set; }

    public int CreadorId { get; private set; }
    public Usuario? Creador { get; private set; }

    public int? AreaId { get; private set; }
    public Area? Area { get; private set; }

    public int? EjecutorId { get; private set; }
    public Usuario? Ejecutor { get; private set; }

    public DateTimeOffset CreadoEn { get; private set; }

    /// <summary>Fecha límite. Se calcula al crear y se reinicia al reabrir.</summary>
    public DateTimeOffset VenceEn { get; private set; }

    /// <summary>Cuándo el sistema lo marcó como vencido (null si no ha vencido desde la última apertura).</summary>
    public DateTimeOffset? VencidoEn { get; private set; }

    public DateTimeOffset? CerradoEn { get; private set; }
    public string? Resolucion { get; private set; }
    public int Reaperturas { get; private set; }

    /// <summary>Control de concurrencia: evita que dos personas cambien el ticket al mismo tiempo.</summary>
    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyCollection<MovimientoTicket> Movimientos => _movimientos;
    public IReadOnlyCollection<Evidencia> Evidencias => _evidencias;

    public bool EstaVencido(DateTimeOffset ahora) => Estado != EstadoTicket.Cerrado && ahora > VenceEn;

    // ───────────────────────── Creación ─────────────────────────

    public static Ticket Crear(string titulo, string descripcion, Usuario creador,
                               DateTimeOffset ahora, TimeSpan caducidad)
    {
        Exigir(creador.Activo && creador.Rol == Rol.Creador, "Solo un usuario con rol Creador puede levantar tickets.");
        titulo = Texto(titulo, "El título", TituloMax);
        descripcion = Texto(descripcion, "La descripción", DescripcionMax);

        var ticket = new Ticket
        {
            Titulo = titulo,
            Descripcion = descripcion,
            Estado = EstadoTicket.Abierto,
            CreadorId = creador.Id,
            CreadoEn = ahora,
            VenceEn = ahora + caducidad
        };
        ticket.Registrar(TipoMovimiento.Creado, null, creador.Id, ahora, null);
        return ticket;
    }

    // ───────────────────────── Permisos (también los usa la UI para mostrar botones) ─────────────────────────

    public bool EsVisiblePara(Usuario u) => u.Rol switch
    {
        Rol.Revisor => true,
        Rol.Ejecutor => (AreaId is not null && AreaId == u.AreaId) || EjecutorId == u.Id,
        _ => CreadorId == u.Id
    };

    public bool PuedeAsignar(Usuario u) =>
        u.Rol == Rol.Revisor && Estado is EstadoTicket.Abierto or EstadoTicket.Asignado;

    public bool PuedeTomar(Usuario u) =>
        u.Rol == Rol.Ejecutor && Estado == EstadoTicket.Asignado && u.AreaId == AreaId;

    public bool PuedeCerrar(Usuario u) =>
        Estado == EstadoTicket.EnProgreso && EjecutorId == u.Id;

    public bool PuedeReabrir(Usuario u) =>
        Estado == EstadoTicket.Cerrado && (CreadorId == u.Id || u.Rol == Rol.Revisor);

    public bool PuedeAgregarEvidencia(Usuario u) =>
        Estado != EstadoTicket.Cerrado && (CreadorId == u.Id || u.Rol == Rol.Revisor || EjecutorId == u.Id);

    // ───────────────────────── Transiciones ─────────────────────────

    public void AsignarArea(Area area, Usuario revisor, string? comentario, DateTimeOffset ahora)
    {
        Exigir(PuedeAsignar(revisor), $"No puedes asignar un ticket en estado {Estado}.");
        Exigir(area.Activa, "El área no está activa.");

        var anterior = Estado;
        AreaId = area.Id;
        Area = area;
        EjecutorId = null;
        Estado = EstadoTicket.Asignado;
        Registrar(TipoMovimiento.AsignadoArea, anterior, revisor.Id, ahora, Opcional(comentario));
    }

    public void Tomar(Usuario ejecutor, DateTimeOffset ahora)
    {
        Exigir(PuedeTomar(ejecutor), "Solo un ejecutor del área asignada puede tomar el ticket.");

        var anterior = Estado;
        EjecutorId = ejecutor.Id;
        Estado = EstadoTicket.EnProgreso;
        Registrar(TipoMovimiento.Tomado, anterior, ejecutor.Id, ahora, null);
    }

    public void Cerrar(Usuario ejecutor, string resolucion, DateTimeOffset ahora)
    {
        Exigir(PuedeCerrar(ejecutor), "Solo el ejecutor que tomó el ticket puede cerrarlo.");
        resolucion = Texto(resolucion, "La resolución", ComentarioMax);

        var anterior = Estado;
        Estado = EstadoTicket.Cerrado;
        CerradoEn = ahora;
        Resolucion = resolucion;
        Registrar(TipoMovimiento.Cerrado, anterior, ejecutor.Id, ahora, resolucion);
    }

    /// <summary>
    /// Regresa el ticket a Abierto para que el revisor lo vuelva a asignar.
    /// La resolución anterior y el área previa NO se pierden: quedan en la traza.
    /// </summary>
    public void Reabrir(Usuario usuario, string motivo, DateTimeOffset ahora, TimeSpan caducidad)
    {
        Exigir(PuedeReabrir(usuario), "Solo el creador del ticket o un revisor pueden reabrirlo, y debe estar cerrado.");
        motivo = Texto(motivo, "El motivo de reapertura", ComentarioMax);

        var anterior = Estado;
        Registrar(TipoMovimiento.Reabierto, anterior, usuario.Id, ahora, motivo, nuevoEstado: EstadoTicket.Abierto);

        Estado = EstadoTicket.Abierto;
        AreaId = null;
        Area = null;
        EjecutorId = null;
        CerradoEn = null;
        Resolucion = null;
        VencidoEn = null;
        VenceEn = ahora + caducidad;
        Reaperturas++;
    }

    /// <summary>Lo llama el proceso en segundo plano. Devuelve true si lo marcó en esta llamada.</summary>
    public bool MarcarVencido(DateTimeOffset ahora)
    {
        if (!EstaVencido(ahora) || VencidoEn is not null)
            return false;

        VencidoEn = ahora;
        Registrar(TipoMovimiento.Vencido, Estado, usuarioId: null, ahora,
                  $"Venció el {VenceEn:yyyy-MM-dd HH:mm} UTC sin cerrarse.");
        return true;
    }

    public Evidencia AgregarEvidencia(Usuario usuario, string nombreOriginal, string claveAlmacen,
                                      string contentType, long tamanoBytes, string sha256, DateTimeOffset ahora)
    {
        Exigir(PuedeAgregarEvidencia(usuario), "No puedes agregar evidencias a este ticket.");

        var evidencia = new Evidencia(nombreOriginal, claveAlmacen, contentType, tamanoBytes, sha256, usuario.Id, ahora);
        _evidencias.Add(evidencia);
        Registrar(TipoMovimiento.EvidenciaAgregada, Estado, usuario.Id, ahora, nombreOriginal);
        return evidencia;
    }

    // ───────────────────────── Auxiliares ─────────────────────────

    private void Registrar(TipoMovimiento tipo, EstadoTicket? anterior, int? usuarioId,
                           DateTimeOffset ahora, string? comentario, EstadoTicket? nuevoEstado = null) =>
        _movimientos.Add(new MovimientoTicket(tipo, anterior, nuevoEstado ?? Estado, usuarioId, AreaId, ahora, comentario));

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new ReglaNegocioException(mensaje);
    }

    private static string Texto(string? valor, string campo, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new ReglaNegocioException($"{campo} es obligatorio.");
        valor = valor.Trim();
        if (valor.Length > maximo)
            throw new ReglaNegocioException($"{campo} no puede pasar de {maximo} caracteres.");
        return valor;
    }

    private static string? Opcional(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : Texto(valor, "El comentario", ComentarioMax);
}
