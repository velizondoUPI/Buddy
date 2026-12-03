using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Genera las notificaciones de las rutinas asignadas: asigna una rutina y notifica al usuario,
    /// y recupera las notificaciones que no pudieron guardarse. La asignación es el dato principal
    /// y la notificación se deriva de ella, por lo que un fallo al notificar nunca deshace ni repite la asignación.
    /// </summary>
    /// <remarks>
    /// Integración pendiente de la migración a Blazor: la interfaz debe asignar las rutinas mediante
    /// <see cref="AsignarRutina"/> en lugar de llamar directamente a <see cref="AsignacionRutinaController"/>,
    /// e invocar <see cref="SincronizarNotificaciones"/> al iniciar sesión. La primera sincronización generará
    /// notificaciones retroactivas de las asignaciones anteriores a esta funcionalidad, con su fecha original.
    /// La sincronización se permite aunque las asignaciones se hayan recuperado desde su respaldo, porque presupone
    /// que el respaldo contiene registros válidos y que las asignaciones no se modifican ni se eliminan: el respaldo
    /// solo puede tener menos asignaciones, nunca asignaciones falsas. Esta decisión deberá revisarse si se incorporan
    /// esas operaciones. Si la rutina cambia de nombre antes de que se genere una notificación pendiente,
    /// la notificación usará el nombre vigente al sincronizar; una notificación ya guardada conserva su texto.
    /// </remarks>
    public class NotificadorRutinas
    {
        /// <summary>
        /// Aviso que puede mostrarse cuando la rutina se asignó, pero su notificación quedó pendiente.
        /// </summary>
        public const string AvisoNotificacionPendiente =
            "La rutina se asignó correctamente, pero no se pudo generar la notificación. Se generará más adelante.";

        private const string TituloRutinaAsignada = "Nueva rutina asignada";
        private const string FormatoFecha = "dd/MM/yyyy";

        private readonly NotificacionController notificacionController;
        private readonly AsignacionRutinaController asignacionController;
        // Solo se utiliza para consultar el nombre de la rutina; nunca la modifica.
        private readonly RutinaController rutinaController;

        /// <summary>
        /// Inicializa el notificador de rutinas con los controladores indicados.
        /// </summary>
        /// <param name="notificacionController">Controlador que almacena las notificaciones.</param>
        /// <param name="asignacionController">Controlador que crea y consulta las asignaciones.</param>
        /// <param name="rutinaController">Controlador utilizado para consultar las rutinas.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando algún controlador es null.</exception>
        public NotificadorRutinas(
            NotificacionController notificacionController,
            AsignacionRutinaController asignacionController,
            RutinaController rutinaController)
        {
            this.notificacionController = notificacionController
                ?? throw new ArgumentNullException(nameof(notificacionController));
            this.asignacionController = asignacionController
                ?? throw new ArgumentNullException(nameof(asignacionController));
            this.rutinaController = rutinaController
                ?? throw new ArgumentNullException(nameof(rutinaController));
        }

        /// <summary>
        /// Asigna una rutina mediante <see cref="AsignacionRutinaController.AsignarRutina"/> y notifica al usuario.
        /// Si la asignación falla, su excepción se propaga sin cambios y no se notifica.
        /// Si la notificación no puede guardarse por un problema de almacenamiento o porque las notificaciones
        /// se recuperaron desde el respaldo, la asignación se conserva y el resultado indica que la notificación
        /// quedó pendiente.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario que recibirá la rutina.</param>
        /// <param name="idEntrenador">Identificador del entrenador personal responsable.</param>
        /// <param name="idRutina">Identificador de la rutina que se desea asignar.</param>
        /// <param name="fechaInicio">Fecha de inicio de la asignación.</param>
        /// <param name="fechaFin">Fecha de finalización de la asignación.</param>
        /// <param name="frecuenciaSemanal">Cantidad de días por semana.</param>
        /// <param name="indicaciones">Indicaciones adicionales opcionales.</param>
        /// <returns>La asignación guardada e indicación de si su notificación quedó pendiente.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando la asignación no es válida; en ese caso no se guarda nada.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando ocurre un error inesperado al notificar. La asignación ya quedó guardada:
        /// la interfaz no debe interpretarlo como una asignación fallida ni repetir la operación.
        /// La excepción original se conserva en <see cref="Exception.InnerException"/>.
        /// </exception>
        public ResultadoAsignacion AsignarRutina(
            int? idUsuario,
            int? idEntrenador,
            int? idRutina,
            DateTime fechaInicio,
            DateTime fechaFin,
            int frecuenciaSemanal,
            string? indicaciones)
        {
            AsignacionRutina asignacion = asignacionController.AsignarRutina(
                idUsuario, idEntrenador, idRutina, fechaInicio, fechaFin, frecuenciaSemanal, indicaciones);
            // El bloqueo por respaldo se consulta antes de guardar, en lugar de deducirlo de una excepción.
            if (notificacionController.DatosRecuperadosDelRespaldo)
                return new ResultadoAsignacion(asignacion, true);
            try
            {
                notificacionController.Registrar(new[] { CrearDatos(asignacion) });
                return new ResultadoAsignacion(asignacion, false);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return new ResultadoAsignacion(asignacion, true);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"La rutina se asignó correctamente (asignación {asignacion.Id}), " +
                    "pero ocurrió un error inesperado al generar su notificación.", ex);
            }
        }

        /// <summary>
        /// Genera las notificaciones que falten para las asignaciones del usuario, programadas, activas o finalizadas.
        /// Las ya guardadas se omiten y conservan su mensaje, su fecha y su estado de lectura.
        /// Si no falta ninguna, no se escribe ningún archivo.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <returns>Nueva lista con las notificaciones generadas en esta sincronización, o una lista vacía.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el identificador es menor o igual a cero.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando las notificaciones se recuperaron desde el respaldo y faltan notificaciones por guardar.
        /// </exception>
        public List<Notificacion> SincronizarNotificaciones(int idUsuario)
        {
            if (idUsuario <= 0)
                throw new ArgumentException("El usuario seleccionado no es válido.");
            IEnumerable<DatosNotificacion> datos = asignacionController
                .ObtenerAsignacionesPorUsuario(idUsuario)
                .OrderBy(a => a.Id)
                .Select(CrearDatos);
            return notificacionController.Registrar(datos);
        }

        // La fecha de la notificación es la de la asignación, para que un reintento genere la misma notificación.
        private DatosNotificacion CrearDatos(AsignacionRutina asignacion)
        {
            // Las rutinas eliminadas se conservan y se encuentran; si no existe, no se inventa su nombre.
            Rutina? rutina = rutinaController.ObtenerRutinaPorId(asignacion.IdRutina);
            string textoRutina = rutina == null ? "una rutina" : $"la rutina \"{rutina.Nombre}\"";
            string textoDias = asignacion.FrecuenciaSemanal == 1 ? "1 día" : $"{asignacion.FrecuenciaSemanal} días";
            string mensaje =
                $"Se te asignó {textoRutina} del {FormatearFecha(asignacion.FechaInicio)} " +
                $"al {FormatearFecha(asignacion.FechaFin)}, con una frecuencia de {textoDias} por semana.";
            return new DatosNotificacion(
                asignacion.IdUsuario, TipoNotificacion.RutinaAsignada, asignacion.Id,
                TituloRutinaAsignada, mensaje, asignacion.FechaCreacion);
        }

        // Cultura invariante para que el separador sea siempre "/" sin importar la configuración del equipo.
        private static string FormatearFecha(DateTime fecha) => fecha.ToString(FormatoFecha, CultureInfo.InvariantCulture);
    }
}
