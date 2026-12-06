using System;
using System.Text.Json.Serialization;

namespace Buddy.Models
{
    /// <summary>
    /// Representa una notificación dirigida a un usuario, originada por un evento del sistema.
    /// Valida sus datos al crearse, también cuando se carga desde el JSON, y es inmutable:
    /// marcarla como leída produce una nueva instancia.
    /// </summary>
    /// <remarks>
    /// El título y el mensaje se conservan tal como se generaron, aunque después cambien
    /// los datos del evento que la originó.
    /// </remarks>
    public class Notificacion
    {
        /// <summary>
        /// Longitud máxima permitida para el título.
        /// </summary>
        public const int LongitudMaximaTitulo = 100;

        /// <summary>
        /// Longitud máxima permitida para el mensaje.
        /// </summary>
        public const int LongitudMaximaMensaje = 500;

        /// <summary>
        /// Obtiene el identificador único de la notificación.
        /// </summary>
        public int Id { get; private set; }

        /// <summary>
        /// Obtiene el identificador del usuario que recibe la notificación.
        /// </summary>
        public int IdUsuario { get; private set; }

        /// <summary>
        /// Obtiene el tipo de evento que originó la notificación.
        /// </summary>
        public TipoNotificacion Tipo { get; private set; }

        /// <summary>
        /// Obtiene el identificador del registro que originó la notificación, por ejemplo una asignación.
        /// Junto con el usuario y el tipo identifica el evento, y evita notificarlo dos veces.
        /// </summary>
        public int IdOrigen { get; private set; }

        /// <summary>
        /// Obtiene el título de la notificación, sin espacios sobrantes al inicio ni al final.
        /// </summary>
        public string Titulo { get; private set; }

        /// <summary>
        /// Obtiene el mensaje de la notificación, sin espacios sobrantes al inicio ni al final.
        /// </summary>
        public string Mensaje { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora del evento que originó la notificación.
        /// </summary>
        public DateTime Fecha { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora en que el usuario leyó la notificación, o null si no la ha leído.
        /// </summary>
        public DateTime? FechaLectura { get; private set; }

        /// <summary>
        /// Indica si la notificación fue leída. Se deduce de <see cref="FechaLectura"/> y no se almacena en el JSON.
        /// </summary>
        [JsonIgnore]
        public bool Leida => FechaLectura != null;

        /// <summary>
        /// Inicializa una notificación y valida que sus datos cumplan las reglas establecidas.
        /// Las excepciones se lanzan sin nombre de parámetro para que el mensaje pueda mostrarse al usuario.
        /// </summary>
        /// <param name="id">Identificador único de la notificación, mayor que cero.</param>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <param name="tipo">Tipo de evento que originó la notificación.</param>
        /// <param name="idOrigen">Identificador del registro que originó la notificación, mayor que cero.</param>
        /// <param name="titulo">Título obligatorio de hasta <see cref="LongitudMaximaTitulo"/> caracteres.</param>
        /// <param name="mensaje">Mensaje obligatorio de hasta <see cref="LongitudMaximaMensaje"/> caracteres.</param>
        /// <param name="fecha">Fecha y hora del evento.</param>
        /// <param name="fechaLectura">Fecha y hora de lectura, o null. No puede ser anterior a la notificación.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Se produce cuando el identificador de la notificación es menor o igual a cero.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún dato no cumple las reglas de la notificación o las fechas son incoherentes.
        /// </exception>
        [JsonConstructor]
        public Notificacion(
            int id,
            int idUsuario,
            TipoNotificacion tipo,
            int idOrigen,
            string titulo,
            string mensaje,
            DateTime fecha,
            DateTime? fechaLectura)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));
            if (idUsuario <= 0)
                throw new ArgumentException("La notificación debe pertenecer a un usuario.");
            if (!Enum.IsDefined(tipo))
                throw new ArgumentException("El tipo de la notificación no es válido.");
            if (idOrigen <= 0)
                throw new ArgumentException("La notificación debe indicar el evento que la originó.");
            string tituloLimpio = ValidarTexto(titulo, LongitudMaximaTitulo, "El título de la notificación");
            string mensajeLimpio = ValidarTexto(mensaje, LongitudMaximaMensaje, "El mensaje de la notificación");
            if (fecha == default)
                throw new ArgumentException("La fecha de la notificación es obligatoria.");
            if (fechaLectura == default(DateTime))
                throw new ArgumentException("La fecha de lectura no es válida.");
            if (fechaLectura < fecha)
                throw new ArgumentException("La fecha de lectura no puede ser anterior a la notificación.");
            Id = id;
            IdUsuario = idUsuario;
            Tipo = tipo;
            IdOrigen = idOrigen;
            Titulo = tituloLimpio;
            Mensaje = mensajeLimpio;
            Fecha = fecha;
            FechaLectura = fechaLectura;
        }

        private static string ValidarTexto(string? texto, int longitudMaxima, string dato)
        {
            if (string.IsNullOrWhiteSpace(texto))
                throw new ArgumentException($"{dato} es obligatorio.");
            string limpio = texto.Trim();
            if (limpio.Length > longitudMaxima)
                throw new ArgumentException($"{dato} no puede superar {longitudMaxima} caracteres.");
            return limpio;
        }
    }
}
