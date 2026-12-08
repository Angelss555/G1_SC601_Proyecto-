using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using EcoRutas.Data.Entities;
using EcoRutas.Service.Models;
using Microsoft.AspNet.Identity;

// Persona 3 — Valeria Calvo Chaves
namespace ECO_Rutas_Grupo_1.Seguridad
{
    // Clase base de TODOS los controladores de la API.
    // Centraliza tres cosas para que ningún endpoint se las salte:
    //   1. El manejo de excepciones ([ApiManejoErrores]).
    //   2. La identidad: el usuario siempre se toma de la cookie de sesión, nunca del cuerpo
    //      ni de la URL, para que nadie pueda hacerse pasar por otro mandando otro id.
    //   3. La traducción de resultados de la capa Service a respuestas HTTP.
    [ApiManejoErrores]
    public abstract class ApiControllerBase : Controller
    {
        // User.Identity.Name es el correo/nombre de usuario. Las tablas guardan el Id (GUID)
        // de AspNetUsers, así que la llave correcta es GetUserId().
        protected string UsuarioId
        {
            get { return User.Identity.GetUserId(); }
        }

        protected bool EsAdministrador
        {
            get { return User.IsInRole(ApplicationRoleNames.Administrador); }
        }

        protected ActionResult Ok(object data, string mensaje = null)
        {
            return ApiRespuesta.Exito(data, mensaje, 200);
        }

        protected ActionResult Creado(object data, string mensaje = null)
        {
            return ApiRespuesta.Exito(data, mensaje, 201);
        }

        protected ActionResult Error(int codigo, string mensaje)
        {
            return ApiRespuesta.Error(codigo, mensaje);
        }

        // Valida el ModelState (las Data Annotations del modelo).
        // "ignorar" sirve para campos que llena el servidor, como UsuarioId.
        protected bool ModeloValido(params string[] ignorar)
        {
            foreach (var campo in ignorar ?? new string[0])
            {
                foreach (var clave in ModelState.Keys.Where(k => k == campo || k.EndsWith("." + campo)).ToList())
                    ModelState.Remove(clave);
            }
            return ModelState.IsValid;
        }

        protected ActionResult ErrorDeValidacion(string mensaje = "Revise los datos enviados.")
        {
            return ApiRespuesta.Error(400, mensaje, ApiRespuesta.ErroresDe(ModelState));
        }

        // ResultadoOperacion (capa Service) → respuesta HTTP con el mismo código.
        protected ActionResult DesdeResultado(ResultadoOperacion resultado, object dataSiExito = null, int codigoExito = 200)
        {
            if (resultado == null)
                return ApiRespuesta.Error(500, null);

            if (!resultado.Exito)
                return ApiRespuesta.Error(resultado.CodigoEstado, resultado.Mensaje);

            return ApiRespuesta.Exito(dataSiExito, resultado.Mensaje, codigoExito);
        }

        protected ActionResult DesdeResultado<T>(ResultadoOperacion<T> resultado, int codigoExito = 200)
        {
            if (resultado == null)
                return ApiRespuesta.Error(500, null);

            if (!resultado.Exito)
                return ApiRespuesta.Error(resultado.CodigoEstado, resultado.Mensaje);

            return ApiRespuesta.Exito(resultado.Datos, resultado.Mensaje, codigoExito);
        }

        // Adaptador para los resultados de ReservaService (Persona 1/2), que usan su propio formato.
        protected ActionResult DesdeResultado(bool exito, int codigo, string mensaje, object data)
        {
            if (!exito)
                return ApiRespuesta.Error(codigo, mensaje);
            return ApiRespuesta.Exito(data, mensaje, codigo);
        }
    }
}
