
using System;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Threading.Tasks;
using EcoRutas.Data.Entities;
using EcoRutas.Service.Interfaces;
using EcoRutas.Service.Models;
// Ángel Felipe Rodríguez Vargas

namespace EcoRutas.Service.Services
{
    // Clase que implementa la lógica de negocio para la gestión de reservas.
    public class ReservaService : IReservaService
    {
        private readonly Func<IUnitOfWork> _unitOfWorkFactory;

        public ReservaService(Func<IUnitOfWork> unitOfWorkFactory)
        {
            _unitOfWorkFactory = unitOfWorkFactory
                ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));
        }

        public async Task<ReservaResult> ConfirmarAsync(ConfirmarReservaModel model)
        {
            if (model == null ||
                string.IsNullOrWhiteSpace(model.UsuarioId) ||
                model.Salidas == null ||
                model.Salidas.Count == 0)
            {
                return ReservaResult.BadRequest("El carrito no contiene salidas.");
            }

            foreach (var item in model.Salidas)
            {
                if (item == null || item.SalidaId <= 0 ||
                    item.Pasajeros == null ||
                    item.Pasajeros.Count < 1 ||
                    item.Pasajeros.Count > 6)
                {
                    return ReservaResult.BadRequest(
                        "Cada salida debe tener entre 1 y 6 pasajeros.");
                }

                if (item.Pasajeros.Any(p =>
                    p == null ||
                    string.IsNullOrWhiteSpace(p.NombreCompleto) ||
                    string.IsNullOrWhiteSpace(p.Identificacion) ||
                    p.NombreCompleto.Trim().Length > 120 ||
                    p.Identificacion.Trim().Length > 30))
                {
                    return ReservaResult.BadRequest(
                        "Todos los pasajeros deben incluir un nombre e identificación válidos.");
                }
            }

            if (model.Salidas.Select(s => s.SalidaId).Distinct().Count()
                != model.Salidas.Count)
            {
                return ReservaResult.BadRequest(
                    "No se puede repetir una salida en la misma reserva.");
            }

            for (var intento = 1; intento <= 3; intento++)
            {
                using (var unitOfWork = _unitOfWorkFactory())
                using (var transaction = unitOfWork.BeginTransaction())
                {
                    try
                    {
                        var ids = model.Salidas.Select(s => s.SalidaId).ToList();

                        var salidas = await unitOfWork.Repository<Salida>().Query()
                            .Include(s => s.Tour)
                            .Where(s => ids.Contains(s.SalidaId))
                            .ToListAsync();

                        foreach (var item in model.Salidas)
                        {
                            var salida = salidas.SingleOrDefault(
                                s => s.SalidaId == item.SalidaId);

                            if (salida == null ||
                                salida.EstadoId != Estado.ActivoId ||
                                salida.Tour == null ||
                                salida.Tour.EstadoId != Estado.ActivoId ||
                                salida.FechaHora <= DateTime.Now ||
                                salida.ListaCerrada)
                            {
                                return ReservaResult.Conflict(
                                    "La salida no está disponible, está inactiva o ya ocurrió.");
                            }

                            if (salida.CuposDisponibles < item.Pasajeros.Count)
                            {
                                return ReservaResult.Conflict(
                                    "La salida '" + salida.Tour.Nombre +
                                    "' no tiene cupos suficientes.");
                            }
                        }

                        var reserva = new Reserva
                        {
                            UsuarioId = model.UsuarioId,
                            FechaReserva = DateTime.Now
                        };

                        unitOfWork.Repository<Reserva>().Add(reserva);

                        foreach (var item in model.Salidas)
                        {
                            var salida = salidas.Single(
                                s => s.SalidaId == item.SalidaId);

                            salida.CuposDisponibles -= item.Pasajeros.Count;

                            var detalle = new DetalleReserva
                            {
                                Salida = salida,
                                Reserva = reserva,
                                EstadoDetalleReservaId =
                                    EstadoDetalleReserva.ConfirmadaId,
                                CantidadPasajeros = item.Pasajeros.Count,
                                PrecioPorPersona = salida.PrecioPorPersona
                            };

                            unitOfWork.Repository<DetalleReserva>().Add(detalle);

                            foreach (var pasajero in item.Pasajeros)
                            {
                                unitOfWork.Repository<Pase>().Add(new Pase
                                {
                                    DetalleReserva = detalle,
                                    CodigoPase = Guid.NewGuid().ToString("N"),
                                    NombrePasajero = pasajero.NombreCompleto.Trim(),
                                    Identificacion = pasajero.Identificacion.Trim()
                                });
                            }
                        }

                        await unitOfWork.SaveChangesAsync();

                        transaction.Commit();

                        return ReservaResult.Success(reserva.ReservaId);
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        transaction.Rollback();

                        if (intento == 3)
                        {
                            return ReservaResult.Conflict(
                                "La disponibilidad cambió. Intente nuevamente.");
                        }
                    }
                }
            }

            return ReservaResult.Conflict(
                "No fue posible confirmar la reserva.");
        }

        /// <summary>
        /// Obtiene todas las reservas del usuario - Persona 1: Web API y Dashboard
        /// </summary>
        public async Task<ReservaListResult> ObtenerReservasUsuarioAsync(string usuarioId)
        {
            return await Task.Run(() =>
            {
                using (var unitOfWork = _unitOfWorkFactory())
                {
                    var reservas = unitOfWork.Repository<Reserva>().Query()
                        .Where(r => r.UsuarioId == usuarioId)
                        .Include(r => r.Detalles)
                        .Include("Detalles.Salida.Tour")
                        .OrderByDescending(r => r.FechaReserva)
                        .Select(r => new
                        {
                            r.ReservaId,
                            r.FechaReserva,
                            TotalDetalles = r.Detalles.Count,
                            TotalPasajeros = r.Detalles.Sum(d => d.CantidadPasajeros),
                            Monto = r.Detalles.Sum(d => d.CantidadPasajeros * d.PrecioPorPersona)
                        })
                        .ToList();

                    return ReservaListResult.Success(reservas);
                }
            });
        }

        /// <summary>
        /// Obtiene el detalle completo de una reserva específica
        /// </summary>
        public async Task<ReservaDetalleResult> ObtenerDetalleReservaAsync(int reservaId, string usuarioId)
        {
            return await Task.Run(() =>
            {
                using (var unitOfWork = _unitOfWorkFactory())
                {
                    var reserva = unitOfWork.Repository<Reserva>().Query()
                        .Where(r => r.ReservaId == reservaId && r.UsuarioId == usuarioId)
                        .Include(r => r.Detalles)
                        .Include("Detalles.Salida.Tour")
                        .FirstOrDefault();

                    if (reserva == null)
                        return ReservaDetalleResult.NotFound("Reserva no encontrada");

                    var detalle = new
                    {
                        reserva.ReservaId,
                        reserva.FechaReserva,
                        TotalPasajeros = reserva.Detalles.Sum(d => d.CantidadPasajeros),
                        Monto = reserva.Detalles.Sum(d => d.CantidadPasajeros * d.PrecioPorPersona),
                        Detalles = reserva.Detalles.Select(d => new
                        {
                            d.DetalleReservaId,
                            d.SalidaId,
                            TourNombre = d.Salida?.Tour?.Nombre,
                            d.CantidadPasajeros,
                            d.PrecioPorPersona,
                            Subtotal = d.CantidadPasajeros * d.PrecioPorPersona,
                            d.EstadoDetalleReservaId
                        })
                    };

                    return ReservaDetalleResult.Success(detalle);
                }
            });
        }

        /// <summary>
        /// Cancela una reserva (disponible hasta 48 horas antes)
        /// </summary>
        public async Task<ReservaResult> CancelarReservaAsync(int reservaId, string usuarioId)
        {
            return await Task.Run(async () =>
            {
                using (var unitOfWork = _unitOfWorkFactory())
                using (var transaction = unitOfWork.BeginTransaction())
                {
                    try
                    {
                        var reserva = unitOfWork.Repository<Reserva>().Query()
                            .Where(r => r.ReservaId == reservaId && r.UsuarioId == usuarioId)
                            .Include(r => r.Detalles)
                            .Include("Detalles.Salida")
                            .FirstOrDefault();

                        if (reserva == null)
                            return ReservaResult.NotFound("Reserva no encontrada");

                        // Validar si hay detalles cancelados o si es muy tarde para cancelar
                        if (reserva.Detalles.Any(d => d.EstadoDetalleReservaId == EstadoDetalleReserva.CanceladaId))
                            return ReservaResult.Conflict("Esta reserva ya fue cancelada");

                        // Verificar que sea antes de 48 horas de la salida
                        var proximaSalida = reserva.Detalles.Min(d => d.Salida?.FechaHora);
                        if (proximaSalida.HasValue && (proximaSalida.Value - DateTime.Now).TotalHours < 48)
                            return ReservaResult.Conflict("No puede cancelar una reserva con menos de 48 horas antes de la salida");

                        // Cancelar detalles y liberar cupos
                        foreach (var detalle in reserva.Detalles)
                        {
                            detalle.EstadoDetalleReservaId = EstadoDetalleReserva.CanceladaId;
                            detalle.Salida.CuposDisponibles += detalle.CantidadPasajeros;
                            unitOfWork.Repository<DetalleReserva>().Update(detalle);
                        }

                        await unitOfWork.SaveChangesAsync();
                        transaction.Commit();
                        return ReservaResult.Success(reservaId);
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return ReservaResult.BadRequest("Error al cancelar: " + ex.Message);
                    }
                }
            });
        }
    }

    // Clase que representa el resultado de la operación de reserva.
    public class ReservaResult
    {
        public bool IsSuccess { get; private set; }
        public int StatusCode { get; private set; }
        public string Message { get; private set; }
        public int ReservaId { get; private set; }
        public object Data { get; private set; }

        public static ReservaResult Success(int id) { return new ReservaResult { IsSuccess = true, StatusCode = 201, ReservaId = id }; }
        public static ReservaResult BadRequest(string message) { return new ReservaResult { StatusCode = 400, Message = message }; }
        public static ReservaResult Conflict(string message) { return new ReservaResult { StatusCode = 409, Message = message }; }
        public static ReservaResult NotFound(string message) { return new ReservaResult { StatusCode = 404, Message = message }; }
    }

    public class ReservaListResult
    {
        public bool IsSuccess { get; private set; }
        public int StatusCode { get; private set; }
        public string Message { get; private set; }
        public object Data { get; private set; }

        public static ReservaListResult Success(object data) { return new ReservaListResult { IsSuccess = true, StatusCode = 200, Data = data }; }
        public static ReservaListResult BadRequest(string message) { return new ReservaListResult { StatusCode = 400, Message = message }; }
        public static ReservaListResult NotFound(string message) { return new ReservaListResult { StatusCode = 404, Message = message }; }
    }

    public class ReservaDetalleResult
    {
        public bool IsSuccess { get; private set; }
        public int StatusCode { get; private set; }
        public string Message { get; private set; }
        public object Data { get; private set; }

        public static ReservaDetalleResult Success(object data) { return new ReservaDetalleResult { IsSuccess = true, StatusCode = 200, Data = data }; }
        public static ReservaDetalleResult BadRequest(string message) { return new ReservaDetalleResult { StatusCode = 400, Message = message }; }
        public static ReservaDetalleResult NotFound(string message) { return new ReservaDetalleResult { StatusCode = 404, Message = message }; }
    }
}
