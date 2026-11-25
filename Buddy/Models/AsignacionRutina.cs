using System;
using System.Text.Json.Serialization;

namespace Buddy.Models
{
    /// <summary>
    /// Representa la asignación de una rutina de entrenamiento
    /// a un usuario por parte de un entrenador.
    /// Almacena las fechas, la frecuencia semanal y las indicaciones,
    /// y permite determinar su estado y verificar solapamientos.
    /// </summary>
    public class AsignacionRutina
    {

        /// <summary>
        /// Obtiene el identificador único de la asignación.
        /// </summary>
        public int Id { get; private set; }


        /// <summary>
        /// Obtiene el identificador del usuario al que se asignó la rutina.
        /// </summary>
        public int IdUsuario { get; private set; }

        public int IdEntrenador { get; private set; }

        public int IdRutina { get; private set; }

        public DateTime FechaInicio { get; private set; }

        public DateTime FechaFin { get; private set; }

        
        public int FrecuenciaSemanal { get; private set; }

        public string? Indicaciones { get; private set; }

        public DateTime FechaCreacion { get; private set; }



        /// <summary>
        /// Obtiene el estado actual de la asignación según
        /// las fechas de inicio y finalización.
        /// El estado puede ser Programada, Activa o Finalizada.
        /// Esta propiedad no se incluye en la serialización JSON.
        /// </summary>
        [JsonIgnore]
        public EstadoAsignacion Estado => CalcularEstado(DateTime.Today);


        /// <summary>
        /// Inicializa una nueva asignación de rutina y valida
        /// los identificadores, las fechas, la frecuencia semanal
        /// y la fecha de creación.
        /// </summary>
        /// <param name="id">
        /// Identificador único de la asignación.
        /// </param>
        /// <param name="idUsuario">
        /// Identificador del usuario que recibirá la rutina.
        /// </param>
        /// <param name="idEntrenador">
        /// Identificador del entrenador responsable.
        /// </param>
        /// <param name="idRutina">
        /// Identificador de la rutina asignada.
        /// </param>
        /// <param name="fechaInicio">
        /// Fecha en que comienza la asignación.
        /// </param>
        /// <param name="fechaFin">
        /// Fecha en que termina la asignación.
        /// </param>
        /// <param name="frecuenciaSemanal">
        /// Cantidad de días de entrenamiento por semana, entre 1 y 7.
        /// </param>
        /// <param name="indicaciones">
        /// Indicaciones adicionales de la asignación.
        /// </param>
        /// <param name="fechaCreacion">
        /// Fecha y hora en que se creó la asignación.
        /// </param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Se produce cuando el identificador de la asignación
        /// es menor o igual a cero.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún identificador relacionado no es válido,
        /// la fecha de finalización es anterior a la fecha de inicio,
        /// la frecuencia semanal está fuera del rango permitido
        /// o no se proporciona una fecha de creación válida.
        /// </exception>
        [JsonConstructor]
        public AsignacionRutina(
            int id,
            int idUsuario,
            int idEntrenador,
            int idRutina,
            DateTime fechaInicio,
            DateTime fechaFin,
            int frecuenciaSemanal,
            string? indicaciones,
            DateTime fechaCreacion)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));

            if (idUsuario <= 0)
                throw new ArgumentException(
                    "La asignación debe tener un usuario.", nameof(idUsuario));

            if (idEntrenador <= 0)
                throw new ArgumentException(
                    "La asignación debe tener un entrenador.", nameof(idEntrenador));

            if (idRutina <= 0)
                throw new ArgumentException(
                    "La asignación debe tener una rutina.", nameof(idRutina));

            if (fechaFin.Date < fechaInicio.Date)
                throw new ArgumentException(
                    "La fecha de finalización no puede ser anterior a la fecha de inicio.",
                    nameof(fechaFin));

            if (frecuenciaSemanal < 1 || frecuenciaSemanal > 7)
                throw new ArgumentException(
                    "La frecuencia semanal debe estar entre 1 y 7 días.",
                    nameof(frecuenciaSemanal));

            if (fechaCreacion == default)
                throw new ArgumentException(
                    "La fecha de creación es obligatoria.", nameof(fechaCreacion));

            Id = id;
            IdUsuario = idUsuario;
            IdEntrenador = idEntrenador;
            IdRutina = idRutina;
            FechaInicio = fechaInicio.Date;
            FechaFin = fechaFin.Date;
            FrecuenciaSemanal = frecuenciaSemanal;
            Indicaciones = string.IsNullOrWhiteSpace(indicaciones)
                ? null
                : indicaciones.Trim();
            FechaCreacion = fechaCreacion;
        }


        /// <summary>
        /// Calcula el estado de la asignación utilizando
        /// sus fechas de inicio y finalización.
        /// </summary>
        /// <param name="hoy">
        /// Fecha de referencia para calcular el estado.
        /// </param>
        /// <returns>
        /// Estado de la asignación: Programada, Activa o Finalizada.
        /// </returns>
        public EstadoAsignacion CalcularEstado(DateTime hoy)
        {
            return CalcularEstado(FechaInicio, FechaFin, hoy);
        }



        /// <summary>
        /// Determina el estado de una asignación a partir
        /// de un período de fechas y una fecha de referencia.
        /// </summary>
        /// <param name="fechaInicio">
        /// Fecha de inicio del período de asignación.
        /// </param>
        /// <param name="fechaFin">
        /// Fecha de finalización del período de asignación.
        /// </param>
        /// <param name="hoy">
        /// Fecha utilizada para determinar el estado.
        /// </param>
        /// <returns>
        /// Programada si la fecha de referencia es anterior al inicio,
        /// Finalizada si es posterior al final,
        /// o Activa si se encuentra dentro del período.
        /// </returns>
        public static EstadoAsignacion CalcularEstado(
            DateTime fechaInicio,
            DateTime fechaFin,
            DateTime hoy)
        {
            if (hoy.Date < fechaInicio.Date)
                return EstadoAsignacion.Programada;

            if (hoy.Date > fechaFin.Date)
                return EstadoAsignacion.Finalizada;

            return EstadoAsignacion.Activa;
        }



        /// <summary>
        /// Determina si el período de la asignación se superpone
        /// total o parcialmente con otro período de fechas.
        /// Los períodos que comparten una fecha límite
        /// también se consideran solapados.
        /// </summary>
        /// <param name="fechaInicio">
        /// Fecha de inicio del período que se desea comparar.
        /// </param>
        /// <param name="fechaFin">
        /// Fecha de finalización del período que se desea comparar.
        /// </param>
        /// <returns>
        /// true si ambos períodos se superponen;
        /// false si no comparten ninguna fecha.
        /// </returns>
        public bool SeSolapaCon(DateTime fechaInicio, DateTime fechaFin)
        {
            return FechaInicio <= fechaFin.Date && fechaInicio.Date <= FechaFin;
        }
    }
}
