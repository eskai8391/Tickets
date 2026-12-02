using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Tickets.Application;
using Tickets.Infrastructure;
using Tickets.Infrastructure.Datos;
using Tickets.Web.Infraestructura;

var builder = WebApplication.CreateBuilder(args);

// ── Capas ──
builder.Services.Configure<TicketsOptions>(builder.Configuration.GetSection(TicketsOptions.Seccion));
builder.Services.Configure<EvidenciasOptions>(builder.Configuration.GetSection(EvidenciasOptions.Seccion));
builder.Services.AddAplicacion();
builder.Services.AddInfraestructura(builder.Configuration, builder.Environment.IsDevelopment());
builder.Services.AddHostedService<VencimientosWorker>();

// ── Autenticación (cookie) y autorización por rol ──
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/AccesoDenegado";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        o.Cookie.HttpOnly = true;
        o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        o.Cookie.SameSite = SameSiteMode.Lax;
    });

builder.Services.AddAuthorization(o =>
{
    // Todo requiere sesión, salvo lo marcado con [AllowAnonymous]
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

// ── MVC ──
builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()); // todo POST exige token antifalsificación
    o.Filters.Add<ExcepcionesFilter>();
});

// Límite de subida: un poco más que el máximo por archivo × algunos archivos
var maxArchivo = builder.Configuration.GetValue<long?>("Evidencias:TamanoMaximoBytes") ?? 10 * 1024 * 1024;
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = maxArchivo * 5);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = maxArchivo * 5);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Aplica migraciones y crea usuarios de prueba
    using var scope = app.Services.CreateScope();
    await SemillaDesarrollo.EjecutarAsync(scope.ServiceProvider.GetRequiredService<TicketsDbContext>());
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Tickets}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
