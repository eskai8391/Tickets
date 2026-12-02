using Tickets.Domain;

namespace Tickets.Application.Abstracciones;

public interface ITicketRepository
{
    /// <summary>Carga el ticket con traza, evidencias y usuarios relacionados.</summary>
    Task<Ticket?> ObtenerAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<TicketResumenDto>> ListarAsync(FiltroTickets filtro, DateTimeOffset ahora, CancellationToken ct = default);
    Task<IReadOnlyList<Ticket>> PorVencerAsync(DateTimeOffset ahora, int maximo, CancellationToken ct = default);
    void Agregar(Ticket ticket);
}

public interface IUsuarioRepository
{
    Task<Usuario?> ObtenerAsync(int id, CancellationToken ct = default);
    Task<Usuario?> ObtenerPorLoginAsync(string login, CancellationToken ct = default);
    void Agregar(Usuario usuario);
}

public interface IAreaRepository
{
    Task<Area?> ObtenerAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Area>> ListarActivasAsync(CancellationToken ct = default);
}

/// <summary>Confirma en una sola transacción todos los cambios hechos a través de los repositorios.</summary>
public interface IUnitOfWork
{
    Task GuardarAsync(CancellationToken ct = default);
}
