using System;
using System.Web.Mvc;

// Persona 3 — Valeria Calvo Chaves
namespace ECO_Rutas_Grupo_1.Seguridad
{
    // Versión de [Authorize] para la API que distingue 401 de 403.
    //
    // El [Authorize] normal de MVC responde 401 en los dos casos:
    //   - cuando nadie inició sesión, y
    //   - cuando alguien inició sesión pero no tiene el rol.
    // Además, el middleware de cookies convierte ese 401 en una redirección 302 al login.
    // Por eso un fetch recibe la página HTML del login en vez de un error.
    //
    // Aquí se separan los dos casos, como pide el contrato HTTP:
    //   401 No autenticado → no hay sesión, o la sesión expiró
    //   403 Prohibido      → hay sesión, pero el rol no tiene permiso
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
    public class ApiAuthorizeAttribute : AuthorizeAttribute
    {
        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            var usuario = filterContext.HttpContext.User;
            var autenticado = usuario != null && usuario.Identity != null && usuario.Identity.IsAuthenticated;

            if (!autenticado)
            {
                filterContext.Result = ApiRespuesta.Error(401,
                    "Su sesión no está iniciada o ya expiró. Inicie sesión de nuevo.");
                return;
            }

            filterContext.Result = ApiRespuesta.Error(403,
                "Su rol no tiene permiso para usar este recurso.");
        }
    }
}
