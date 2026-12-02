using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Tickets.Application;
using Tickets.Application.Abstracciones;
using Tickets.Application.Servicios;
using Tickets.Domain;
using Tickets.Web.Infraestructura;
using Tickets.Web.Models;

namespace Tickets.Web.Controllers;

/// <summary>
/// Controller delgado: recibe la petición, llama al servicio y decide qué vista/redirect mostrar.
/// Las reglas están en el dominio; los errores de negocio los maneja ExcepcionesFilter.
/// [Authorize(Roles=…)] es la primera barrera; el dominio vuelve a validar (defensa en profundidad).
/// </summary>
public class TicketsController(TicketService servicio, IAreaRepository areas,
                               TimeProvider reloj, IOptions<EvidenciasOptions> opcionesEvidencias) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(EstadoTicket? estado, bool vencidos, CancellationToken ct)
    {
        var lista = await servicio.ListarAsync(User.Id(), estado, vencidos, ct);
        return View(new ListaTicketsViewModel
        {
            Tickets = lista,
            Estado = estado,
            SoloVencidos = vencidos,
            PuedeCrear = User.IsInRole(nameof(Rol.Creador))
        });
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(int id, CancellationToken ct)
    {
        var (ticket, usuario) = await servicio.ObtenerDetalleAsync(id, User.Id(), ct);
        return View(new DetalleTicketViewModel
        {
            Ticket = ticket,
            Usuario = usuario,
            Areas = ticket.PuedeAsignar(usuario) ? await areas.ListarActivasAsync(ct) : [],
            Ahora = reloj.GetUtcNow(),
            ExtensionesPermitidas = string.Join(",", opcionesEvidencias.Value.ExtensionesPermitidas)
        });
    }

    [HttpGet, Authorize(Roles = nameof(Rol.Creador))]
    public IActionResult Crear()
    {
        ViewBag.Extensiones = string.Join(",", opcionesEvidencias.Value.ExtensionesPermitidas);
        return View(new CrearTicketViewModel());
    }

    [HttpPost, Authorize(Roles = nameof(Rol.Creador))]
    public async Task<IActionResult> Crear(CrearTicketViewModel vm, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Extensiones = string.Join(",", opcionesEvidencias.Value.ExtensionesPermitidas);
            return View(vm);
        }

        var id = await servicio.CrearAsync(User.Id(), vm.Titulo, vm.Descripcion, vm.Evidencias.ComoArchivos(), ct);
        TempData["Ok"] = $"Ticket #{id} creado.";
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpPost, Authorize(Roles = nameof(Rol.Revisor))]
    public async Task<IActionResult> Asignar(int id, int areaId, string? comentario, CancellationToken ct)
    {
        await servicio.AsignarAreaAsync(id, User.Id(), areaId, comentario, ct);
        TempData["Ok"] = "Ticket asignado.";
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpPost, Authorize(Roles = nameof(Rol.Ejecutor))]
    public async Task<IActionResult> Tomar(int id, CancellationToken ct)
    {
        await servicio.TomarAsync(id, User.Id(), ct);
        TempData["Ok"] = "Tomaste el ticket.";
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpPost, Authorize(Roles = nameof(Rol.Ejecutor))]
    public async Task<IActionResult> Cerrar(int id, string resolucion, CancellationToken ct)
    {
        await servicio.CerrarAsync(id, User.Id(), resolucion, ct);
        TempData["Ok"] = "Ticket cerrado.";
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpPost, Authorize(Roles = $"{nameof(Rol.Creador)},{nameof(Rol.Revisor)}")]
    public async Task<IActionResult> Reabrir(int id, string motivo, CancellationToken ct)
    {
        await servicio.ReabrirAsync(id, User.Id(), motivo, ct);
        TempData["Ok"] = "Ticket reabierto; queda pendiente de asignar.";
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> SubirEvidencias(int id, List<IFormFile> archivos, CancellationToken ct)
    {
        await servicio.AgregarEvidenciasAsync(id, User.Id(), archivos.ComoArchivos(), ct);
        TempData["Ok"] = "Evidencias agregadas.";
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Evidencia(int id, int evidenciaId, CancellationToken ct)
    {
        var archivo = await servicio.DescargarEvidenciaAsync(id, evidenciaId, User.Id(), ct);
        // File(..., nombre) envía Content-Disposition: attachment → el navegador descarga, no ejecuta
        return File(archivo.Contenido, archivo.ContentType, archivo.NombreOriginal);
    }
}
