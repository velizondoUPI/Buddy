using System;
using System.Text.Json.Serialization;

namespace Buddy.Models
{
    /// <summary>
    /// Representa una sesión semanal de una clase del gimnasio,
    /// definida por un día de la semana y una hora de inicio y de finalización.
    /// Las horas se expresan en horas y minutos exactos, y la sesión
    /// no puede extenderse más allá de la medianoche.
    /// </summary>
    public class HorarioClase
    {
        /// <summary>
        /// Duración mínima permitida de una sesión, en minutos.
        /// </summary>
        public const int DuracionMinimaMinutos = 15;

        /// <summary>
        /// Duración máxima permitida de una sesión, en minutos.
        /// </summary>
        public const int DuracionMaximaMinutos = 240;

        /// <summary>
        /// Obtiene el día de la semana en que se imparte la sesión.
        /// </summary>
        public DiaSemana Dia { get; private set; }

        /// <summary>
        /// Obtiene la hora de inicio de la sesión.
        /// </summary>
        public TimeOnly HoraInicio { get; private set; }

        /// <summary>
        /// Obtiene la hora de finalización de la sesión.
        /// </summary>
        public TimeOnly HoraFin { get; private set; }

        /// <summary>
        /// Obtiene la duración de la sesión en minutos. No se almacena en el JSON.
        /// </summary>
        [JsonIgnore]
        public int DuracionMinutos => (int)(HoraFin - HoraInicio).TotalMinutes;

        /// <summary>
        /// Inicializa un horario de clase y valida sus datos.
        /// </summary>
        /// <param name="dia">Día de la semana de la sesión.</param>
        /// <param name="horaInicio">Hora de inicio, en horas y minutos exactos.</param>
        /// <param name="horaFin">
        /// Hora de finalización, en horas y minutos exactos y posterior a la de inicio.
        /// </param>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el horario no cumple las reglas descritas
        /// en <see cref="ObtenerErrorValidacion"/>.
        /// </exception>
        [JsonConstructor]
        public HorarioClase(DiaSemana dia, TimeOnly horaInicio, TimeOnly horaFin)
        {
            // El mensaje indica qué dato falla, porque una regla puede involucrar varios parámetros.
            string? error = ObtenerErrorValidacion(dia, horaInicio, horaFin);
            if (error != null)
                throw new ArgumentException(error);
            Dia = dia;
            HoraInicio = horaInicio;
            HoraFin = horaFin;
        }

        /// <summary>
        /// Comprueba las reglas de un horario sin crearlo, para que el modelo
        /// y el controlador apliquen exactamente las mismas reglas.
        /// </summary>
        /// <param name="dia">Día de la semana de la sesión.</param>
        /// <param name="horaInicio">Hora de inicio de la sesión.</param>
        /// <param name="horaFin">Hora de finalización de la sesión.</param>
        /// <returns>
        /// null si el horario es válido; en caso contrario, el motivo:
        /// día no definido, horas con segundos o fracciones de segundo,
        /// finalización no posterior al inicio o duración fuera de
        /// <see cref="DuracionMinimaMinutos"/> y <see cref="DuracionMaximaMinutos"/>.
        /// </returns>
        public static string? ObtenerErrorValidacion(DiaSemana dia, TimeOnly horaInicio, TimeOnly horaFin)
        {
            if (!Enum.IsDefined(dia))
                return "El día del horario no es válido.";
            if (!EsMinutoExacto(horaInicio) || !EsMinutoExacto(horaFin))
                return "Las horas deben indicarse en horas y minutos, sin segundos.";
            if (horaFin <= horaInicio)
                return "La hora de finalización debe ser posterior a la hora de inicio.";
            double duracion = (horaFin - horaInicio).TotalMinutes;
            if (duracion < DuracionMinimaMinutos || duracion > DuracionMaximaMinutos)
                return $"La duración debe estar entre {DuracionMinimaMinutos} y {DuracionMaximaMinutos} minutos.";
            return null;
        }

        /// <summary>
        /// Indica si este horario coincide en algún momento con otro el mismo día.
        /// Dos horarios consecutivos, en los que uno termina cuando el otro
        /// empieza, no se superponen.
        /// </summary>
        /// <param name="otro">Horario con el que se compara.</param>
        /// <returns>true si ambos horarios comparten día y algún intervalo de tiempo.</returns>
        /// <exception cref="ArgumentNullException">Se produce cuando el otro horario es null.</exception>
        public bool SeSuperponeCon(HorarioClase otro)
        {
            ArgumentNullException.ThrowIfNull(otro);
            return Dia == otro.Dia && HoraInicio < otro.HoraFin && otro.HoraInicio < HoraFin;
        }

        /// <summary>
        /// Indica si una hora está expresada en horas y minutos exactos,
        /// sin segundos ni fracciones de segundo. Se utiliza al registrar
        /// horarios y al validar los filtros de búsqueda de clases.
        /// </summary>
        /// <param name="hora">Hora que se desea comprobar.</param>
        /// <returns>true si la hora no tiene segundos ni fracciones de segundo.</returns>
        public static bool EsMinutoExacto(TimeOnly hora) => hora.Ticks % TimeSpan.TicksPerMinute == 0;
    }
}
