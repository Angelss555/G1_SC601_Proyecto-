using System.Web.Mvc;
using ECO_Rutas_Grupo_1.Seguridad;

// Persona 3 — Valeria Calvo Chaves
namespace ECO_Rutas_Grupo_1.Controllers.Api
{
    // Atrapa cualquier /api/... que no coincida con un endpoint (ruta "api/{*ruta}" en RouteConfig).
    // Sin esto, una URL mal escrita devolvería la página HTML 404 de IIS en lugar de JSON.
    // También cubre un método equivocado, por ejemplo GET a una ruta que solo acepta DELETE.
    [AllowAnonymous]
    public class ApiNoEncontradoController : ApiControllerBase
    {
        public ActionResult Index()
        {
            return Error(404, string.Format("No existe el endpoint {0} {1}.",
                Request.HttpMethod, Request.Path));
        }
    }
}
