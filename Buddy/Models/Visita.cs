using System;
using System.Text.Json.Serialization;

namespace Buddy.Models
{
    /// <summary>
    /// Representa una visita de un usuario a las instalaciones, desde su entrada hasta su salida.
    /// Valida sus datos al crearse, también cuando se carga desde el JSON, y es inmutable:
    /// registrar la salida produce una nueva instancia.
    /// </summary>
    /// <remarks>
    /// La entrada y la salida se guardan como fecha y hora completas, por lo que una visita puede
    /// terminar en un día distinto del de su entrada. Las validaciones no dependen del reloj del equipo.
    /// </remarks>
    public class Visita
    {
        /// <summary>
        /// Obtiene el identificador único de la visita.
        /// </summary>
        public int Id { get; private set; }

        /// <summary>
        /// Obtiene el identificador del usuario que realizó la visita.
        /// </summary>
        public int IdUsuario { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora de entrada.
        /// </summary>
        public DateTime FechaHoraEntrada { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora de salida, o null mientras la visita está en curso.
        /// </summary>
        public DateTime? FechaHoraSalida { get; private set; }

        /// <summary>
        /// Obtiene el día de la visita, que corresponde al día de entrada. No se almacena en el JSON.
        /// </summary>
        [JsonIgnore]
        public DateTime Fecha => FechaHoraEntrada.Date;

        /// <summary>
        /// Indica si la visita sigue en curso, es decir, si aún no tiene salida. No se almacena en el JSON.
        /// </summary>
        [JsonIgnore]
        public bool EnCurso => FechaHoraSalida == null;

        /// <summary>
        /// Obtiene la duración de la visita, o null si sigue en curso. No se almacena en el JSON.
        /// </summary>
        [JsonIgnore]
        public TimeSpan? Duracion => FechaHoraSalida - FechaHoraEntrada;

        /// <summary>
        /// Inicializa una visita y valida que sus datos cumplan las reglas establecidas.
        /// Las excepciones se lanzan sin nombre de parámetro para que el mensaje pueda mostrarse al usuario.
        /// </summary>
        /// <param name="id">Identificador único de la visita, mayor que cero.</param>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <param name="fechaHoraEntrada">Fecha y hora de entrada.</param>
        /// <param name="fechaHoraSalida">Fecha y hora de salida, posterior a la entrada, o null si la visita sigue en curso.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Se produce cuando el identificador de la visita es menor o igual a cero.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún dato no cumple las reglas de la visita o las fechas son incoherentes.
        /// </exception>
        [JsonConstructor]
        public Visita(int id, int idUsuario, DateTime fechaHoraEntrada, DateTime? fechaHoraSalida)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));
            if (idUsuario <= 0)
                throw new ArgumentException("La visita debe pertenecer a un usuario.");
            if (fechaHoraEntrada == default)
                throw new ArgumentException("La fecha y hora de entrada es obligatoria.");
            if (fechaHoraSalida == default(DateTime))
                throw new ArgumentException("La fecha y hora de salida no es válida.");
            if (fechaHoraSalida <= fechaHoraEntrada)
                throw new ArgumentException("La hora de salida debe ser posterior a la hora de entrada.");
            Id = id;
            IdUsuario = idUsuario;
            FechaHoraEntrada = fechaHoraEntrada;
            FechaHoraSalida = fechaHoraSalida;
        }
    }
}
