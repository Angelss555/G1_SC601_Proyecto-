using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using EcoRutas.Data.Entities;
using EcoRutas.Service.Interfaces;

// Persona 1 — Ángel (diseño original del Dashboard).
// Ajuste de integración (Persona 3, Valeria): la versión original usaba propiedades que no
// existen (unitOfWork.Reservas, Salida.FechaHoraInicio, Salida.Cupos) y dependía de
// EcoRutas.Repository, lo que crea una referencia circular (Repository ya depende de Service).
// Se conservaron los mismos métodos y DTOs para que la vista del Dashboard no cambie.
namespace EcoRutas.Service.Services
{
    public class DashboardService
    {
        private static readonly CultureInfo Cultura = new CultureInfo("es-CR");
        private readonly Func<IUnitOfWork> _unitOfWorkFactory;

        public DashboardService(Func<IUnitOfWork> unitOfWorkFactory)
        {
            _unitOfWorkFactory = unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));
        }

        public async Task<DashboardEstadisticasModel> ObtenerEstadisticasAsync()
        {
            using (var unitOfWork = _unitOfWorkFactory())
            {
                var ahora = DateTime.Now;
                var hace30Dias = ahora.AddDays(-30);

                var reservas = unitOfWork.Repository<Reserva>().Query();
                var detallesVigentes = unitOfWork.Repository<DetalleReserva>().Query()
                    .Where(d => d.EstadoDetalleReservaId != EstadoDetalleReserva.CanceladaId);
                var salidas = unitOfWork.Repository<Salida>().Query();
                var resenas = unitOfWork.Repository<Resena>().Query();

                return new DashboardEstadisticasModel
                {
                    TotalReservas = await reservas.CountAsync(),
                    TotalReservasUltimoMes = await reservas.CountAsync(r => r.FechaReserva >= hace30Dias),
                    TotalIngresos = await detallesVigentes
                        .SumAsync(d => (decimal?)(d.CantidadPasajeros * d.PrecioPorPersona)) ?? 0m,
                    IngresosUltimoMes = await detallesVigentes
                        .Where(d => d.Reserva.FechaReserva >= hace30Dias)
                        .SumAsync(d => (decimal?)(d.CantidadPasajeros * d.PrecioPorPersona)) ?? 0m,
                    TotalSalidas = await salidas.CountAsync(),
                    SalidasActivas = await salidas.CountAsync(s =>
                        s.FechaHora > ahora && s.EstadoId == Estado.ActivoId && s.CuposDisponibles > 0),
                    TotalUsuarios = await unitOfWork.Repository<ApplicationUser>().Query().CountAsync(),
                    TotalResenas = await resenas.CountAsync(),
                    TotalResenasPublicadas = await resenas.CountAsync(r => r.Publicada),
                    CalificacionPromedio = Math.Round(await resenas.Where(r => r.Publicada)
                        .AverageAsync(r => (double?)r.Calificacion) ?? 0d, 2),
                    FechaActualizacion = ahora
                };
            }
        }

        public async Task<List<GraficoReservasPorDiaModel>> ObtenerGraficoReservasPorDiaAsync()
        {
            using (var unitOfWork = _unitOfWorkFactory())
            {
                var desde = DateTime.Today.AddDays(-6);

                // EF6 no traduce ".Date" a SQL: se traen solo las fechas y se agrupa en memoria.
                var fechas = await unitOfWork.Repository<Reserva>().Query()
                    .Where(r => r.FechaReserva >= desde)
                    .Select(r => r.FechaReserva)
                    .ToListAsync();

                return Enumerable.Range(0, 7)
                    .Select(i => desde.AddDays(i))
                    .Select(dia => new GraficoReservasPorDiaModel
                    {
                        Fecha = dia.ToString("yyyy-MM-dd"),
                        Dia = dia.ToString("dddd", Cultura),
                        Cantidad = fechas.Count(f => f.Date == dia)
                    })
                    .ToList();
            }
        }

        public async Task<List<GraficoIngresosPorMesModel>> ObtenerGraficoIngresosPorMesAsync()
        {
            using (var unitOfWork = _unitOfWorkFactory())
            {
                var primerMes = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-11);

                var movimientos = await unitOfWork.Repository<DetalleReserva>().Query()
                    .Where(d => d.EstadoDetalleReservaId != EstadoDetalleReserva.CanceladaId
                             && d.Reserva.FechaReserva >= primerMes)
                    .Select(d => new { d.Reserva.FechaReserva, Monto = d.CantidadPasajeros * d.PrecioPorPersona })
                    .ToListAsync();

                return Enumerable.Range(0, 12)
                    .Select(i => primerMes.AddMonths(i))
                    .Select(mes => new GraficoIngresosPorMesModel
                    {
                        Mes = mes.ToString("MMM yyyy", Cultura),
                        Ingresos = movimientos
                            .Where(m => m.FechaReserva.Year == mes.Year && m.FechaReserva.Month == mes.Month)
                            .Sum(m => m.Monto)
                    })
                    .ToList();
            }
        }

        public async Task<List<GraficoCalificacionesModel>> ObtenerGraficoCalificacionesAsync()
        {
            using (var unitOfWork = _unitOfWorkFactory())
            {
                var calificaciones = await unitOfWork.Repository<Resena>().Query()
                    .Where(r => r.Publicada)
                    .Select(r => r.Calificacion)
                    .ToListAsync();

                var total = calificaciones.Count;

                return Enumerable.Range(1, 5)
                    .Select(estrellas =>
                    {
                        var cantidad = calificaciones.Count(c => c == estrellas);
                        return new GraficoCalificacionesModel
                        {
                            Calificacion = estrellas,
                            Cantidad = cantidad,
                            Porcentaje = total == 0 ? 0 : Math.Round(cantidad * 100.0 / total, 2)
                        };
                    })
                    .ToList();
            }
        }

        public async Task<List<TourMasReservadoModel>> ObtenerToursMasReservadosAsync(int top = 5)
        {
            if (top < 1) top = 1;
            if (top > 20) top = 20;

            using (var unitOfWork = _unitOfWorkFactory())
            {
                return await unitOfWork.Repository<DetalleReserva>().Query()
                    .Where(d => d.EstadoDetalleReservaId != EstadoDetalleReserva.CanceladaId)
                    .GroupBy(d => new { d.Salida.TourId, d.Salida.Tour.Nombre })
                    .Select(g => new TourMasReservadoModel
                    {
                        TourId = g.Key.TourId,
                        NombreTour = g.Key.Nombre,
                        TotalReservas = g.Count(),
                        TotalPasajeros = g.Sum(x => x.CantidadPasajeros),
                        IngresoTotal = g.Sum(x => x.CantidadPasajeros * x.PrecioPorPersona)
                    })
                    .OrderByDescending(x => x.TotalPasajeros)
                    .Take(top)
                    .ToListAsync();
            }
        }
    }

    // DTOs del Dashboard (sin cambios respecto al diseño de Persona 1)
    public class DashboardEstadisticasModel
    {
        public int TotalReservas { get; set; }
        public int TotalReservasUltimoMes { get; set; }
        public decimal TotalIngresos { get; set; }
        public decimal IngresosUltimoMes { get; set; }
        public int TotalSalidas { get; set; }
        public int SalidasActivas { get; set; }
        public int TotalUsuarios { get; set; }
        public int TotalResenas { get; set; }
        public int TotalResenasPublicadas { get; set; }
        public double CalificacionPromedio { get; set; }
        public DateTime FechaActualizacion { get; set; }
    }

    public class GraficoReservasPorDiaModel
    {
        public string Fecha { get; set; }
        public string Dia { get; set; }
        public int Cantidad { get; set; }
    }

    public class GraficoIngresosPorMesModel
    {
        public string Mes { get; set; }
        public decimal Ingresos { get; set; }
    }

    public class GraficoCalificacionesModel
    {
        public int Calificacion { get; set; }
        public int Cantidad { get; set; }
        public double Porcentaje { get; set; }
    }

    public class TourMasReservadoModel
    {
        public int TourId { get; set; }
        public string NombreTour { get; set; }
        public int TotalReservas { get; set; }
        public int TotalPasajeros { get; set; }
        public decimal IngresoTotal { get; set; }
    }
}
