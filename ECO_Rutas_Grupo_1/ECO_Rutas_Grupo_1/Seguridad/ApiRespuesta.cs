using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

// Persona 3 — Valeria Calvo Chaves (avance final: contrato HTTP)
namespace ECO_Rutas_Grupo_1.Seguridad
{
    // Formato ÚNICO de todas las respuestas de la API.
    //
    //  Éxito  → { "ok": true,  "codigo": 200, "mensaje": "...", "data": {...} }
    //  Error  → { "ok": false, "codigo": 409, "error": "conflicto", "mensaje": "...", "errores": {...} }
    //
    // Por qué un solo formato: el cliente (eco-api.js) puede tratar cualquier endpoint igual.
    // Revisa "codigo" para elegir el mensaje y "errores" para marcar campos inválidos.
    public static class ApiRespuesta
    {
        public static ActionResult Exito(object data, string mensaje = null, int codigo = 200)
        {
            return new JsonApiResult(codigo, new Dictionary<string, object>
            {
                { "ok", true },
                { "codigo", codigo },
                { "mensaje", mensaje },
                { "data", data }
            });
        }

        public static ActionResult Error(int codigo, string mensaje, IDictionary<string, string[]> errores = null)
        {
            var cuerpo = new Dictionary<string, object>
            {
                { "ok", false },
                { "codigo", codigo },
                { "error", TipoError(codigo) },
                { "mensaje", mensaje ?? MensajePorDefecto(codigo) }
            };

            if (errores != null && errores.Count > 0)
                cuerpo.Add("errores", errores);

            return new JsonApiResult(codigo, cuerpo);
        }

        // Convierte el ModelState de MVC en { "campo": ["mensaje 1", "mensaje 2"] }.
        public static IDictionary<string, string[]> ErroresDe(ModelStateDictionary modelState)
        {
            return modelState
                .Where(par => par.Value.Errors.Count > 0)
                .ToDictionary(
                    par => string.IsNullOrEmpty(par.Key) ? "general" : par.Key,
                    par => par.Value.Errors
                        .Select(e => string.IsNullOrEmpty(e.ErrorMessage) ? "Valor no válido." : e.ErrorMessage)
                        .ToArray());
        }

        // Nombre corto y estable del error. El cliente puede usarlo en vez del número.
        public static string TipoError(int codigo)
        {
            switch (codigo)
            {
                case 400: return "datos_invalidos";
                case 401: return "no_autenticado";
                case 403: return "acceso_denegado";
                case 404: return "no_encontrado";
                case 409: return "conflicto";
                default: return codigo >= 500 ? "error_servidor" : "error";
            }
        }

        public static string MensajePorDefecto(int codigo)
        {
            switch (codigo)
            {
                case 400: return "La solicitud tiene datos inválidos.";
                case 401: return "Debe iniciar sesión para continuar.";
                case 403: return "No tiene permiso para realizar esta acción.";
                case 404: return "El recurso solicitado no existe.";
                case 409: return "La operación entra en conflicto con el estado actual de los datos.";
                default: return "Ocurrió un error inesperado. Intente de nuevo más tarde.";
            }
        }
    }

    // Resultado JSON con Newtonsoft en camelCase.
    // El Json() que trae MVC usa JavaScriptSerializer, que devuelve PascalCase ("TotalReservas")
    // y fechas como "/Date(1700000000)/". La vista del Dashboard espera "totalReservas" y fechas ISO.
    public class JsonApiResult : ActionResult
    {
        private static readonly JsonSerializerSettings Configuracion = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
            DateFormatHandling = DateFormatHandling.IsoDateFormat,
            NullValueHandling = NullValueHandling.Include
        };

        public int CodigoEstado { get; private set; }
        public object Cuerpo { get; private set; }

        public JsonApiResult(int codigoEstado, object cuerpo)
        {
            CodigoEstado = codigoEstado;
            Cuerpo = cuerpo;
        }

        public override void ExecuteResult(ControllerContext context)
        {
            if (context == null)
                throw new ArgumentNullException(nameof(context));

            var response = context.HttpContext.Response;
            response.StatusCode = CodigoEstado;

            // Sin esto, IIS reemplaza el cuerpo de los 4xx/5xx por su propia página HTML
            // y el cliente pierde el JSON con el mensaje.
            response.TrySkipIisCustomErrors = true;

            response.ContentType = "application/json";
            response.ContentEncoding = System.Text.Encoding.UTF8;

            // Las respuestas de la API nunca se guardan en caché: cambian según el usuario.
            response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);

            response.Write(JsonConvert.SerializeObject(Cuerpo, Configuracion));
        }
    }
}
