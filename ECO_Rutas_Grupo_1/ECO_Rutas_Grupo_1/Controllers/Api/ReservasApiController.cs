using System.Threading.Tasks;
using System.Web.Mvc;
using ECO_Rutas_Grupo_1.Seguridad;
using EcoRutas.Data.Entities;
using EcoRutas.Repository;
using EcoRutas.Service.Interfaces;
using EcoRutas.Service.Models;
using EcoRutas.Service.Services;

// Persona 1 (Ángel): endpoints de reservas.
// Persona 3 (Valeria): integración al proyecto principal y protección por rol y por recurso.
namespace ECO_Rutas_Grupo_1.Controllers.Api
{
    // Todo el controlador es solo para asociados. Sin sesión → 401; otro rol → 403.
    [RoutePrefix("api/reservas")]
    [ApiAuthorize(Roles = ApplicationRoleNames.Asociado)]
    public class ReservasApiController : ApiControllerBase
    {
        private const string ClaveCarrito = "EcoRutas.Carrito";

        private readonly ReservaService _reservaService;
        private readonly IHistorialReservaService _historialService;
        private readonly IAutorizacionRecursosService _autorizacion;

        public ReservasApiController()
        {
            _reservaService = new ReservaService(() => new EfUnitOfWork());
            _historialService = new HistorialReservaService(() => new EfUnitOfWork());
            _autorizacion = new AutorizacionRecursosService(() => new EfUnitOfWork());
        }

        // GET /api/reservas → solo las reservas del usuario de la sesión.
        [HttpGet, Route("")]
        public async Task<ActionResult> Listar()
        {
            var resultado = await _reservaService.ObtenerReservasUsuarioAsync(UsuarioId);
            return DesdeResultado(resultado.IsSuccess, resultado.StatusCode, resultado.Message, resultado.Data);
        }

        // GET /api/reservas/10
        // 404 si no existe, 403 si es de otro asociado. Primero se verifica el recurso y después se consulta.
        [HttpGet, Route("{reservaId:int}")]
        public async Task<ActionResult> Obtener(int reservaId)
        {
            var permiso = await _autorizacion.VerificarReservaDelAsociadoAsync(reservaId, UsuarioId);
            if (!permiso.Exito)
                return DesdeResultado(permiso);

            var resultado = await _reservaService.ObtenerDetalleReservaAsync(reservaId, UsuarioId);
            return DesdeResultado(resultado.IsSuccess, resultado.StatusCode, resultado.Message, resultado.Data);
        }

        // POST /api/reservas → confirma la reserva. 201 si se crea; 400 datos; 409 sin cupo o salida inválida.
        [HttpPost, Route("")]
        [ApiValidarAntiForgery]
        public async Task<ActionResult> Crear(ConfirmarReservaModel model)
        {
            if (model == null)
                return Error(400, "Debe enviar las salidas y los pasajeros de la reserva.");

            // El dueño de la reserva es SIEMPRE quien tiene la sesión, aunque el cuerpo traiga otro UsuarioId.
            model.UsuarioId = UsuarioId;
            if (!ModeloValido("UsuarioId"))
                return ErrorDeValidacion("Los datos de los pasajeros no son válidos.");

            var resultado = await _reservaService.ConfirmarAsync(model);
            if (resultado.IsSuccess)
                Session.Remove(ClaveCarrito);

            return DesdeResultado(resultado.IsSuccess, resultado.StatusCode, resultado.Message,
                new { reservaId = resultado.ReservaId });
        }

        // DELETE /api/reservas/detalles/25 → cancela una salida de la reserva (regla de 48 h).
        // La propiedad la revisa el mismo servicio (404/403); los choques de concurrencia se reintentan y si no, 409.
        [HttpDelete, Route("detalles/{detalleId:int}")]
        [ApiValidarAntiForgery]
        public async Task<ActionResult> CancelarDetalle(int detalleId)
        {
            var resultado = await _historialService.CancelarDetalleAsync(detalleId, UsuarioId);
            return DesdeResultado(resultado, new { detalleId });
        }
    }
}
