using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace ECO_Rutas_Grupo_1
{
    public class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");

            // Persona 3: activa las rutas por atributo ([RoutePrefix] / [Route]) de la Web API.
            // Va antes que las rutas convencionales para que /api/... tenga prioridad.
            routes.MapMvcAttributeRoutes();

            // Persona 3: cualquier /api/... que no exista responde 404 en JSON, no la página HTML.
            routes.MapRoute(
                name: "ApiNoEncontrado",
                url: "api/{*ruta}",
                defaults: new { controller = "ApiNoEncontrado", action = "Index" },
                namespaces: new[] { "ECO_Rutas_Grupo_1.Controllers.Api" }
            );

            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional }
            );
        }
    }
}
