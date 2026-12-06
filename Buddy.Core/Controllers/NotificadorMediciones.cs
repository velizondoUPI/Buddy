using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Genera las notificaciones de las mediciones físicas: registra una medición y notifica al usuario,
    /// y recupera las notificaciones que no pudieron guardarse. La medición es el dato principal y la
    /// notificación se deriva de ella, por lo que un fallo al notificar nunca deshace ni repite la medición.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Las notificaciones no incluyen el peso, la estatura, la grasa corporal, el IMC ni otras medidas.
    /// No existe atomicidad entre mediciones_fisicas.json y notificaciones.json: una notificación pendiente
    /// se recupera con <see cref="SincronizarNotificaciones"/>, que es idempotente.
    /// </para>
    /// <para>
    /// Integración pendiente con Blazor: registrar las mediciones mediante <see cref="RegistrarMedicion"/> en lugar
    /// de llamar directamente a <see cref="MedicionController"/>; si la notificación queda pendiente, mostrar
    /// <see cref="AvisoNotificacionPendiente"/> sin volver a registrar la medición; e invocar
    /// <see cref="SincronizarNotificaciones"/> al iniciar sesión. Si las mediciones o las notificaciones proceden
    /// de un respaldo, la interfaz debe informarlo y recuperar los eventos cuando los datos vuelvan a ser confiables;
    /// los respaldos nunca se reparan, sustituyen ni eliminan automáticamente.
    /// </para>
    /// </remarks>
    public class NotificadorMediciones
    {
        /// <summary>
        /// Aviso que puede mostrarse cuando la medición se registró, pero su notificación quedó pendiente.
        /// </summary>
        public const string AvisoNotificacionPendiente =
            "La medición física se registró correctamente, pero no se pudo generar la notificación. Se generará más adelante.";

        private const string TituloMedicionRegistrada = "Nueva medición física";
        private const string FormatoFecha = "dd/MM/yyyy";

        private readonly NotificacionController notificacionController;
        private readonly MedicionController medicionController;

        /// <summary>
        /// Inicializa el notificador de mediciones con los controladores indicados.
        /// </summary>
        /// <param name="notificacionController">Controlador que almacena las notificaciones.</param>
        /// <param name="medicionController">Controlador que registra y consulta las mediciones.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando algún controlador es null.</exception>
        public NotificadorMediciones(NotificacionController notificacionController, MedicionController medicionController)
        {
            this.notificacionController = notificacionController
                ?? throw new ArgumentNullException(nameof(notificacionController));
            this.medicionController = medicionController
                ?? throw new ArgumentNullException(nameof(medicionController));
        }

        /// <summary>
        /// Registra una medición mediante <see cref="MedicionController.RegistrarMedicion"/> y notifica al usuario.
        /// Si el registro falla, su excepción se propaga sin cambios y no se notifica.
        /// Si la notificación no puede guardarse por un problema de almacenamiento o porque las notificaciones
        /// se recuperaron desde el respaldo, la medición se conserva y el resultado indica que la notificación
        /// quedó pendiente.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario medido.</param>
        /// <param name="datos">Valores de la medición.</param>
        /// <returns>La medición guardada e indicación de si su notificación quedó pendiente.</returns>
        /// <exception cref="ArgumentNullException">Se produce cuando los datos son null; no se guarda nada.</exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando la medición no es válida; en ese caso no se guarda nada.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando las mediciones se recuperaron desde el respaldo y el registro está bloqueado, o cuando
        /// ocurre un error inesperado al notificar. En este último caso la medición ya quedó guardada: la interfaz no
        /// debe interpretarlo como un registro fallido ni repetir la operación, y la excepción original se conserva
        /// en <see cref="Exception.InnerException"/>.
        /// </exception>
        public ResultadoMedicion RegistrarMedicion(int? idUsuario, DatosMedicion datos)
        {
            MedicionFisica medicion = medicionController.RegistrarMedicion(idUsuario, datos);
            // El bloqueo por respaldo se consulta antes de guardar, en lugar de deducirlo de una excepción.
            if (notificacionController.DatosRecuperadosDelRespaldo)
                return new ResultadoMedicion(medicion, true);
            try
            {
                notificacionController.Registrar(new[] { CrearDatos(medicion) });
                return new ResultadoMedicion(medicion, false);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return new ResultadoMedicion(medicion, true);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"La medición física se registró correctamente (medición {medicion.Id}), " +
                    "pero ocurrió un error inesperado al generar su notificación.", ex);
            }
        }

        /// <summary>
        /// Genera las notificaciones que falten para las mediciones del usuario. Las ya guardadas se omiten y
        /// conservan su mensaje, su fecha y su estado de lectura. Si no falta ninguna, no se escribe ningún archivo.
        /// </summary>
        /// <remarks>
        /// No genera eventos a partir de mediciones recuperadas desde el respaldo, porque podrían no corresponder a
        /// los datos confiables; en ese caso se lanza una excepción aunque no falte ninguna notificación.
        /// </remarks>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <returns>Nueva lista con las notificaciones generadas en esta sincronización, o una lista vacía.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el identificador es menor o igual a cero.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando las mediciones se recuperaron desde el respaldo, o cuando las notificaciones se
        /// recuperaron desde el respaldo y faltan notificaciones por guardar.
        /// </exception>
        public List<Notificacion> SincronizarNotificaciones(int idUsuario)
        {
            if (idUsuario <= 0)
                throw new ArgumentException("El usuario seleccionado no es válido.");
            if (medicionController.DatosRecuperadosDelRespaldo)
                throw new InvalidOperationException(
                    "Las mediciones físicas se recuperaron desde una copia de respaldo; " +
                    "sus notificaciones se generarán cuando los datos vuelvan a ser confiables.");
            IEnumerable<DatosNotificacion> datos = medicionController
                .ObtenerMediciones(idUsuario)
                .OrderBy(m => m.Id)
                .Select(CrearDatos);
            return notificacionController.Registrar(datos);
        }

        // La fecha de la notificación es la de registro, para que un reintento genere la misma notificación.
        private static DatosNotificacion CrearDatos(MedicionFisica medicion)
        {
            string mensaje =
                $"Se registró una nueva medición física con fecha del {FormatearFecha(medicion.FechaMedicion)}. " +
                "Puedes consultarla en tu historial de mediciones.";
            return new DatosNotificacion(
                medicion.IdUsuario, TipoNotificacion.MedicionRegistrada, medicion.Id,
                TituloMedicionRegistrada, mensaje, medicion.FechaRegistro);
        }

        // Cultura invariante para que el separador sea siempre "/" sin importar la configuración del equipo.
        private static string FormatearFecha(DateTime fecha) => fecha.ToString(FormatoFecha, CultureInfo.InvariantCulture);
    }
}
