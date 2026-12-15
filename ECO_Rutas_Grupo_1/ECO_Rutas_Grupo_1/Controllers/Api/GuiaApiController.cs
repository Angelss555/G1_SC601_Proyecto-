using System.Threading.Tasks;
using System.Web.Mvc;
using ECO_Rutas_Grupo_1.Seguridad;
using EcoRutas.Data.Entities;
using EcoRutas.Repository;
using EcoRutas.Service.Interfaces;
using EcoRutas.Service.Models;
using EcoRutas.Service.Services;

// Persona 3 — Valeria Calvo Chaves
// Base protegida de los endpoints del guía. Persona 4 agrega aquí la asistencia (PUT)
// y el cierre de lista (POST) siguiendo el mismo patrón:
//   1) [ApiAuthorize(Roles = Guía)] en la clase,
//   2) [ApiValidarAntiForgery] en cada PUT/POST,
//   3) _autorizacion.VerificarSalidaDelGuiaAsync(salidaId, UsuarioId) antes de modificar.
namespace ECO_Rutas_Grupo_1.Controllers.Api
{
    [RoutePrefix("api/guia")]
    [ApiAuthorize(Roles = ApplicationRoleNames.Guia)]
    public class GuiaApiController : ApiControllerBase
    {
        private readonly IGuiaService _guiaService;
        private readonly IAutorizacionRecursosService _autorizacion;

        public GuiaApiController()
        {
            _guiaService = new GuiaService(() => new EfUnitOfWork());
            _autorizacion = new AutorizacionRecursosService(() => new EfUnitOfWork());
        }

        // GET /api/guia/salidas → solo las salidas asignadas al guía de la sesión.
        [HttpGet, Route("salidas")]
        public async Task<ActionResult> Salidas()
        {
            return Ok(await _guiaService.ObtenerSalidasAsignadasAsync(UsuarioId));
        }

        // GET /api/guia/salidas/3/pasajeros → 404 si la salida no existe; 403 si es de otro guía.
        [HttpGet, Route("salidas/{salidaId:int}/pasajeros")]
        public async Task<ActionResult> Pasajeros(int salidaId)
        {
            var permiso = await _autorizacion.VerificarSalidaDelGuiaAsync(salidaId, UsuarioId);
            if (!permiso.Exito)
                return DesdeResultado(permiso);

            return DesdeResultado(await _guiaService.ObtenerPasajerosAsync(salidaId, UsuarioId));
        }

        // PUT /api/guia/salidas/3/pases/15/asistencia
        // Cuerpo JSON: { "asistio": true }. Solo se puede modificar con la lista abierta.
        [HttpPut, Route("salidas/{salidaId:int}/pases/{paseId:int}/asistencia")]
        [ApiValidarAntiForgery]
        public async Task<ActionResult> RegistrarAsistencia(int salidaId, int paseId, RegistrarAsistenciaModel model)
        {
            if (model == null || !ModeloValido())
                return ErrorDeValidacion("Debe indicar si el pasajero asistió.");

            var permiso = await _autorizacion.VerificarSalidaDelGuiaAsync(salidaId, UsuarioId);
            if (!permiso.Exito)
                return DesdeResultado(permiso);

            var resultado = await _guiaService.RegistrarAsistenciaAsync(
                salidaId, paseId, UsuarioId, model.Asistio.Value);
            return DesdeResultado(resultado);
        }

        // POST /api/guia/salidas/3/cerrar-lista. No requiere cuerpo JSON.
        [HttpPost, Route("salidas/{salidaId:int}/cerrar-lista")]
        [ApiValidarAntiForgery]
        public async Task<ActionResult> CerrarLista(int salidaId)
        {
            var permiso = await _autorizacion.VerificarSalidaDelGuiaAsync(salidaId, UsuarioId);
            if (!permiso.Exito)
                return DesdeResultado(permiso);

            return DesdeResultado(await _guiaService.CerrarListaAsync(salidaId, UsuarioId));
        }
    }
}
