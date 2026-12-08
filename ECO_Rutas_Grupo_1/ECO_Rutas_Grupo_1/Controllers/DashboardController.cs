using System.Web.Mvc;
using EcoRutas.Data.Entities;

// Persona 1 (Ángel): vista del Dashboard.
// Persona 3 (Valeria): rol corregido a "Administrador" (el rol "Admin" no existe en la base).
namespace ECO_Rutas_Grupo_1.Controllers
{
    // Es una página (no API): aquí sí está bien el [Authorize] normal, que redirige al login.
    [Authorize(Roles = ApplicationRoleNames.Administrador)]
    public class DashboardController : Controller
    {
        // GET: /Dashboard
        public ActionResult Index()
        {
            return View();
        }
    }
}
