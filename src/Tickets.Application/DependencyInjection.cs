using Microsoft.Extensions.DependencyInjection;
using Tickets.Application.Evidencias;
using Tickets.Application.Servicios;

namespace Tickets.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddAplicacion(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ValidadorEvidencias>();
        services.AddScoped<TicketService>();
        services.AddScoped<AutenticacionService>();
        services.AddScoped<VencimientoService>();
        return services;
    }
}
