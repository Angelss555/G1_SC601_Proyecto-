using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web.Mvc;
using EcoRutas.Repository;
using EcoRutas.Service.Services;

namespace EcoRutas.Web.Controllers
{
    /// <summary>
    /// API para el Dashboard con gráficos asincronos
    /// Persona 1: Web API y Dashboard
    /// </summary>
    [RoutePrefix("api/dashboard")]
    [Authorize(Roles = "Admin")]
    public class DashboardApiController : Controller
    {
        private readonly DashboardService _dashboardService;

        public DashboardApiController()
        {
            _dashboardService = new DashboardService(() => new EfUnitOfWork());
        }

        /// <summary>
        /// GET: Estadísticas generales del dashboard
        /// </summary>
        [HttpGet, Route("estadisticas")]
        public async Task<JsonResult> ObtenerEstadisticas()
        {
            try
            {
                var estadisticas = await _dashboardService.ObtenerEstadisticasAsync();
                return Json(new { ok = true, data = estadisticas }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { ok = false, mensaje = "Error: " + ex.Message });
            }
        }

        /// <summary>
        /// GET: Gráfico de reservas por día (últimos 7 días)
        /// </summary>
        [HttpGet, Route("reservas-por-dia")]
        public async Task<JsonResult> ObtenerReservasPorDia()
        {
            try
            {
                var datos = await _dashboardService.ObtenerGraficoReservasPorDiaAsync();
                return Json(new { ok = true, data = datos }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { ok = false, mensaje = "Error: " + ex.Message });
            }
        }

        /// <summary>
        /// GET: Gráfico de ingresos por mes (últimos 12 meses)
        /// </summary>
        [HttpGet, Route("ingresos-por-mes")]
        public async Task<JsonResult> ObtenerIngresosPorMes()
        {
            try
            {
                var datos = await _dashboardService.ObtenerGraficoIngresosPorMesAsync();
                return Json(new { ok = true, data = datos }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { ok = false, mensaje = "Error: " + ex.Message });
            }
        }

        /// <summary>
        /// GET: Gráfico de calificaciones de reseñas
        /// </summary>
        [HttpGet, Route("calificaciones")]
        public async Task<JsonResult> ObtenerCalificaciones()
        {
            try
            {
                var datos = await _dashboardService.ObtenerGraficoCalificacionesAsync();
                return Json(new { ok = true, data = datos }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { ok = false, mensaje = "Error: " + ex.Message });
            }
        }

        /// <summary>
        /// GET: Tours más reservados
        /// </summary>
        [HttpGet, Route("tours-mas-reservados")]
        public async Task<JsonResult> ObtenerToursMasReservados(int top = 5)
        {
            try
            {
                var datos = await _dashboardService.ObtenerToursMasReservadosAsync(top);
                return Json(new { ok = true, data = datos }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { ok = false, mensaje = "Error: " + ex.Message });
            }
        }
    }
}
