using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Genera las notificaciones de logros: actualiza el progreso de una meta y, si queda cumplida,
    /// evalúa las insignias por logros y notifica la meta y las insignias del usuario.
    /// La meta es el dato principal; las insignias y las notificaciones se derivan de ella,
    /// por lo que un fallo posterior nunca deshace ni repite la actualización.
    /// </summary>
    /// <remarks>
    /// No existe una transacción conjunta entre metas, insignias y notificaciones: cada archivo se guarda
    /// por separado y solo el lote de notificaciones se guarda completo o no se guarda. Lo que quede pendiente se
    /// recupera con <see cref="SincronizarNotificaciones"/>, que es idempotente y genera notificaciones
    /// retroactivas, con su fecha original, de las metas cumplidas y las insignias anteriores.
    /// Las metas cumplidas y las insignias de un respaldo se notifican, porque se presupone que el respaldo
    /// es válido, que una meta cumplida es definitiva y que no se eliminan metas ni insignias: el respaldo
    /// solo puede contener menos eventos, nunca eventos falsos. Esta decisión deberá revisarse si cambia
    /// alguna de esas condiciones. Con metas o insignias del respaldo no se evalúan insignias nuevas.
    /// Integración pendiente de la migración a Blazor: la interfaz debe actualizar las metas mediante
    /// <see cref="ActualizarProgreso"/> en lugar de llamar directamente a <see cref="MetaController"/>,
    /// e invocar <see cref="SincronizarNotificaciones"/> al iniciar sesión. El identificador del usuario no
    /// sustituye la autenticación ni la autorización, y la concurrencia entre sesiones queda pendiente.
    /// Solo se notifican las insignias por logros.
    /// </remarks>
    public class NotificadorLogros
    {
        /// <summary>
        /// Aviso que puede mostrarse cuando la meta se guardó, pero sus insignias o notificaciones quedaron pendientes.
        /// </summary>
        public const string AvisoLogrosPendientes =
            "El progreso de la meta se guardó correctamente, pero algunas insignias o notificaciones " +
            "quedaron pendientes. Se generarán más adelante.";

        private const string TituloMetaCumplida = "¡Meta cumplida!";
        private const string TituloInsignia = "¡Nueva insignia!";
        // Cultura fija para que los números no dependan de la configuración del equipo.
        private static readonly CultureInfo culturaNumeros = CultureInfo.GetCultureInfo("es");

        private readonly MetaController metaController;
        private readonly InsigniaController insigniaController;
        private readonly NotificacionController notificacionController;

        /// <summary>
        /// Inicializa el notificador de logros con los controladores indicados.
        /// </summary>
        /// <param name="metaController">Controlador que actualiza y consulta las metas.</param>
        /// <param name="insigniaController">Controlador que evalúa y consulta las insignias.</param>
        /// <param name="notificacionController">Controlador que almacena las notificaciones.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando algún controlador es null.</exception>
        public NotificadorLogros(
            MetaController metaController,
            InsigniaController insigniaController,
            NotificacionController notificacionController)
        {
            this.metaController = metaController ?? throw new ArgumentNullException(nameof(metaController));
            this.insigniaController = insigniaController ?? throw new ArgumentNullException(nameof(insigniaController));
            this.notificacionController = notificacionController
                ?? throw new ArgumentNullException(nameof(notificacionController));
        }

        /// <summary>
        /// Actualiza el progreso de una meta mediante <see cref="MetaController.ActualizarProgreso"/>.
        /// Si la meta queda cumplida, evalúa las insignias por logros y registra las notificaciones del usuario.
        /// Si la actualización falla, su excepción se propaga sin cambios y no se hace nada más.
        /// Si la meta no queda cumplida, no se evalúan insignias ni se generan notificaciones.
        /// </summary>
        /// <param name="idMeta">Identificador de la meta.</param>
        /// <param name="valorActual">Nuevo valor alcanzado.</param>
        /// <returns>La meta guardada y el resultado de sus logros.</returns>
        /// <exception cref="ArgumentException">Se produce cuando la actualización de la meta no es válida.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando las metas se recuperaron desde el respaldo, en cuyo caso no se guarda nada,
        /// o cuando ocurre un error inesperado al procesar los logros. En este último caso la meta ya quedó
        /// guardada: la interfaz no debe interpretarlo como una actualización fallida ni repetirla.
        /// La excepción original se conserva en <see cref="Exception.InnerException"/>.
        /// </exception>
        public ResultadoProgreso ActualizarProgreso(int idMeta, decimal valorActual)
        {
            MetaPersonal meta = metaController.ActualizarProgreso(idMeta, valorActual);
            if (meta.FechaCumplimiento == null)
                return new ResultadoProgreso(meta, ResultadoLogros.Vacio);
            try
            {
                return new ResultadoProgreso(meta, ProcesarLogros(meta.IdUsuario));
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"El progreso de la meta se guardó correctamente (meta {meta.Id}), " +
                    "pero ocurrió un error inesperado al procesar sus logros.", ex);
            }
        }

        /// <summary>
        /// Evalúa las insignias por logros pendientes del usuario y genera las notificaciones que falten
        /// de sus metas cumplidas y sus insignias por logros. Las notificaciones ya guardadas se omiten y
        /// conservan su mensaje, su fecha y su estado de lectura; las de otros tipos no se modifican.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <returns>Insignias otorgadas, notificaciones generadas y lo que quedó pendiente.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el identificador es menor o igual a cero.</exception>
        /// <remarks>
        /// Si ocurre un error inesperado, la excepción se propaga sin cambios, pero las insignias otorgadas
        /// antes del error pueden haber quedado guardadas. La sincronización puede repetirse de forma segura,
        /// porque no duplica insignias ni notificaciones.
        /// </remarks>
        public ResultadoLogros SincronizarNotificaciones(int idUsuario)
        {
            if (idUsuario <= 0)
                throw new ArgumentException("El usuario seleccionado no es válido.");
            return ProcesarLogros(idUsuario);
        }

        // Los bloqueos por respaldo se consultan antes de intentar guardar, en lugar de deducirlos de una excepción.
        private ResultadoLogros ProcesarLogros(int idUsuario)
        {
            List<InsigniaObtenida> otorgadas = new List<InsigniaObtenida>();
            bool insigniasPendientes = metaController.DatosRecuperadosDelRespaldo || insigniaController.DatosRecuperadosDelRespaldo;
            if (!insigniasPendientes)
            {
                try
                {
                    otorgadas = insigniaController.EvaluarInsignias(idUsuario);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    insigniasPendientes = true;
                }
            }
            List<DatosNotificacion> datos = metaController.ObtenerMetasPorUsuario(idUsuario)
                .Where(m => m.FechaCumplimiento != null)
                .OrderBy(m => m.FechaCumplimiento)
                .ThenBy(m => m.Id)
                .Select(CrearDatosMeta)
                .Concat(insigniaController.ObtenerInsigniasUsuario(idUsuario, TipoInsignia.Logro).Select(CrearDatosInsignia))
                .ToList();
            List<Notificacion> generadas = new List<Notificacion>();
            bool notificacionesPendientes = notificacionController.DatosRecuperadosDelRespaldo;
            if (!notificacionesPendientes)
            {
                try
                {
                    generadas = notificacionController.Registrar(datos);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    notificacionesPendientes = true;
                }
            }
            return new ResultadoLogros(otorgadas.AsReadOnly(), generadas.AsReadOnly(), insigniasPendientes, notificacionesPendientes);
        }

        // La fecha es la del cumplimiento, para que un reintento genere la misma notificación.
        private static DatosNotificacion CrearDatosMeta(MetaPersonal meta)
        {
            string mensaje =
                $"¡Felicidades! Cumpliste tu meta \"{meta.Descripcion}\": registraste {FormatearValor(meta.ValorActual)} " +
                $"{meta.UnidadMedida} y tu objetivo era {FormatearValor(meta.ValorObjetivo)} {meta.UnidadMedida}. ¡Sigue así!";
            return new DatosNotificacion(
                meta.IdUsuario, TipoNotificacion.MetaCumplida, meta.Id, TituloMetaCumplida, mensaje, meta.FechaCumplimiento!.Value);
        }

        // Cada insignia se otorga una sola vez por usuario, por lo que su identificador de catálogo identifica el evento.
        private static DatosNotificacion CrearDatosInsignia(InsigniaObtenida insignia) =>
            new DatosNotificacion(
                insignia.IdUsuario, TipoNotificacion.InsigniaLogro, insignia.Insignia.Id,
                TituloInsignia, insignia.Mensaje, insignia.FechaObtencion);

        // MetaPersonal admite como máximo dos decimales, por lo que "0.##" muestra el valor exacto, sin redondeo.
        private static string FormatearValor(decimal valor) => valor.ToString("0.##", culturaNumeros);
    }
}
