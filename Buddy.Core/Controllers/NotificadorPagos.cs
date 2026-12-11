using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Genera las notificaciones de las mensualidades: pago registrado, mensualidad por vencer y mensualidad vencida.
    /// El pago es el dato principal y las notificaciones se derivan de él, por lo que un fallo al notificar
    /// nunca deshace ni repite el pago.
    /// </summary>
    /// <remarks>
    /// Los avisos de vencimiento se generan con <see cref="SincronizarNotificaciones"/>, que Buddy.Web ejecuta al
    /// iniciar, cada hora y al abrir algunas páginas. El aviso previo se genera en la primera ejecución realizada
    /// cuando faltan <see cref="PagoMensualidadController.DiasAvisoVencimiento"/> días o menos, y no solo ese día
    /// exacto: si el servidor estuvo apagado, se genera al volver a iniciarlo.
    /// Solo se evalúa la cobertura más reciente de cada socio: un período ya renovado no genera avisos.
    /// </remarks>
    public class NotificadorPagos
    {
        /// <summary>
        /// Aviso que puede mostrarse cuando el pago se registró, pero su notificación quedó pendiente.
        /// </summary>
        public const string AvisoNotificacionPendiente =
            "El pago y su factura se guardaron correctamente, pero no se pudo generar la notificación. Se generará más adelante.";

        private readonly NotificacionController notificacionController;
        private readonly PagoMensualidadController pagoController;

        /// <summary>
        /// Inicializa el notificador de pagos con los controladores indicados.
        /// </summary>
        /// <param name="notificacionController">Controlador que almacena las notificaciones.</param>
        /// <param name="pagoController">Controlador que registra y consulta los pagos.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando algún controlador es null.</exception>
        public NotificadorPagos(NotificacionController notificacionController, PagoMensualidadController pagoController)
        {
            this.notificacionController = notificacionController
                ?? throw new ArgumentNullException(nameof(notificacionController));
            this.pagoController = pagoController
                ?? throw new ArgumentNullException(nameof(pagoController));
        }

        /// <summary>
        /// Registra un pago mediante <see cref="PagoMensualidadController.RegistrarPago"/> y genera sus notificaciones.
        /// Si el registro falla, su excepción se propaga sin cambios y no se notifica. Si la notificación no puede
        /// guardarse, el pago se conserva y el resultado indica que quedó pendiente.
        /// </summary>
        /// <param name="idUsuario">Identificador del socio que paga.</param>
        /// <param name="monto">Monto pagado en colones.</param>
        /// <param name="fechaPago">Día del pago.</param>
        /// <param name="inicioEsperado">Inicio del período que se mostró antes de confirmar.</param>
        /// <returns>El pago guardado e indicación de si su notificación quedó pendiente.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el pago no es válido; no se guarda nada.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando los pagos se recuperaron desde el respaldo, o cuando ocurre un error inesperado al
        /// notificar. En este último caso el pago ya quedó guardado y no debe repetirse la operación.
        /// </exception>
        public ResultadoPago RegistrarPago(int? idUsuario, decimal monto, DateTime fechaPago, DateTime inicioEsperado)
        {
            PagoMensualidad pago = pagoController.RegistrarPago(idUsuario, monto, fechaPago, inicioEsperado);
            // El bloqueo por respaldo se consulta antes de guardar, en lugar de deducirlo de una excepción.
            if (notificacionController.DatosRecuperadosDelRespaldo)
                return new ResultadoPago(pago, true);
            try
            {
                SincronizarNotificaciones(pago.IdUsuario);
                return new ResultadoPago(pago, false);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return new ResultadoPago(pago, true);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"El pago se registró correctamente (factura {pago.NumeroFactura}), " +
                    "pero ocurrió un error inesperado al generar su notificación.", ex);
            }
        }

        /// <summary>
        /// Genera las notificaciones de mensualidades que falten. Las ya guardadas se omiten y conservan su
        /// estado de lectura. Si no falta ninguna, no se escribe ningún archivo.
        /// </summary>
        /// <param name="idUsuario">Socio que se sincroniza, o null para todos los socios con pagos.</param>
        /// <returns>Nueva lista con las notificaciones generadas, o una lista vacía.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el identificador es menor o igual a cero.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando los pagos se recuperaron desde el respaldo, o cuando las notificaciones se
        /// recuperaron desde el respaldo y faltan notificaciones por guardar.
        /// </exception>
        public List<Notificacion> SincronizarNotificaciones(int? idUsuario = null)
        {
            List<PagoMensualidad> pagos = pagoController.ObtenerPagos(idUsuario);
            if (pagoController.DatosRecuperadosDelRespaldo)
                throw new InvalidOperationException(
                    "Las mensualidades se recuperaron desde una copia de respaldo; " +
                    "sus notificaciones se generarán cuando los datos vuelvan a ser confiables.");
            DateTime ahora = DateTime.Now;
            IEnumerable<DatosNotificacion> pagosRegistrados = pagos.OrderBy(p => p.Id).Select(CrearPagoRegistrado);
            IEnumerable<DatosNotificacion> vencimientos = pagos
                .Select(p => p.IdUsuario)
                .Distinct()
                .Select(id => CrearAvisoVencimiento(pagoController.ObtenerSituacion(id, ahora), ahora))
                .OfType<DatosNotificacion>();
            return notificacionController.Registrar(pagosRegistrados.Concat(vencimientos));
        }

        // La fecha de la notificación es la de registro, para que un reintento genere la misma notificación.
        private static DatosNotificacion CrearPagoRegistrado(PagoMensualidad pago) => new(
            pago.IdUsuario, TipoNotificacion.PagoRegistrado, pago.Id, "Pago de mensualidad registrado",
            $"Se registró el pago de la mensualidad con la factura {pago.NumeroFactura}. " +
            $"Cubre del {Formatear(pago.FechaInicio)} al {Formatear(pago.FechaVencimiento)}.", pago.FechaRegistro);

        // Devuelve null cuando la cobertura vigente todavía no requiere ningún aviso.
        private static DatosNotificacion? CrearAvisoVencimiento(SituacionMensualidad situacion, DateTime ahora)
        {
            PagoMensualidad pago = situacion.UltimoPago!;
            return situacion.Estado switch
            {
                EstadoMensualidad.PorVencer => new(
                    pago.IdUsuario, TipoNotificacion.MensualidadPorVencer, pago.Id, "Mensualidad por vencer",
                    $"La mensualidad vence el {Formatear(pago.FechaVencimiento)}. " +
                    "El próximo pago mantendrá la cobertura sin interrupciones.", ahora),
                EstadoMensualidad.Atrasado => new(
                    pago.IdUsuario, TipoNotificacion.MensualidadVencida, pago.Id, "Mensualidad vencida",
                    $"La mensualidad venció el {Formatear(pago.FechaVencimiento)} y no se ha registrado un nuevo pago.", ahora),
                _ => null
            };
        }

        // Cultura invariante para que el separador sea siempre "/" sin importar la configuración del equipo.
        private static string Formatear(DateTime fecha) => fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    }
}
