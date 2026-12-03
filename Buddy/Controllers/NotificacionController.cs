using System;
using System.Collections.Generic;
using System.Linq;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Gestiona el almacenamiento, la consulta y la lectura de las notificaciones de los usuarios.
    /// Es independiente de los módulos que generan notificaciones: cada módulo prepara sus datos
    /// y los registra mediante <see cref="Registrar"/>, que no duplica un evento ya notificado.
    /// </summary>
    /// <remarks>
    /// El identificador del usuario que reciben los métodos no sustituye la autenticación
    /// ni la autorización, que se implementarán durante la migración a Blazor.
    /// Limitaciones conocidas: los identificadores y los eventos repetidos se calculan con los datos
    /// en memoria de cada sesión, por lo que la concurrencia debe revisarse durante la migración a Blazor;
    /// un JSON con duplicados impide cargar las notificaciones aunque exista un respaldo válido, porque
    /// <see cref="RepositorioJson{T}"/> solo recurre al respaldo cuando el archivo principal no puede leerse;
    /// y las notificaciones antiguas no se depuran.
    /// </remarks>
    public class NotificacionController
    {
        /// <summary>
        /// Mensaje que puede mostrarse cuando un usuario no tiene notificaciones.
        /// </summary>
        public const string MensajeSinNotificaciones = "No tienes notificaciones.";

        private readonly List<Notificacion> notificaciones;
        private readonly NotificacionRepository repositorio;
        private int siguienteId;

        /// <summary>
        /// Inicializa el controlador de notificaciones con el repositorio predeterminado.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar las notificaciones o el archivo contiene duplicados.
        /// </exception>
        public NotificacionController()
            : this(new NotificacionRepository())
        {
        }

        /// <summary>
        /// Inicializa el controlador de notificaciones con el repositorio indicado, carga las notificaciones,
        /// comprueba que no haya duplicados y determina el siguiente identificador.
        /// </summary>
        /// <param name="repositorio">Repositorio utilizado para cargar y guardar las notificaciones.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando el repositorio es null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar las notificaciones o el archivo contiene
        /// identificadores repetidos o un mismo evento notificado más de una vez.
        /// </exception>
        public NotificacionController(NotificacionRepository repositorio)
        {
            this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
            notificaciones = repositorio.CargarNotificaciones();
            ValidarSinDuplicados(notificaciones);
            siguienteId = notificaciones.Count > 0 ? notificaciones.Max(n => n.Id) + 1 : 1;
        }

        /// <summary>
        /// Indica si las notificaciones se recuperaron desde la copia de respaldo.
        /// En ese caso el repositorio no permite guardar cambios.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo => repositorio.DatosRecuperadosDelRespaldo;

        /// <summary>
        /// Registra un lote de notificaciones. Todos los elementos se validan antes de guardar, incluidos
        /// los eventos ya notificados, que después se omiten para que un reintento no los duplique.
        /// Las notificaciones nuevas se guardan todas juntas: si algo falla, ninguna queda en memoria
        /// y sus identificadores no se consumen. Si no hay notificaciones nuevas, no se escribe ningún archivo.
        /// </summary>
        /// <param name="datos">Datos de las notificaciones que se desea registrar.</param>
        /// <returns>Nueva lista con las notificaciones registradas en esta llamada, o una lista vacía.</returns>
        /// <exception cref="ArgumentNullException">Se produce cuando el lote es null.</exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el lote contiene elementos null, eventos repetidos o datos inválidos.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando las notificaciones se recuperaron desde el respaldo y hay notificaciones nuevas que guardar.
        /// </exception>
        public List<Notificacion> Registrar(IEnumerable<DatosNotificacion> datos)
        {
            ArgumentNullException.ThrowIfNull(datos);
            List<DatosNotificacion> lote = datos.ToList();
            if (lote.Any(d => d == null))
                throw new ArgumentException("El lote contiene notificaciones vacías.");
            if (lote.Select(d => (d.IdUsuario, d.Tipo, d.IdOrigen)).Distinct().Count() != lote.Count)
                throw new ArgumentException("El lote contiene eventos repetidos.");
            List<Notificacion> nuevas = new List<Notificacion>();
            int id = siguienteId;
            foreach (DatosNotificacion d in lote)
            {
                // Se construye aunque el evento ya exista, para que todos los datos pasen por las validaciones del modelo.
                Notificacion candidata = new Notificacion(id, d.IdUsuario, d.Tipo, d.IdOrigen, d.Titulo, d.Mensaje, d.Fecha, null);
                if (!ExisteEvento(d.IdUsuario, d.Tipo, d.IdOrigen))
                {
                    nuevas.Add(candidata);
                    id++;
                }
            }
            if (nuevas.Count == 0)
                return new List<Notificacion>();
            repositorio.GuardarNotificaciones(notificaciones.Concat(nuevas).ToList());
            notificaciones.AddRange(nuevas);
            siguienteId = id;
            return nuevas;
        }

        /// <summary>
        /// Obtiene las notificaciones de un usuario, desde la más reciente hasta la más antigua y,
        /// a igual fecha, por identificador descendente. No genera notificaciones ni escribe archivos.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <param name="tipo">Tipo por el que se filtra, o null para obtener todos.</param>
        /// <param name="leida">true para obtener solo las leídas, false para las no leídas, o null para todas.</param>
        /// <returns>Nueva lista con las notificaciones, o una lista vacía si no hay coincidencias.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el identificador es menor o igual a cero o el tipo no es válido.
        /// </exception>
        public List<Notificacion> ObtenerNotificacionesUsuario(int idUsuario, TipoNotificacion? tipo = null, bool? leida = null)
        {
            ValidarUsuario(idUsuario);
            if (tipo != null && !Enum.IsDefined(tipo.Value))
                throw new ArgumentException("El tipo seleccionado no es válido.");
            return notificaciones
                .Where(n => n.IdUsuario == idUsuario && (tipo == null || n.Tipo == tipo) && (leida == null || n.Leida == leida))
                .OrderByDescending(n => n.Fecha)
                .ThenByDescending(n => n.Id)
                .ToList();
        }

        /// <summary>
        /// Cuenta las notificaciones no leídas de un usuario.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <returns>Cantidad de notificaciones no leídas.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el identificador es menor o igual a cero.</exception>
        public int ContarNoLeidas(int idUsuario)
        {
            ValidarUsuario(idUsuario);
            return notificaciones.Count(n => n.IdUsuario == idUsuario && !n.Leida);
        }

        /// <summary>
        /// Marca como leída una notificación del usuario. Si ya estaba leída, la devuelve sin cambios
        /// y sin escribir. Si el guardado falla, la memoria no cambia.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario al que debe pertenecer la notificación.</param>
        /// <param name="idNotificacion">Identificador de la notificación, mayor que cero.</param>
        /// <returns>La notificación marcada como leída.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún identificador no es válido o la notificación no existe para el usuario.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando las notificaciones se recuperaron desde el respaldo.
        /// </exception>
        public Notificacion MarcarComoLeida(int idUsuario, int idNotificacion)
        {
            ValidarUsuario(idUsuario);
            if (idNotificacion <= 0)
                throw new ArgumentException("La notificación seleccionada no es válida.");
            // Una notificación de otro usuario se trata como inexistente, sin revelar a quién pertenece.
            Notificacion notificacion = notificaciones.FirstOrDefault(n => n.Id == idNotificacion && n.IdUsuario == idUsuario)
                ?? throw new ArgumentException("La notificación seleccionada no existe.");
            if (notificacion.Leida)
                return notificacion;
            Notificacion leida = ComoLeida(notificacion, DateTime.Now);
            ReemplazarYGuardar(new List<Notificacion> { leida });
            return leida;
        }

        /// <summary>
        /// Marca como leídas todas las notificaciones no leídas del usuario, con una misma fecha de lectura
        /// y un solo guardado. Si no hay ninguna, no escribe. Si el guardado falla, la memoria no cambia.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <returns>Cantidad de notificaciones marcadas como leídas.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el identificador es menor o igual a cero.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando las notificaciones se recuperaron desde el respaldo y hay notificaciones por marcar.
        /// </exception>
        public int MarcarTodasComoLeidas(int idUsuario)
        {
            ValidarUsuario(idUsuario);
            DateTime ahora = DateTime.Now;
            List<Notificacion> leidas = notificaciones
                .Where(n => n.IdUsuario == idUsuario && !n.Leida)
                .Select(n => ComoLeida(n, ahora))
                .ToList();
            if (leidas.Count > 0)
                ReemplazarYGuardar(leidas);
            return leidas.Count;
        }

        private static Notificacion ComoLeida(Notificacion n, DateTime fechaLectura) =>
            new Notificacion(n.Id, n.IdUsuario, n.Tipo, n.IdOrigen, n.Titulo, n.Mensaje, n.Fecha, fechaLectura);

        // Guarda primero una copia con los reemplazos; la memoria solo cambia si el guardado tuvo éxito.
        private void ReemplazarYGuardar(List<Notificacion> reemplazos)
        {
            List<Notificacion> copia = notificaciones
                .Select(n => reemplazos.FirstOrDefault(r => r.Id == n.Id) ?? n)
                .ToList();
            repositorio.GuardarNotificaciones(copia);
            notificaciones.Clear();
            notificaciones.AddRange(copia);
        }

        private bool ExisteEvento(int idUsuario, TipoNotificacion tipo, int idOrigen) =>
            notificaciones.Any(n => n.IdUsuario == idUsuario && n.Tipo == tipo && n.IdOrigen == idOrigen);

        private static void ValidarUsuario(int idUsuario)
        {
            if (idUsuario <= 0)
                throw new ArgumentException("El usuario seleccionado no es válido.");
        }

        private static void ValidarSinDuplicados(List<Notificacion> cargadas)
        {
            if (cargadas.Select(n => n.Id).Distinct().Count() != cargadas.Count)
                throw new InvalidOperationException(
                    "El archivo de notificaciones contiene identificadores repetidos.");
            if (cargadas.Select(n => (n.IdUsuario, n.Tipo, n.IdOrigen)).Distinct().Count() != cargadas.Count)
                throw new InvalidOperationException(
                    "El archivo de notificaciones contiene un mismo evento notificado más de una vez.");
        }
    }
}
