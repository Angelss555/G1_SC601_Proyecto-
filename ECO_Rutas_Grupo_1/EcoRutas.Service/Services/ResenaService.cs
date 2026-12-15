using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using EcoRutas.Data.Entities;
using EcoRutas.Service.Interfaces;
using EcoRutas.Service.Models;

// Persona 3 — Valeria Calvo Chaves
// Lógica de reseñas que estaba dentro del ResenaController de Persona 1, movida a la capa
// Service para que el controlador solo traduzca resultados a códigos HTTP.
namespace EcoRutas.Service.Services
{
    public class ResenaService
    {
        private readonly Func<IUnitOfWork> _unitOfWorkFactory;

        public ResenaService(Func<IUnitOfWork> unitOfWorkFactory)
        {
            _unitOfWorkFactory = unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));
        }

        public async Task<List<ResenaModel>> ListarAsync(bool publicadas, int? tourId)
        {
            using (var unitOfWork = _unitOfWorkFactory())
            {
                var consulta = unitOfWork.Repository<Resena>().Query()
                    .Where(r => r.Publicada == publicadas);

                if (tourId.HasValue)
                    consulta = consulta.Where(r => r.TourId == tourId.Value);

                return await Proyectar(consulta.OrderByDescending(r => r.Fecha)).ToListAsync();
            }
        }

        // Una reseña sin publicar solo la ven el administrador y su autor.
        // A cualquier otra persona se le responde 404 y no 403, para no revelar que existe.
        public async Task<ResultadoOperacion<ResenaModel>> ObtenerAsync(int resenaId, string usuarioId, bool esAdministrador)
        {
            using (var unitOfWork = _unitOfWorkFactory())
            {
                var resena = await unitOfWork.Repository<Resena>().Query()
                    .Where(r => r.ResenaId == resenaId)
                    .Select(r => new { r.UsuarioId, r.Publicada })
                    .SingleOrDefaultAsync();

                var puedeVerla = resena != null &&
                    (resena.Publicada || esAdministrador || resena.UsuarioId == usuarioId);

                if (!puedeVerla)
                    return ResultadoOperacion<ResenaModel>.Error(ResultadoOperacion.CodigoNoEncontrado, "La reseña no existe.");

                var modelo = await Proyectar(unitOfWork.Repository<Resena>().Query()
                    .Where(r => r.ResenaId == resenaId)).SingleAsync();

                return ResultadoOperacion<ResenaModel>.Ok(modelo);
            }
        }

        public async Task<ResultadoOperacion<ResenaModel>> CrearAsync(string usuarioId, CrearResenaModel datos)
        {
            if (datos == null || string.IsNullOrWhiteSpace(usuarioId))
                return ResultadoOperacion<ResenaModel>.Error(ResultadoOperacion.CodigoDatosInvalidos, "La reseña no es válida.");

            using (var unitOfWork = _unitOfWorkFactory())
            {
                // El tour puede haberse inactivado después de la salida; eso no debe
                // impedir que un pasajero que asistió publique su reseña.
                var tourExiste = await unitOfWork.Repository<Tour>().Query()
                    .AnyAsync(t => t.TourId == datos.TourId);
                if (!tourExiste)
                    return ResultadoOperacion<ResenaModel>.Error(ResultadoOperacion.CodigoNoEncontrado, "El tour indicado no existe.");

                // La base tiene un índice único (UsuarioId, TourId). Se verifica antes para
                // responder un 409 claro en vez de dejar que explote la base de datos.
                var yaExiste = await unitOfWork.Repository<Resena>().Query()
                    .AnyAsync(r => r.UsuarioId == usuarioId && r.TourId == datos.TourId);
                if (yaExiste)
                    return ResultadoOperacion<ResenaModel>.Error(ResultadoOperacion.CodigoConflicto, "Ya registró una reseña para este tour.");

                var elegibilidad = await VerificarElegibilidadAsync(unitOfWork, usuarioId, datos.TourId);
                if (!elegibilidad.Exito)
                    return ResultadoOperacion<ResenaModel>.Error(elegibilidad.CodigoEstado, elegibilidad.Mensaje);

                var resena = new Resena
                {
                    UsuarioId = usuarioId,
                    TourId = datos.TourId,
                    Calificacion = datos.Calificacion,
                    Comentario = datos.Comentario.Trim(),
                    Fecha = DateTime.Now,
                    Publicada = false // toda reseña entra a moderación
                };

                unitOfWork.Repository<Resena>().Add(resena);
                await unitOfWork.SaveChangesAsync();

                var modelo = await Proyectar(unitOfWork.Repository<Resena>().Query()
                    .Where(r => r.ResenaId == resena.ResenaId)).SingleAsync();
                return ResultadoOperacion<ResenaModel>.Ok(modelo);
            }
        }

        public async Task<ResultadoOperacion<ResenaModel>> ModerarAsync(int resenaId, bool publicada)
        {
            using (var unitOfWork = _unitOfWorkFactory())
            {
                var resena = await unitOfWork.Repository<Resena>().FindAsync(resenaId);
                if (resena == null)
                    return ResultadoOperacion<ResenaModel>.Error(ResultadoOperacion.CodigoNoEncontrado, "La reseña no existe.");

                resena.Publicada = publicada;
                await unitOfWork.SaveChangesAsync();

                var modelo = await Proyectar(unitOfWork.Repository<Resena>().Query()
                    .Where(r => r.ResenaId == resenaId)).SingleAsync();
                return ResultadoOperacion<ResenaModel>.Ok(modelo);
            }
        }

        // Solo puede reseñar quien tenga un pase vigente marcado como asistido,
        // y una vez finalizada la salida (fecha/hora + duración del tour).
        // Una reservación para una salida que aún no termina responde 409;
        // sin participación registrada responde 403.
        protected virtual async Task<ResultadoOperacion> VerificarElegibilidadAsync(IUnitOfWork unitOfWork, string usuarioId, int tourId)
        {
            var ahora = DateTime.Now;
            var pasesVigentesDelTour = unitOfWork.Repository<Pase>().Query()
                .Where(p => p.DetalleReserva.Reserva.UsuarioId == usuarioId
                            && p.DetalleReserva.Salida.TourId == tourId
                            && p.DetalleReserva.EstadoDetalleReservaId != EstadoDetalleReserva.CanceladaId
                            && !p.Anulado);

            var asistioASalidaFinalizada = await pasesVigentesDelTour.AnyAsync(p =>
                p.Asistio && DbFunctions.AddMinutes(
                    p.DetalleReserva.Salida.FechaHora,
                    p.DetalleReserva.Salida.Tour.DuracionMinutos) <= ahora);

            if (asistioASalidaFinalizada)
                return ResultadoOperacion.Ok();

            var tieneSalidaAunNoFinalizada = await pasesVigentesDelTour.AnyAsync(p =>
                DbFunctions.AddMinutes(
                    p.DetalleReserva.Salida.FechaHora,
                    p.DetalleReserva.Salida.Tour.DuracionMinutos) > ahora);

            if (tieneSalidaAunNoFinalizada)
                return ResultadoOperacion.Conflicto("La salida todavía no ha finalizado. Podrá reseñar el tour cuando termine.");

            return ResultadoOperacion.Prohibido("Solo puede reseñar un tour después de asistir a una salida con un pase vigente marcado como asistido.");
        }

        private static IQueryable<ResenaModel> Proyectar(IQueryable<Resena> consulta)
        {
            return consulta.Select(r => new ResenaModel
            {
                ResenaId = r.ResenaId,
                TourId = r.TourId,
                TourNombre = r.Tour.Nombre,
                Calificacion = r.Calificacion,
                Comentario = r.Comentario,
                Fecha = r.Fecha,
                Publicada = r.Publicada,
                Autor = r.Usuario.NombreCompleto
            });
        }
    }
}
