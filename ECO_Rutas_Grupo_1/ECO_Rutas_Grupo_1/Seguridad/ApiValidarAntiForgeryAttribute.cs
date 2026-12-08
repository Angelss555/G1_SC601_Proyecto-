using System;
using System.Web.Helpers;
using System.Web.Mvc;

// Persona 3 — Valeria Calvo Chaves
namespace ECO_Rutas_Grupo_1.Seguridad
{
    // Protección CSRF (falsificación de solicitudes) para los POST, PUT y DELETE de la API.
    //
    // El problema: si un administrador con la sesión abierta visita una página maliciosa,
    // esa página puede mandar un PUT a /api/resenas/5 y el navegador adjunta la cookie de
    // sesión automáticamente. Para el servidor, la solicitud parece del administrador.
    //
    // La solución: además de la cookie, se exige un token que solo pueden leer las páginas
    // de EcoRutas (_Layout lo genera con @Html.AntiForgeryToken()). eco-api.js lo envía en el
    // encabezado "RequestVerificationToken". Una página de otro sitio no puede leerlo.
    //
    // [ValidateAntiForgeryToken] busca el token en el formulario, pero un fetch con cuerpo
    // JSON no trae formulario. Por eso este atributo lo busca en el encabezado.
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public class ApiValidarAntiForgeryAttribute : FilterAttribute, IAuthorizationFilter
    {
        public const string NombreEncabezado = "RequestVerificationToken";

        public ApiValidarAntiForgeryAttribute()
        {
            // Se ejecuta DESPUÉS de [ApiAuthorize]. Así, quien no tiene sesión recibe 401,
            // y no un error de token que lo confundiría.
            Order = 100;
        }

        public void OnAuthorization(AuthorizationContext filterContext)
        {
            var request = filterContext.HttpContext.Request;

            // GET y HEAD no modifican datos: no necesitan token.
            if (string.Equals(request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(request.HttpMethod, "HEAD", StringComparison.OrdinalIgnoreCase))
                return;

            var cookie = request.Cookies[AntiForgeryConfig.CookieName];
            var tokenEncabezado = request.Headers[NombreEncabezado];

            try
            {
                AntiForgery.Validate(cookie != null ? cookie.Value : null, tokenEncabezado);
            }
            catch (HttpAntiForgeryException)
            {
                filterContext.Result = ApiRespuesta.Error(400,
                    "El token de seguridad de la página no es válido o expiró. Recargue la página e intente de nuevo.");
            }
        }
    }
}
