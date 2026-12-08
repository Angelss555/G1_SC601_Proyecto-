using System.Threading.Tasks;
using System.Web.Mvc;
using ECO_Rutas_Grupo_1.Seguridad;
using EcoRutas.Data.Entities;
using EcoRutas.Repository;
using EcoRutas.Service.Models;
using EcoRutas.Service.Services;

// Persona 1 (Ángel): endpoints de reseñas y moderación.
// Persona 3 (Valeria): permisos por endpoint, CSRF y códigos HTTP del contrato.
namespace ECO_Rutas_Grupo_1.Controllers.Api
{
    // Aquí no hay [ApiAuthorize] a nivel de clase: leer reseñas publicadas es público.
    // Cada acción declara quién puede usarla.
    [RoutePrefix("api/resenas")]
    public class ResenasApiController : ApiControllerBase
    {
        private readonly ResenaService _resenaService;

        public ResenasApiController()
        {
            _resenaService = new ResenaService(() => new EfUnitOfWork());
        }

        // GET /api/resenas?tourId=1 → público, solo reseñas publicadas.
        [HttpGet, Route("")]
        [AllowAnonymous]
        public async Task<ActionResult> Listar(int? tourId = null)
        {
            return Ok(await _resenaService.ListarAsync(true, tourId));
        }

        // GET /api/resenas/pendientes → cola de moderación (solo administrador).
        [HttpGet, Route("pendientes")]
        [ApiAuthorize(Roles = ApplicationRoleNames.Administrador)]
        public async Task<ActionResult> Pendientes()
        {
            return Ok(await _resenaService.ListarAsync(false, null));
        }

        // GET /api/resenas/5 → si no está publicada, solo la ven el admin y el autor (los demás reciben 404).
        [HttpGet, Route("{resenaId:int}")]
        [AllowAnonymous]
        public async Task<ActionResult> Obtener(int resenaId)
        {
            var usuarioId = User.Identity.IsAuthenticated ? UsuarioId : null;
            return DesdeResultado(await _resenaService.ObtenerAsync(resenaId, usuarioId, EsAdministrador));
        }

        // POST /api/resenas → solo asociados. 201 creada; 400 datos; 404 tour; 409 ya reseñó.
        [HttpPost, Route("")]
        [ApiAuthorize(Roles = ApplicationRoleNames.Asociado)]
        [ApiValidarAntiForgery]
        public async Task<ActionResult> Crear(CrearResenaModel model)
        {
            if (model == null)
                return Error(400, "Debe enviar la calificación y el comentario.");
            if (!ModeloValido())
                return ErrorDeValidacion();

            var resultado = await _resenaService.CrearAsync(UsuarioId, model);
            return DesdeResultado(resultado, 201);
        }

        // PUT /api/resenas/5  body: { "publicada": true } → moderación, solo administrador.
        [HttpPut, Route("{resenaId:int}")]
        [ApiAuthorize(Roles = ApplicationRoleNames.Administrador)]
        [ApiValidarAntiForgery]
        public async Task<ActionResult> Moderar(int resenaId, ModerarResenaModel model)
        {
            if (model == null || !ModeloValido())
                return ErrorDeValidacion("Debe indicar si la reseña queda publicada (true) o no (false).");

            var resultado = await _resenaService.ModerarAsync(resenaId, model.Publicada.Value);
            return DesdeResultado(resultado);
        }
    }
}
