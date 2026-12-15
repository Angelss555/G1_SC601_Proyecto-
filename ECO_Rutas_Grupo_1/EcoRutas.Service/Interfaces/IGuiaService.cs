using System.Collections.Generic;
using System.Threading.Tasks;
using EcoRutas.Service.Models;

// Persona 4 — Valeria Calvo Chaves
namespace EcoRutas.Service.Interfaces
{
    // Consultas y operaciones del guía sobre sus salidas asignadas.
    public interface IGuiaService
    {
        Task<SalidasGuiaModel> ObtenerSalidasAsignadasAsync(string guiaId);
        Task<ResultadoOperacion<ListaPasajerosModel>> ObtenerPasajerosAsync(int salidaId, string guiaId);
        Task<ResultadoOperacion> RegistrarAsistenciaAsync(int salidaId, int paseId, string guiaId, bool asistio);
        Task<ResultadoOperacion> CerrarListaAsync(int salidaId, string guiaId);
    }
}
