using System.Web.Mvc;

namespace EcoRutas.Web.Controllers
{
    /// <summary>
    /// Controller para la vista del Dashboard
    /// Persona 1: Web API y Dashboard
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        // GET: Dashboard
        public ActionResult Index()
        {
            return View();
        }
    }
}
