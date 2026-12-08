using System;
using Microsoft.Owin;

// Persona 3 — Valeria Calvo Chaves
namespace ECO_Rutas_Grupo_1.Seguridad
{
    // Decide si una solicitud la hizo JavaScript (AJAX/fetch) y no el navegador al navegar.
    // A JavaScript se le responde con códigos HTTP y JSON. A una página normal se le
    // puede redirigir al login, porque la persona sí ve esa redirección.
    public static class SolicitudApi
    {
        public const string PrefijoApi = "/api";

        public static bool EsApi(IOwinRequest request)
        {
            if (request == null)
                return false;

            if (request.Path.StartsWithSegments(new PathString(PrefijoApi)))
                return true;

            // jQuery y eco-api.js envían este encabezado en todas sus llamadas.
            return string.Equals(request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
        }
    }
}
