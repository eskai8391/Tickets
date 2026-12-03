using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tickets.Application.Abstracciones;
using Tickets.Infrastructure.Almacen;
using Tickets.Infrastructure.Datos;
using Tickets.Infrastructure.Directorio;
using Tickets.Infrastructure.Repositorios;

namespace Tickets.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfraestructura(this IServiceCollection services,
                                                        IConfiguration config, bool esDesarrollo)
    {
        // Ojo: un valor null en appsettings.json llega como "" (no como null), por eso IsNullOrWhiteSpace
        var cadena = config.GetConnectionString("Tickets");
        if (string.IsNullOrWhiteSpace(cadena))
            throw new InvalidOperationException(
                "Falta ConnectionStrings:Tickets. En desarrollo configúrala con: " +
                "dotnet user-secrets --project src/Tickets.Web set \"ConnectionStrings:Tickets\" \"<cadena>\"");

        services.AddDbContext<TicketsDbContext>(o => o.UseSqlServer(cadena, sql => sql.EnableRetryOnFailure()));

        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IAreaRepository, AreaRepository>();
        services.AddScoped<IUnitOfWork, UnidadDeTrabajo>();

        services.Configure<AlmacenOptions>(config.GetSection(AlmacenOptions.Seccion));
        services.AddSingleton<IAlmacenEvidencias, AlmacenEvidenciasDisco>();

        services.Configure<LdapOptions>(config.GetSection(LdapOptions.Seccion));
        var usarFalso = config.GetValue<bool>($"{LdapOptions.Seccion}:UsarFalso");
        if (usarFalso && !esDesarrollo)
            throw new InvalidOperationException("Ldap:UsarFalso solo se permite en Development.");

        if (usarFalso)
            services.AddSingleton<IDirectorioAutenticador, DirectorioFalso>();
        else
            services.AddSingleton<IDirectorioAutenticador, LdapAutenticador>();

        return services;
    }
}
