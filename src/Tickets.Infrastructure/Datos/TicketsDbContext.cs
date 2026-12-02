using Microsoft.EntityFrameworkCore;
using Tickets.Domain;

namespace Tickets.Infrastructure.Datos;

public class TicketsDbContext(DbContextOptions<TicketsDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<MovimientoTicket> Movimientos => Set<MovimientoTicket>();
    public DbSet<Evidencia> Evidencias => Set<Evidencia>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Area> Areas => Set<Area>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TicketsDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Los enums se guardan como texto: en SQL se lee 'EnProgreso' en lugar de 3
        configurationBuilder.Properties<EstadoTicket>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<Rol>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<TipoMovimiento>().HaveConversion<string>().HaveMaxLength(30);
    }
}
