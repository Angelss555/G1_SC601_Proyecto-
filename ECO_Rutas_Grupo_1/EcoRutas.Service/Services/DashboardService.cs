using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EcoRutas.Repository;

namespace EcoRutas.Service.Services
{
    /// <summary>
    /// Service para la gestión del Dashboard con estadísticas
    /// Persona 1: Web API y Dashboard
    /// </summary>
    public class DashboardService
    {
        private readonly Func<EfUnitOfWork> _unitOfWorkFactory;

        public DashboardService(Func<EfUnitOfWork> unitOfWorkFactory)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
        }

        /// <summary>
        /// Obtiene las estadísticas generales del dashboard
        /// </summary>
        public async Task<DashboardEstadisticasModel> ObtenerEstadisticasAsync()
        {
            return await Task.Run(() =>
            {
                using (var unitOfWork = _unitOfWorkFactory())
                {
                    var ahora = DateTime.Now;
                    var hace30Dias = ahora.AddDays(-30);
                    var hace7Dias = ahora.AddDays(-7);

                    var totalReservas = unitOfWork.Reservas.GetAll().Count();
                    var totalReservasUltimoMes = unitOfWork.Reservas
                        .GetAll()
                        .Count(r => r.FechaReserva >= hace30Dias);

                    var totalIngresos = unitOfWork.DetallesReserva
                        .GetAll()
                        .Sum(d => d.CantidadPasajeros * d.PrecioPorPersona);

                    var ingresosUltimoMes = unitOfWork.DetallesReserva
                        .GetAll()
                        .Where(d => d.Reserva.FechaReserva >= hace30Dias)
                        .Sum(d => d.CantidadPasajeros * d.PrecioPorPersona);

                    var totalSalidas = unitOfWork.Salidas.GetAll().Count();
                    var salidasActivas = unitOfWork.Salidas
                        .GetAll()
                        .Count(s => s.FechaHoraInicio > ahora && s.Cupos > 0);

                    var totalUsuarios = unitOfWork.Users.GetAll().Count();
                    var totalResenas = unitOfWork.Resenas.GetAll().Count();
                    var totalResenasPublicadas = unitOfWork.Resenas
                        .GetAll()
                        .Count(r => r.Publicada);

                    var calificacionPromedio = unitOfWork.Resenas
                        .GetAll()
                        .Where(r => r.Publicada)
                        .Average(r => (double?)r.Calificacion) ?? 0;

                    return new DashboardEstadisticasModel
                    {
                        TotalReservas = totalReservas,
                        TotalReservasUltimoMes = totalReservasUltimoMes,
                        TotalIngresos = totalIngresos,
                        IngresosUltimoMes = ingresosUltimoMes,
                        TotalSalidas = totalSalidas,
                        SalidasActivas = salidasActivas,
                        TotalUsuarios = totalUsuarios,
                        TotalResenas = totalResenas,
                        TotalResenasPublicadas = totalResenasPublicadas,
                        CalificacionPromedio = Math.Round(calificacionPromedio, 2),
                        FechaActualizacion = DateTime.Now
                    };
                }
            });
        }

        /// <summary>
        /// Obtiene datos para gráfico de reservas por día (últimos 7 días)
        /// </summary>
        public async Task<List<GraficoReservasPorDiaModel>> ObtenerGraficoReservasPorDiaAsync()
        {
            return await Task.Run(() =>
            {
                using (var unitOfWork = _unitOfWorkFactory())
                {
                    var hace7Dias = DateTime.Now.AddDays(-7);

                    var datos = Enumerable.Range(0, 7)
                        .Select(i => DateTime.Now.AddDays(-6 + i).Date)
                        .GroupJoin(
                            unitOfWork.Reservas
                                .GetAll()
                                .Where(r => r.FechaReserva >= hace7Dias)
                                .GroupBy(r => r.FechaReserva.Date)
                                .Select(g => new { Fecha = g.Key, Cantidad = g.Count() }),
                            fecha => fecha,
                            grupo => grupo.Fecha,
                            (fecha, grupo) => new GraficoReservasPorDiaModel
                            {
                                Fecha = fecha.ToString("yyyy-MM-dd"),
                                Dia = fecha.ToString("dddd", new System.Globalization.CultureInfo("es-ES")),
                                Cantidad = grupo.FirstOrDefault()?.Cantidad ?? 0
                            })
                        .ToList();

                    return datos;
                }
            });
        }

        /// <summary>
        /// Obtiene datos para gráfico de ingresos por mes (últimos 12 meses)
        /// </summary>
        public async Task<List<GraficoIngresosPorMesModel>> ObtenerGraficoIngresosPorMesAsync()
        {
            return await Task.Run(() =>
            {
                using (var unitOfWork = _unitOfWorkFactory())
                {
                    var hace12Meses = DateTime.Now.AddMonths(-11);

                    var datos = Enumerable.Range(0, 12)
                        .Select(i => DateTime.Now.AddMonths(-11 + i))
                        .Select(mes => new
                        {
                            Fecha = new DateTime(mes.Year, mes.Month, 1),
                            MesNombre = mes.ToString("MMMM yyyy", new System.Globalization.CultureInfo("es-ES"))
                        })
                        .GroupJoin(
                            unitOfWork.DetallesReserva
                                .GetAll()
                                .Where(d => d.Reserva.FechaReserva >= hace12Meses)
                                .GroupBy(d => new { d.Reserva.FechaReserva.Year, d.Reserva.FechaReserva.Month })
                                .Select(g => new
                                {
                                    Fecha = new DateTime(g.Key.Year, g.Key.Month, 1),
                                    Monto = g.Sum(d => d.CantidadPasajeros * d.PrecioPorPersona)
                                }),
                            m => m.Fecha,
                            ing => ing.Fecha,
                            (m, ing) => new GraficoIngresosPorMesModel
                            {
                                Mes = m.MesNombre,
                                Ingresos = ing.FirstOrDefault()?.Monto ?? 0
                            })
                        .ToList();

                    return datos;
                }
            });
        }

        /// <summary>
        /// Obtiene datos para gráfico de distribución de calificaciones de reseñas
        /// </summary>
        public async Task<List<GraficoCalificacionesModel>> ObtenerGraficoCalificacionesAsync()
        {
            return await Task.Run(() =>
            {
                using (var unitOfWork = _unitOfWorkFactory())
                {
                    var datos = unitOfWork.Resenas
                        .GetAll()
                        .Where(r => r.Publicada)
                        .GroupBy(r => r.Calificacion)
                        .OrderBy(g => g.Key)
                        .Select(g => new GraficoCalificacionesModel
                        {
                            Calificacion = g.Key,
                            Cantidad = g.Count(),
                            Porcentaje = Math.Round((g.Count() * 100.0) / unitOfWork.Resenas.GetAll().Count(r => r.Publicada), 2)
                        })
                        .ToList();

                    // Asegurar que todas las calificaciones (1-5) están presentes
                    for (int i = 1; i <= 5; i++)
                    {
                        if (!datos.Any(d => d.Calificacion == i))
                        {
                            datos.Add(new GraficoCalificacionesModel { Calificacion = i, Cantidad = 0, Porcentaje = 0 });
                        }
                    }

                    return datos.OrderBy(d => d.Calificacion).ToList();
                }
            });
        }

        /// <summary>
        /// Obtiene los tours más reservados
        /// </summary>
        public async Task<List<TourMasReservadoModel>> ObtenerToursMasReservadosAsync(int top = 5)
        {
            return await Task.Run(() =>
            {
                using (var unitOfWork = _unitOfWorkFactory())
                {
                    var datos = unitOfWork.DetallesReserva
                        .GetAll()
                        .GroupBy(d => d.Salida.TourId)
                        .Join(unitOfWork.Tours.GetAll(),
                            g => g.Key,
                            t => t.TourId,
                            (g, t) => new TourMasReservadoModel
                            {
                                TourId = t.TourId,
                                NombreTour = t.Nombre,
                                TotalReservas = g.Count(),
                                TotalPasajeros = g.Sum(x => x.CantidadPasajeros),
                                IngresoTotal = g.Sum(x => x.CantidadPasajeros * x.PrecioPorPersona)
                            })
                        .OrderByDescending(x => x.TotalPasajeros)
                        .Take(top)
                        .ToList();

                    return datos;
                }
            });
        }
    }

    // DTOs para Dashboard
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
