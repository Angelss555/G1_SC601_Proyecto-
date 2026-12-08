/*
 * eco-api.js — Cliente único de la Web API de EcoRutas
 * Persona 3 — Valeria Calvo Chaves (avance final: seguridad y control de acceso)
 *
 * Por qué existe: si cada vista hace su propio fetch, cada una maneja los errores a su manera
 * (o no los maneja). Aquí se centraliza:
 *   1. El token CSRF en cada POST/PUT/DELETE.
 *   2. La lectura del formato del contrato: { ok, codigo, error, mensaje, data, errores }.
 *   3. Un mensaje distinto para cada código HTTP (400, 401, 403, 404, 409, 500).
 *
 * Uso:
 *   const r = await ecoApi.get('/api/reservas');
 *   if (r.ok) { ...r.data... }
 *
 *   await ecoApi.put('/api/resenas/5', { publicada: true }, { mensajeExito: 'Reseña publicada' });
 *   await ecoApi.del('/api/reservas/detalles/12');
 *
 * Por defecto, los errores se muestran solos con un Toast. Para manejarlos a mano, pase
 * { silencioso: true } y revise r.codigo / r.mensaje / r.errores.
 */
(function (window, document) {
    'use strict';

    // Encabezado: qué pasó. Detalle: qué puede hacer el usuario.
    // Se combinan con el "mensaje" que devuelve el servidor, que es más específico.
    var MENSAJES = {
        400: { titulo: 'Datos inválidos', tipo: 'warning', accion: 'Revise la información ingresada.' },
        401: { titulo: 'Sesión no iniciada', tipo: 'info', accion: 'Lo llevaremos a la página de inicio de sesión.' },
        403: { titulo: 'Acceso denegado', tipo: 'danger', accion: 'Su usuario no tiene permiso para esta acción.' },
        404: { titulo: 'No encontrado', tipo: 'secondary', accion: 'Es posible que el registro haya sido eliminado.' },
        409: { titulo: 'Conflicto', tipo: 'warning', accion: 'Actualice la página para ver los datos más recientes.' },
        500: { titulo: 'Error del servidor', tipo: 'danger', accion: 'Intente de nuevo en unos minutos.' },
        0: { titulo: 'Sin conexión', tipo: 'danger', accion: 'Verifique su conexión a internet.' }
    };

    var URL_LOGIN = '/Account/Login';

    function leerToken() {
        var input = document.querySelector('#eco-antiforgery input[name="__RequestVerificationToken"]')
            || document.querySelector('input[name="__RequestVerificationToken"]');
        return input ? input.value : '';
    }

    function escaparHtml(texto) {
        var div = document.createElement('div');
        div.textContent = texto == null ? '' : String(texto);
        return div.innerHTML;
    }

    // Toast de Bootstrap 5. Persona 4 puede reemplazar ecoApi.notificar por su propio componente.
    function notificar(tipo, titulo, mensaje) {
        var contenedor = document.getElementById('eco-toasts');
        if (!contenedor || !window.bootstrap || !window.bootstrap.Toast) {
            window.alert(titulo + '\n' + mensaje);
            return;
        }

        var claseTexto = (tipo === 'warning' || tipo === 'info') ? 'text-dark' : 'text-white';
        var toast = document.createElement('div');
        toast.className = 'toast align-items-center border-0 bg-' + tipo + ' ' + claseTexto;
        toast.setAttribute('role', tipo === 'danger' ? 'alert' : 'status');
        toast.setAttribute('aria-live', tipo === 'danger' ? 'assertive' : 'polite');
        toast.setAttribute('aria-atomic', 'true');
        toast.innerHTML =
            '<div class="d-flex">' +
            '  <div class="toast-body"><strong>' + escaparHtml(titulo) + '</strong><br>' + escaparHtml(mensaje).replace(/\n/g, '<br>') + '</div>' +
            '  <button type="button" class="btn-close me-2 m-auto' + (claseTexto === 'text-white' ? ' btn-close-white' : '') +
            '" data-bs-dismiss="toast" aria-label="Cerrar"></button>' +
            '</div>';

        contenedor.appendChild(toast);
        toast.addEventListener('hidden.bs.toast', function () { toast.remove(); });
        new window.bootstrap.Toast(toast, { delay: 6000 }).show();
    }

    // Construye el texto final: mensaje del servidor + errores por campo (si hay).
    function describirError(resultado) {
        var base = MENSAJES[resultado.codigo] || MENSAJES[500];
        var partes = [resultado.mensaje || base.accion];

        if (resultado.errores) {
            Object.keys(resultado.errores).forEach(function (campo) {
                partes.push('• ' + resultado.errores[campo].join(' '));
            });
        } else if (resultado.mensaje && resultado.codigo !== 401) {
            partes.push(base.accion);
        }

        return { titulo: base.titulo, tipo: base.tipo, texto: partes.join('\n') };
    }

    function manejarError(resultado, opciones) {
        if (typeof opciones.alError === 'function')
            opciones.alError(resultado);

        if (opciones.silencioso)
            return;

        var d = describirError(resultado);
        ecoApi.notificar(d.tipo, d.titulo, d.texto);

        // 401: la sesión expiró. Se lleva al login y luego se regresa a esta misma página.
        if (resultado.codigo === 401 && opciones.redirigirLogin !== false &&
            window.location.pathname.toLowerCase().indexOf('/account/login') !== 0) {
            setTimeout(function () {
                window.location.href = URL_LOGIN + '?ReturnUrl=' + encodeURIComponent(window.location.pathname + window.location.search);
            }, 1800);
        }
    }

    async function solicitar(metodo, url, cuerpo, opciones) {
        opciones = opciones || {};

        var encabezados = {
            'Accept': 'application/json',
            'X-Requested-With': 'XMLHttpRequest' // el servidor sabe que es AJAX y no redirige al login
        };

        if (metodo !== 'GET') {
            encabezados['RequestVerificationToken'] = leerToken();
        }

        var init = {
            method: metodo,
            headers: encabezados,
            credentials: 'same-origin' // envía la cookie de sesión solo a nuestro propio sitio
        };

        if (cuerpo !== undefined && cuerpo !== null) {
            encabezados['Content-Type'] = 'application/json';
            init.body = JSON.stringify(cuerpo);
        }

        var resultado;
        try {
            var respuesta = await fetch(url, init);
            var json = null;
            var tipo = respuesta.headers.get('Content-Type') || '';

            if (tipo.indexOf('application/json') !== -1) {
                json = await respuesta.json();
            }

            resultado = {
                ok: respuesta.ok && (!json || json.ok !== false),
                codigo: (json && json.codigo) || respuesta.status,
                error: json ? json.error : null,
                mensaje: json ? json.mensaje : null,
                errores: json ? json.errores : null,
                data: json ? json.data : null
            };

            // El servidor no respondió JSON (por ejemplo, un 500 de IIS o un 401 de una página MVC).
            if (!json && !respuesta.ok) {
                resultado.mensaje = null;
            }
        } catch (e) {
            // fetch solo lanza excepción si no hubo respuesta (red caída, servidor apagado).
            resultado = { ok: false, codigo: 0, error: 'sin_conexion', mensaje: null, errores: null, data: null };
        }

        if (resultado.ok) {
            if (opciones.mensajeExito)
                ecoApi.notificar('success', 'Listo', opciones.mensajeExito);
        } else {
            manejarError(resultado, opciones);
        }

        return resultado;
    }

    var ecoApi = {
        get: function (url, opciones) { return solicitar('GET', url, null, opciones); },
        post: function (url, cuerpo, opciones) { return solicitar('POST', url, cuerpo, opciones); },
        put: function (url, cuerpo, opciones) { return solicitar('PUT', url, cuerpo, opciones); },
        del: function (url, opciones) { return solicitar('DELETE', url, null, opciones); },
        notificar: notificar,
        mensajes: MENSAJES
    };

    window.ecoApi = ecoApi;
})(window, document);
