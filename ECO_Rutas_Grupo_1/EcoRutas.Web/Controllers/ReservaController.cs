using System;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using EcoRutas.Repository;
using EcoRutas.Service.Models;
using EcoRutas.Service.Services;
// Ángel Felipe Rodríguez Vargas

namespace EcoRutas.Web.Controllers
{
    /// <summary>
    /// Controlador que maneja las operaciones relacionadas con las reservas.
    /// Persona 1: Web API y Dashboard - Mejoras de API
    /// </summary>
    [RoutePrefix("api/reservas")]
    public class ReservaController : Controller
    {
        /// <summary>
        /// GET: Obtener todas las reservas del usuario autenticado
        /// </summary>
        [HttpGet, Route("")]
        [Authorize]
        public async Task<JsonResult> ObtenerReservas()
        {
            try
            {
                await Task.Delay(0);

                var usuarioId = User.Identity.Name;
                var service = new ReservaService(() => new EfUnitOfWork());
                var resultado = await service.ObtenerReservasUsuarioAsync(usuarioId);

                if (!resultado.IsSuccess)
                {
                    Response.StatusCode = resultado.StatusCode;
                    return Json(new { ok = false, mensaje = resultado.Message });
                }

                return Json(new { ok = true, data = resultado.Data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { ok = false, mensaje = "Error: " + ex.Message });
            }
        }

        /// <summary>
        /// GET: Obtener detalle de una reserva específica
        /// </summary>
        [HttpGet, Route("{reservaId}")]
        [Authorize]
        public async Task<JsonResult> ObtenerReserva(int reservaId)
        {
            try
            {
                await Task.Delay(0);

                var service = new ReservaService(() => new EfUnitOfWork());
                var resultado = await service.ObtenerDetalleReservaAsync(reservaId, User.Identity.Name);

                if (!resultado.IsSuccess)
                {
                    Response.StatusCode = resultado.StatusCode;
                    return Json(new { ok = false, mensaje = resultado.Message });
                }

                return Json(new { ok = true, data = resultado.Data }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { ok = false, mensaje = "Error: " + ex.Message });
            }
        }

        [HttpGet, Route("~/Reserva/Confirmar")]
        public ActionResult Confirmar()
        {
            return View(new ConfirmarReservaModel());
        }

        /// <summary>
        /// POST: Confirmar nueva reserva
        /// </summary>
        [HttpPost, Route("confirmar")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Confirmar(ConfirmarReservaModel model)
        {
            if (model == null)
                return new HttpStatusCodeResult(400, "La solicitud es inválida.");

            model.UsuarioId = User.Identity.IsAuthenticated
                ? User.Identity.Name
                : model.UsuarioId;

            if (!ModelState.IsValid)
                return new HttpStatusCodeResult(400, "Los datos de los pasajeros son inválidos.");

            var service = new ReservaService(() => new EfUnitOfWork());
            var resultado = await service.ConfirmarAsync(model);

            if (!resultado.IsSuccess)
                return new HttpStatusCodeResult(resultado.StatusCode, resultado.Message);

            return Json(new { ok = true, reservaId = resultado.ReservaId });
        }

        /// <summary>
        /// DELETE: Cancelar una reserva
        /// </summary>
        [HttpDelete, Route("{reservaId}")]
        [Authorize]
        public async Task<JsonResult> CancelarReserva(int reservaId)
        {
            try
            {
                await Task.Delay(0);

                var usuarioId = User.Identity.Name;
                var service = new ReservaService(() => new EfUnitOfWork());
                var resultado = await service.CancelarReservaAsync(reservaId, usuarioId);

                if (!resultado.IsSuccess)
                {
                    Response.StatusCode = resultado.StatusCode;
                    return Json(new { ok = false, mensaje = resultado.Message });
                }

                return Json(new { ok = true, mensaje = "Reserva cancelada correctamente", reservaId = reservaId });
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { ok = false, mensaje = "Error al cancelar: " + ex.Message });
            }
        }
    }
}
