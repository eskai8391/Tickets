using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Tickets.Application;
using Tickets.Domain;

namespace Tickets.Web.Infraestructura;

/// <summary>
/// Traduce las excepciones de negocio a respuestas web, para que los controllers no tengan try/catch:
///   ReglaNegocioException  → mensaje en TempData y regresa a la página anterior
///   NoEncontradoException  → 404
/// Cualquier otra excepción sigue su camino (página de error + log).
/// </summary>
public class ExcepcionesFilter(ITempDataDictionaryFactory tempDataFactory, ILogger<ExcepcionesFilter> log) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        switch (context.Exception)
        {
            case ReglaNegocioException ex:
                log.LogInformation("Regla de negocio: {Mensaje}", ex.Message);
                tempDataFactory.GetTempData(context.HttpContext)["Error"] = ex.Message;
                context.Result = new LocalRedirectResult(UrlDeRegreso(context.HttpContext));
                context.ExceptionHandled = true;
                break;

            case NoEncontradoException:
                context.Result = new NotFoundResult();
                context.ExceptionHandled = true;
                break;
        }
    }

    private static string UrlDeRegreso(HttpContext http)
    {
        // Solo URLs locales (evita "open redirect" con un Referer manipulado)
        var referer = http.Request.Headers.Referer.ToString();
        return Uri.TryCreate(referer, UriKind.Absolute, out var uri) && uri.Host == http.Request.Host.Host
            ? uri.PathAndQuery
            : "/";
    }
}
