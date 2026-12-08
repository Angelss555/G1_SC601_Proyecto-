using System.Threading.Tasks;
using EcoRutas.Service.Models;

// Persona 3 — Valeria Calvo Chaves (avance final: seguridad y control de acceso)
namespace EcoRutas.Service.Interfaces
{
    // Autorización POR RECURSO.
    // [Authorize(Roles = ...)] solo responde "¿qué tipo de usuario eres?".
    // Este servicio responde "¿este registro en particular es tuyo?".
    // Devuelve 404 si el recurso no existe, 403 si existe pero pertenece a otra persona
    // y 200 si el usuario puede usarlo.
    public interface IAutorizacionRecursosService
    {
        Task<ResultadoOperacion> VerificarReservaDelAsociadoAsync(int reservaId, string usuarioId);
        Task<ResultadoOperacion> VerificarDetalleDelAsociadoAsync(int detalleReservaId, string usuarioId);
        Task<ResultadoOperacion> VerificarSalidaDelGuiaAsync(int salidaId, string guiaId);
    }
}
