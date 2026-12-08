using System;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using EcoRutas.Data.Entities;
using EcoRutas.Service.Interfaces;
using EcoRutas.Service.Models;

// Persona 3 — Valeria Calvo Chaves (avance final: seguridad y control de acceso)
namespace EcoRutas.Service.Services
{
    // Comprueba la pertenencia de un recurso antes de dejar que el controlador lo use.
    // Se consulta solo el dueño (una columna) y no la entidad completa: es una
    // verificación barata que se puede hacer en cada solicitud.
    public class AutorizacionRecursosService : IAutorizacionRecursosService
    {
        private readonly Func<IUnitOfWork> _unitOfWorkFactory;

        public AutorizacionRecursosService(Func<IUnitOfWork> unitOfWorkFactory)
        {
            _unitOfWorkFactory = unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));
        }

        public async Task<ResultadoOperacion> VerificarReservaDelAsociadoAsync(int reservaId, string usuarioId)
        {
            if (reservaId <= 0)
                return ResultadoOperacion.DatosInvalidos("El identificador de la reserva no es válido.");

            using (var unitOfWork = _unitOfWorkFactory())
            {
                var reserva = await unitOfWork.Repository<Reserva>().Query()
                    .Where(r => r.ReservaId == reservaId)
                    .Select(r => new { r.UsuarioId })
                    .SingleOrDefaultAsync();

                return Evaluar(reserva == null ? null : reserva.UsuarioId, usuarioId,
                    "La reserva no existe.",
                    "La reserva pertenece a otro asociado.");
            }
        }

        public async Task<ResultadoOperacion> VerificarDetalleDelAsociadoAsync(int detalleReservaId, string usuarioId)
        {
            if (detalleReservaId <= 0)
                return ResultadoOperacion.DatosInvalidos("El identificador del detalle no es válido.");

            using (var unitOfWork = _unitOfWorkFactory())
            {
                var detalle = await unitOfWork.Repository<DetalleReserva>().Query()
                    .Where(d => d.DetalleReservaId == detalleReservaId)
                    .Select(d => new { d.Reserva.UsuarioId })
                    .SingleOrDefaultAsync();

                return Evaluar(detalle == null ? null : detalle.UsuarioId, usuarioId,
                    "El detalle de reserva no existe.",
                    "El detalle pertenece a una reserva de otro asociado.");
            }
        }

        public async Task<ResultadoOperacion> VerificarSalidaDelGuiaAsync(int salidaId, string guiaId)
        {
            if (salidaId <= 0)
                return ResultadoOperacion.DatosInvalidos("El identificador de la salida no es válido.");

            using (var unitOfWork = _unitOfWorkFactory())
            {
                var salida = await unitOfWork.Repository<Salida>().Query()
                    .Where(s => s.SalidaId == salidaId)
                    .Select(s => new { s.GuiaId })
                    .SingleOrDefaultAsync();

                return Evaluar(salida == null ? null : salida.GuiaId, guiaId,
                    "La salida no existe.",
                    "La salida está asignada a otro guía.");
            }
        }

        // Regla común: primero se pregunta si existe (404) y después de quién es (403).
        private static ResultadoOperacion Evaluar(string duenoId, string usuarioId, string mensajeNoExiste, string mensajeAjeno)
        {
            if (string.IsNullOrWhiteSpace(usuarioId))
                return ResultadoOperacion.Prohibido("No se pudo identificar al usuario de la sesión.");

            if (duenoId == null)
                return ResultadoOperacion.NoEncontrado(mensajeNoExiste);

            if (!string.Equals(duenoId, usuarioId, StringComparison.Ordinal))
                return ResultadoOperacion.Prohibido(mensajeAjeno);

            return ResultadoOperacion.Ok();
        }
    }
}
