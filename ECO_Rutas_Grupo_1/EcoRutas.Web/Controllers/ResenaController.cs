using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using EcoRutas.Data.Entities;
using EcoRutas.Repository;

namespace EcoRutas.Web.Controllers
{
    /// <summary>
    /// API para la gestión de reseñas - Persona 1: Web API y Dashboard
    /// </summary>
    [RoutePrefix("api/resenas")]
    public class ResenaController : Controller
    {
        private readonly EfUnitOfWork _unitOfWork;

        public ResenaController()
        {
            _unitOfWork = new EfUnitOfWork();
        }

        /// <summary>
        /// GET: Obtener todas las reseñas publicadas o filtrar por tour
        /// </summary>
        [HttpGet, Route("")]
        public async Task<JsonResult> ObtenerResenas(int? tourId = null)
        {
            try
            {
                await Task.Delay(0); // Simular operación asincrónica

                var resenas = _unitOfWork.Resenas
                    .GetAll()
                    .Where(r => r.Publicada);

                if (tourId.HasValue)
                    resenas = resenas.Where(r => r.TourId == tourId);

                var resultado = resenas
                    .OrderByDescending(r => r.Fecha)
                    .Select(r => new
                    {
                        r.ResenaId,
                        r.TourId,
                        r.Calificacion,
                        r.Comentario,
                        r.Fecha,
                        UsuarioNombre = r.Usuario != null ? r.Usuario.UserName : "Anónimo"
                    })
                    .ToList();

                return Json(new { ok = true, data = resultado }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { ok = false, mensaje = "Error al obtener reseñas: " + ex.Message });
            }
        }

        /// <summary>
        /// GET: Obtener una reseña por ID
        /// </summary>
        [HttpGet, Route("{resenaId}")]
        public async Task<JsonResult> ObtenerResena(int resenaId)
        {
            try
            {
                await Task.Delay(0);

                var resena = _unitOfWork.Resenas
                    .GetAll()
                    .FirstOrDefault(r => r.ResenaId == resenaId);

                if (resena == null)
                {
                    Response.StatusCode = 404;
                    return Json(new { ok = false, mensaje = "Reseña no encontrada" });
                }

                return Json(new
                {
                    ok = true,
                    data = new
                    {
                        resena.ResenaId,
                        resena.TourId,
                        resena.Calificacion,
                        resena.Comentario,
                        resena.Fecha,
                        resena.Publicada,
                        UsuarioNombre = resena.Usuario != null ? resena.Usuario.UserName : "Anónimo"
                    }
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { ok = false, mensaje = "Error: " + ex.Message });
            }
        }

        /// <summary>
        /// PUT: Moderar reseña (publicar/no publicar) - Solo administrador
        /// </summary>
        [HttpPut, Route("{resenaId}")]
        [Authorize(Roles = "Admin")]
        public async Task<JsonResult> ModeracionResena(int resenaId, bool publicada)
        {
            try
            {
                await Task.Delay(0);

                var resena = _unitOfWork.Resenas
                    .GetAll()
                    .FirstOrDefault(r => r.ResenaId == resenaId);

                if (resena == null)
                {
                    Response.StatusCode = 404;
                    return Json(new { ok = false, mensaje = "Reseña no encontrada" });
                }

                resena.Publicada = publicada;
                _unitOfWork.Resenas.Update(resena);
                _unitOfWork.Commit();

                return Json(new
                {
                    ok = true,
                    mensaje = "Reseña " + (publicada ? "publicada" : "despublicada") + " correctamente",
                    data = new { resena.ResenaId, resena.Publicada }
                });
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { ok = false, mensaje = "Error al moderar: " + ex.Message });
            }
        }

        /// <summary>
        /// POST: Crear nueva reseña
        /// </summary>
        [HttpPost, Route("")]
        [Authorize]
        public async Task<JsonResult> CrearResena(int tourId, int calificacion, string comentario)
        {
            try
            {
                await Task.Delay(0);

                if (calificacion < 1 || calificacion > 5)
                {
                    Response.StatusCode = 400;
                    return Json(new { ok = false, mensaje = "La calificación debe estar entre 1 y 5" });
                }

                if (string.IsNullOrWhiteSpace(comentario) || comentario.Length > 1000)
                {
                    Response.StatusCode = 400;
                    return Json(new { ok = false, mensaje = "El comentario es requerido y no debe exceder 1000 caracteres" });
                }

                var resena = new Resena
                {
                    UsuarioId = User.Identity.Name,
                    TourId = tourId,
                    Calificacion = calificacion,
                    Comentario = comentario,
                    Publicada = false,
                    Fecha = DateTime.Now
                };

                _unitOfWork.Resenas.Add(resena);
                _unitOfWork.Commit();

                return Json(new
                {
                    ok = true,
                    mensaje = "Reseña creada exitosamente. Será publicada después de la moderación.",
                    resenaId = resena.ResenaId
                });
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { ok = false, mensaje = "Error al crear reseña: " + ex.Message });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _unitOfWork?.Dispose();
            base.Dispose(disposing);
        }
    }
}
