/* Persona 4: interacción de asistencia y cierre de la lista del guía. */
(function (window, document) {
    'use strict';

    function marcarProcesando(boton, procesando) {
        var texto = boton.querySelector('.js-texto-boton');
        var spinner = boton.querySelector('.spinner-border');

        boton.disabled = procesando;
        boton.setAttribute('aria-busy', procesando ? 'true' : 'false');
        if (texto) texto.classList.toggle('d-none', procesando);
        if (spinner) spinner.classList.toggle('d-none', !procesando);
    }

    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('.js-registrar-asistencia').forEach(function (boton) {
            boton.addEventListener('click', async function () {
                marcarProcesando(boton, true);

                var respuesta = await window.ecoApi.put(
                    boton.getAttribute('data-url'),
                    { asistio: true },
                    { mensajeExito: 'Asistencia registrada.' }
                );

                if (respuesta.ok) {
                    var fila = boton.closest('tr');
                    var badge = fila && fila.querySelector('.js-estado-asistencia');
                    if (badge) {
                        badge.className = 'badge text-bg-success js-estado-asistencia';
                        badge.textContent = 'Asistió';
                    }

                    var accion = boton.parentElement;
                    boton.remove();
                    if (accion) {
                        var confirmacion = document.createElement('span');
                        confirmacion.className = 'text-muted small';
                        confirmacion.textContent = 'Registrada';
                        accion.appendChild(confirmacion);
                    }
                } else {
                    marcarProcesando(boton, false);
                }
            });
        });

        var btnSolicitarCierre = document.getElementById('btnSolicitarCierre');
        var btnConfirmarCierre = document.getElementById('btnConfirmarCierre');
        var modalElemento = document.getElementById('modalCerrarLista');

        if (btnSolicitarCierre && btnConfirmarCierre && modalElemento && window.bootstrap && window.bootstrap.Modal) {
            var modal = window.bootstrap.Modal.getOrCreateInstance(modalElemento);

            btnSolicitarCierre.addEventListener('click', function () {
                modal.show();
            });

            btnConfirmarCierre.addEventListener('click', async function () {
                marcarProcesando(btnConfirmarCierre, true);

                var respuesta = await window.ecoApi.post(
                    btnConfirmarCierre.getAttribute('data-url'),
                    null,
                    { mensajeExito: 'La lista de pasajeros se cerró correctamente.' }
                );

                if (respuesta.ok) {
                    modal.hide();

                    var acciones = document.querySelectorAll('.js-registrar-asistencia');
                    acciones.forEach(function (accion) {
                        var celda = accion.closest('td');
                        if (celda) celda.remove();
                    });

                    var encabezadoAccion = Array.prototype.find.call(
                        document.querySelectorAll('thead th'),
                        function (th) { return th.textContent.trim() === 'Acción'; }
                    );
                    if (encabezadoAccion) encabezadoAccion.remove();

                    document.querySelectorAll('tbody tr').forEach(function (fila) {
                        if (fila.children.length > 1) {
                            var celdaAccion = fila.lastElementChild;
                            if (celdaAccion && celdaAccion.textContent.indexOf('Registrada') !== -1)
                                celdaAccion.remove();
                        }
                    });

                    if (btnSolicitarCierre) {
                        var etiquetaCerrada = document.createElement('span');
                        etiquetaCerrada.className = 'badge text-bg-dark mt-2';
                        etiquetaCerrada.textContent = 'Lista cerrada';
                        btnSolicitarCierre.replaceWith(etiquetaCerrada);
                    }
                } else {
                    marcarProcesando(btnConfirmarCierre, false);
                }
            });
        }
    });
})(window, document);
