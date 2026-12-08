using System.Threading.Tasks;
using System.Web.Mvc;
using ECO_Rutas_Grupo_1.Seguridad;
using EcoRutas.Data.Entities;
using EcoRutas.Repository;
using EcoRutas.Service.Services;

// Persona 1 (Ángel): datos asíncronos del Dashboard.
// Persona 3 (Valeria): rol corregido ("Admin" → ApplicationRoleNames.Administrador),
// respuesta en el formato del contrato y errores sin exponer detalles internos.
namespace ECO_Rutas_Grupo_1.Controllers.Api
{
    [RoutePrefix("api/dashboard")]
    [ApiAuthorize(Roles = ApplicationRoleNames.Administrador)]
    public class DashboardApiController : ApiControllerBase
    {
        private readonly DashboardService _dashboardService;

        public DashboardApiController()
        {
            _dashboardService = new DashboardService(() => new EfUnitOfWork());
        }

        [HttpGet, Route("estadisticas")]
        public async Task<ActionResult> Estadisticas()
        {
            return Ok(await _dashboardService.ObtenerEstadisticasAsync());
        }

        [HttpGet, Route("reservas-por-dia")]
        public async Task<ActionResult> ReservasPorDia()
        {
            return Ok(await _dashboardService.ObtenerGraficoReservasPorDiaAsync());
        }

        [HttpGet, Route("ingresos-por-mes")]
        public async Task<ActionResult> IngresosPorMes()
        {
            return Ok(await _dashboardService.ObtenerGraficoIngresosPorMesAsync());
        }

        [HttpGet, Route("calificaciones")]
        public async Task<ActionResult> Calificaciones()
        {
            return Ok(await _dashboardService.ObtenerGraficoCalificacionesAsync());
        }

        // ?top fuera de rango → 400 (antes no se validaba).
        [HttpGet, Route("tours-mas-reservados")]
        public async Task<ActionResult> ToursMasReservados(int top = 5)
        {
            if (top < 1 || top > 20)
                return Error(400, "El parámetro 'top' debe estar entre 1 y 20.");

            return Ok(await _dashboardService.ObtenerToursMasReservadosAsync(top));
        }
    }
}
