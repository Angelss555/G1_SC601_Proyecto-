using System;
using System.Data.Entity.Infrastructure;
using System.Diagnostics;
using System.Web.Mvc;

// Persona 3 — Valeria Calvo Chaves
namespace ECO_Rutas_Grupo_1.Seguridad
{
    // Red de seguridad: si una acción de la API lanza una excepción no controlada,
    // se convierte en una respuesta JSON con el código adecuado y no en la página amarilla de ASP.NET.
    //
    // Regla de seguridad: NUNCA se devuelve ex.Message al cliente en un 500. El mensaje
    // puede revelar nombres de tablas, la cadena de conexión o rutas del servidor.
    // El detalle se escribe en el registro (Trace) para el equipo.
    public class ApiManejoErroresAttribute : FilterAttribute, IExceptionFilter
    {
        public void OnException(ExceptionContext filterContext)
        {
            if (filterContext.ExceptionHandled)
                return;

            var ex = filterContext.Exception;
            ActionResult resultado;

            if (ex is DbUpdateConcurrencyException)
            {
                // Otro usuario modificó el mismo registro (RowVersion) mientras se procesaba.
                resultado = ApiRespuesta.Error(409,
                    "Los datos cambiaron mientras se procesaba su solicitud. Actualice e intente de nuevo.");
            }
            else if (ex is DbUpdateException)
            {
                // Normalmente un índice único o una llave foránea violada.
                resultado = ApiRespuesta.Error(409,
                    "La operación no se pudo guardar porque entra en conflicto con datos existentes.");
            }
            else if (ex is HttpAntiForgeryException)
            {
                resultado = ApiRespuesta.Error(400,
                    "El token de seguridad de la página no es válido o expiró. Recargue la página.");
            }
            else if (ex is ArgumentException || ex is FormatException)
            {
                resultado = ApiRespuesta.Error(400, "La solicitud contiene valores con un formato no válido.");
            }
            else
            {
                Trace.TraceError("[EcoRutas API] {0} {1}: {2}",
                    filterContext.HttpContext.Request.HttpMethod,
                    filterContext.HttpContext.Request.RawUrl,
                    ex);
                resultado = ApiRespuesta.Error(500, null);
            }

            filterContext.Result = resultado;
            filterContext.ExceptionHandled = true;
        }
    }
}
