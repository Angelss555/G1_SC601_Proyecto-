# EcoRutas — Contrato HTTP de la Web API interna

**Responsable:** Persona 3, Valeria Calvo Chaves (seguridad y control de acceso)
**Endpoints originales:** Persona 1, Ángel (Web API y Dashboard)

La API la consumen las propias páginas de EcoRutas con AJAX (`fetch`), mediante `Scripts/eco-api.js`. Todas las rutas empiezan con `/api/`.

---

## 1. Formato de respuesta

Todas las respuestas son JSON en *camelCase* y tienen la misma forma.

**Éxito (200 / 201)**

```json
{ "ok": true, "codigo": 200, "mensaje": "Texto opcional", "data": { } }
```

**Error (400 / 401 / 403 / 404 / 409 / 500)**

```json
{
  "ok": false,
  "codigo": 400,
  "error": "datos_invalidos",
  "mensaje": "Revise los datos enviados.",
  "errores": { "Calificacion": ["La calificación debe estar entre 1 y 5."] }
}
```

`errores` solo aparece en los 400 de validación. Cada clave es el nombre del campo inválido.

## 2. Códigos de estado

| Código | `error` | Cuándo se devuelve | Qué muestra el cliente |
|---|---|---|---|
| 200 | — | Consulta o modificación correcta | Nada, o un Toast verde si se pidió `mensajeExito` |
| 201 | — | Se creó un recurso (reserva, reseña) | Toast verde |
| 400 | `datos_invalidos` | Faltan datos o tienen formato inválido; token CSRF ausente o vencido | **Datos inválidos**, con la lista de campos |
| 401 | `no_autenticado` | No hay sesión o la sesión expiró | **Sesión no iniciada**; redirige al login y luego regresa a la misma página |
| 403 | `acceso_denegado` | Hay sesión, pero el rol no corresponde o el recurso es de otra persona | **Acceso denegado** |
| 404 | `no_encontrado` | El recurso no existe, o la ruta `/api/...` no existe | **No encontrado** |
| 409 | `conflicto` | Choca con el estado de los datos: sin cupo, faltan menos de 48 h, ya reseñó el tour, edición simultánea (RowVersion) | **Conflicto**; sugiere actualizar |
| 500 | `error_servidor` | Error no controlado. **Nunca** se envía el detalle técnico | **Error del servidor** |

### 401 o 403

- **401:** el servidor no sabe *quién* eres.
- **403:** el servidor sabe quién eres, pero *no puedes* hacer eso.

El `[Authorize]` normal de MVC no distingue los dos casos, y el middleware de cookies convierte el 401 en una redirección al login. Por eso la API usa `[ApiAuthorize]`, y `Startup.Auth.cs` no redirige las solicitudes `/api` ni las AJAX.

### 403 o 404 en recursos ajenos

- **Reservas y salidas:** se responde **404** si el recurso no existe y **403** si existe pero es de otro usuario.
- **Reseñas sin publicar:** se responde **404** a quien no sea el administrador ni el autor, para no revelar que la reseña existe.

## 3. Seguridad transversal

| Mecanismo | Dónde | Qué evita |
|---|---|---|
| `[ApiAuthorize(Roles = ...)]` | Controladores API | Acceso sin sesión (401) o con un rol que no corresponde (403) |
| Autorización por recurso (`AutorizacionRecursosService`) | Capa Service | Que un asociado o un guía use registros de otro con solo cambiar el id en la URL |
| Identidad desde la sesión (`User.Identity.GetUserId()`) | `ApiControllerBase.UsuarioId` | Suplantación: se ignora cualquier `UsuarioId` que venga en el cuerpo |
| `[ApiValidarAntiForgery]` + encabezado `RequestVerificationToken` | Todos los POST, PUT y DELETE | CSRF: que otra página envíe solicitudes usando la cookie del usuario |
| `[ApiManejoErrores]` | Todos los controladores API | La página amarilla de ASP.NET y la filtración de mensajes internos |
| DTO de salida (`ResenaModel`, etc.) | Capa Service | Exponer entidades con datos sensibles, como `PasswordHash` |
| `textContent` en lugar de `innerHTML` | `eco-api.js` y el Dashboard | XSS al mostrar textos que vienen de la base de datos |
| `Cache-Control: no-cache` | `JsonApiResult` | Que el navegador guarde datos privados en caché |

## 4. Endpoints

**Roles:** `Administrador`, `Asociado`, `Guía`. "Público" significa que no requiere sesión.

### Reservas (`ReservasApiController`, rol **Asociado**)

| Método | Ruta | Cuerpo | Éxito | Errores |
|---|---|---|---|---|
| GET | `/api/reservas` | — | 200, lista de **sus** reservas | 401, 403 |
| GET | `/api/reservas/{reservaId}` | — | 200, detalle | 401, 403 (es de otro asociado), 404 |
| POST | `/api/reservas` | `{ salidas: [{ salidaId, pasajeros: [{ nombreCompleto, identificacion }] }] }` | 201, `{ reservaId }` | 400, 401, 403, 409 (sin cupo, salida inactiva o pasada) |
| DELETE | `/api/reservas/detalles/{detalleId}` | — | 200 | 400 (token), 401, 403, 404, 409 (menos de 48 h, ya cancelada, concurrencia) |

### Reseñas (`ResenasApiController`)

| Método | Ruta | Rol | Cuerpo | Éxito | Errores |
|---|---|---|---|---|---|
| GET | `/api/resenas?tourId=1` | Público | — | 200, solo las publicadas | — |
| GET | `/api/resenas/{id}` | Público* | — | 200 | 404 |
| GET | `/api/resenas/pendientes` | Administrador | — | 200 | 401, 403 |
| POST | `/api/resenas` | Asociado | `{ tourId, calificacion, comentario }` | 201 | 400, 401, 403, 404 (tour), 409 (ya reseñó) |
| PUT | `/api/resenas/{id}` | Administrador | `{ publicada: true \| false }` | 200 | 400, 401, 403, 404 |

\* Si la reseña no está publicada, solo la ven el administrador y el autor.

### Dashboard (`DashboardApiController`, rol **Administrador**)

| Método | Ruta | Éxito | Errores |
|---|---|---|---|
| GET | `/api/dashboard/estadisticas` | 200 | 401, 403 |
| GET | `/api/dashboard/reservas-por-dia` | 200 (últimos 7 días) | 401, 403 |
| GET | `/api/dashboard/ingresos-por-mes` | 200 (últimos 12 meses) | 401, 403 |
| GET | `/api/dashboard/calificaciones` | 200 | 401, 403 |
| GET | `/api/dashboard/tours-mas-reservados?top=5` | 200 | 400 (`top` fuera de 1 a 20), 401, 403 |

### Guía (`GuiaApiController`, rol **Guía**)

| Método | Ruta | Éxito | Errores |
|---|---|---|---|
| GET | `/api/guia/salidas` | 200, **sus** salidas | 401, 403 |
| GET | `/api/guia/salidas/{salidaId}/pasajeros` | 200 | 401, 403 (salida de otro guía), 404 |
| PUT | `/api/guia/pases/{paseId}/asistencia` | *(Persona 4)* | 400, 401, 403, 404, 409 (lista cerrada) |
| POST | `/api/guia/salidas/{salidaId}/cierre` | *(Persona 4)* | 400, 401, 403, 404, 409 (ya cerrada) |

### Cualquier otra ruta `/api/...`

Responde **404** en JSON (`ApiNoEncontradoController`).

## 5. Cómo agregar un endpoint nuevo (para todo el grupo)

```csharp
[RoutePrefix("api/guia")]
[ApiAuthorize(Roles = ApplicationRoleNames.Guia)]            // 1. rol
public class GuiaApiController : ApiControllerBase            // 2. hereda la base
{
    [HttpPut, Route("pases/{paseId:int}/asistencia")]
    [ApiValidarAntiForgery]                                   // 3. CSRF en PUT/POST/DELETE
    public async Task<ActionResult> MarcarAsistencia(int paseId, AsistenciaModel model)
    {
        if (!ModeloValido()) return ErrorDeValidacion();      // 4. 400 con errores por campo
        // 5. verificar que el recurso es del usuario (403/404) usando UsuarioId, nunca un id del cuerpo
        var resultado = await _servicio.MarcarAsync(paseId, UsuarioId, model);
        return DesdeResultado(resultado);                      // 6. ResultadoOperacion → HTTP
    }
}
```

En JavaScript:

```js
const r = await ecoApi.put('/api/guia/pases/15/asistencia', { asistio: true },
                           { mensajeExito: 'Asistencia registrada' });
if (r.ok) { /* actualizar la fila */ }
```

## 6. Matriz de pruebas de permisos

Cuentas de prueba: `admin@ecorutas.local`, `asociado@ecorutas.local`, `guia@ecorutas.local`.

Para probar desde el navegador: inicie sesión, abra **F12 > Consola** y ejecute las llamadas con `ecoApi`. La columna "Esperado" es el código que debe aparecer.

| # | Usuario | Llamada | Esperado |
|---|---|---|---|
| 1 | Sin sesión (ventana de incógnito) | `fetch('/api/reservas', {headers:{'X-Requested-With':'XMLHttpRequest'}})` | **401** JSON, sin redirección |
| 2 | Sin sesión | `fetch('/api/resenas')` | **200** (público) |
| 3 | Asociado | `ecoApi.get('/api/dashboard/estadisticas')` | **403** |
| 4 | Guía | `ecoApi.get('/api/reservas')` | **403** |
| 5 | Administrador | `ecoApi.get('/api/dashboard/estadisticas')` | **200** |
| 6 | Asociado | `ecoApi.get('/api/reservas/99999')` | **404** |
| 7 | Asociado | `ecoApi.get('/api/reservas/{id de otro asociado}')` | **403** |
| 8 | Asociado | `ecoApi.del('/api/reservas/detalles/{id propio, más de 48 h}')` | **200** |
| 9 | Asociado | Repetir la #8 | **409** (ya cancelada) |
| 10 | Asociado | `ecoApi.del('/api/reservas/detalles/{id propio, menos de 48 h}')` | **409** |
| 11 | Asociado | `fetch('/api/reservas/detalles/5', {method:'DELETE'})` (sin token) | **400** (token CSRF) |
| 12 | Asociado | `ecoApi.post('/api/resenas', {tourId:1, calificacion:9, comentario:''})` | **400** con `errores` |
| 13 | Asociado | `ecoApi.post('/api/resenas', {tourId:1, calificacion:5, comentario:'Excelente tour'})` | **201** |
| 14 | Asociado | Repetir la #13 | **409** |
| 15 | Asociado | `ecoApi.put('/api/resenas/1', {publicada:true})` | **403** |
| 16 | Administrador | `ecoApi.put('/api/resenas/1', {publicada:true})` | **200** |
| 17 | Administrador | `ecoApi.put('/api/resenas/1', {})` | **400** |
| 18 | Guía | `ecoApi.get('/api/guia/salidas/{salida de otro guía}/pasajeros')` | **403** |
| 19 | Cualquiera | `ecoApi.get('/api/no-existe')` | **404** JSON |
| 20 | Cualquiera | `ecoApi.get('/api/dashboard/tours-mas-reservados?top=50')` (como admin) | **400** |
