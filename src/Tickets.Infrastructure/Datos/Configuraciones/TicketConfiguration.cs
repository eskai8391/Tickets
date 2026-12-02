using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tickets.Domain;

namespace Tickets.Infrastructure.Datos.Configuraciones;

internal class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> b)
    {
        b.ToTable("Tickets");
        b.Property(t => t.Titulo).HasMaxLength(Ticket.TituloMax).IsRequired();
        b.Property(t => t.Descripcion).HasMaxLength(Ticket.DescripcionMax).IsRequired();
        b.Property(t => t.Resolucion).HasMaxLength(Ticket.ComentarioMax);
        b.Property(t => t.RowVersion).IsRowVersion();

        // Las FKs hacia Usuarios/Areas no borran en cascada: nunca se pierde historial
        b.HasOne(t => t.Creador).WithMany().HasForeignKey(t => t.CreadorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(t => t.Ejecutor).WithMany().HasForeignKey(t => t.EjecutorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(t => t.Area).WithMany().HasForeignKey(t => t.AreaId).OnDelete(DeleteBehavior.Restrict);

        // Las colecciones usan los campos privados _movimientos/_evidencias
        b.HasMany(t => t.Movimientos).WithOne().HasForeignKey(m => m.TicketId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(t => t.Evidencias).WithOne().HasForeignKey(e => e.TicketId).OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(t => t.Estado);
        b.HasIndex(t => new { t.AreaId, t.Estado });
        b.HasIndex(t => t.CreadorId);
        b.HasIndex(t => t.VenceEn);
    }
}

internal class MovimientoConfiguration : IEntityTypeConfiguration<MovimientoTicket>
{
    public void Configure(EntityTypeBuilder<MovimientoTicket> b)
    {
        b.ToTable("TicketMovimientos");
        b.Property(m => m.Comentario).HasMaxLength(Ticket.ComentarioMax);
        b.HasOne(m => m.Usuario).WithMany().HasForeignKey(m => m.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(m => m.Area).WithMany().HasForeignKey(m => m.AreaId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(m => new { m.TicketId, m.Fecha });
    }
}

internal class EvidenciaConfiguration : IEntityTypeConfiguration<Evidencia>
{
    public void Configure(EntityTypeBuilder<Evidencia> b)
    {
        b.ToTable("TicketEvidencias");
        b.Property(e => e.NombreOriginal).HasMaxLength(255).IsRequired();
        b.Property(e => e.ClaveAlmacen).HasMaxLength(200).IsRequired();
        b.Property(e => e.ContentType).HasMaxLength(150).IsRequired();
        b.Property(e => e.Sha256).HasMaxLength(64).IsFixedLength().IsUnicode(false).IsRequired();
        b.HasOne(e => e.SubidaPor).WithMany().HasForeignKey(e => e.SubidaPorId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> b)
    {
        b.ToTable("Usuarios");
        b.Property(u => u.Login).HasMaxLength(64).IsRequired();
        b.Property(u => u.Nombre).HasMaxLength(200).IsRequired();
        b.Property(u => u.Email).HasMaxLength(200);
        b.HasIndex(u => u.Login).IsUnique();
        b.HasOne(u => u.Area).WithMany().HasForeignKey(u => u.AreaId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class AreaConfiguration : IEntityTypeConfiguration<Area>
{
    public void Configure(EntityTypeBuilder<Area> b)
    {
        b.ToTable("Areas");
        b.Property(a => a.Nombre).HasMaxLength(100).IsRequired();
        b.HasIndex(a => a.Nombre).IsUnique();

        // Catálogo inicial (queda en la migración). Ajustar a las áreas reales.
        b.HasData(
            new { Id = 1, Nombre = "Sistemas", Activa = true },
            new { Id = 2, Nombre = "Mantenimiento", Activa = true },
            new { Id = 3, Nombre = "Recursos Humanos", Activa = true });
    }
}
