using System.ComponentModel.DataAnnotations;
using Tickets.Application;
using Tickets.Domain;

namespace Tickets.Web.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Escribe tu usuario")]
    [Display(Name = "Usuario de red")]
    public string Login { get; set; } = "";

    [Required(ErrorMessage = "Escribe tu contraseña")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public class CrearTicketViewModel
{
    [Required(ErrorMessage = "El título es obligatorio")]
    [StringLength(Ticket.TituloMax)]
    [Display(Name = "Título")]
    public string Titulo { get; set; } = "";

    [Required(ErrorMessage = "La descripción es obligatoria")]
    [StringLength(Ticket.DescripcionMax)]
    [Display(Name = "Descripción")]
    public string Descripcion { get; set; } = "";

    [Display(Name = "Evidencias (opcional)")]
    public List<IFormFile> Evidencias { get; set; } = [];
}

public class ListaTicketsViewModel
{
    public required IReadOnlyList<TicketResumenDto> Tickets { get; init; }
    public EstadoTicket? Estado { get; init; }
    public bool SoloVencidos { get; init; }
    public bool PuedeCrear { get; init; }
}

public class DetalleTicketViewModel
{
    public required Ticket Ticket { get; init; }
    public required Usuario Usuario { get; init; }
    public required IReadOnlyList<Area> Areas { get; init; }
    public required DateTimeOffset Ahora { get; init; }
    public required string ExtensionesPermitidas { get; init; }
}
