using System;
using System.Text.Json.Serialization;

namespace Buddy.Models
{
    /// <summary>
    /// Representa un grupo de series que un usuario realizó en un ejercicio de una rutina asignada, todas con el
    /// mismo peso y la misma cantidad de repeticiones. Valida sus datos al crearse, también cuando se carga desde
    /// el JSON, y es inmutable.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Un ejercicio se identifica por <see cref="IdRutina"/> e <see cref="IdEjercicioRutina"/>: el identificador del
    /// ejercicio solo es único dentro de su rutina y no es global. La identidad no garantiza que el ejercicio conserve
    /// siempre el mismo significado, porque su nombre y su contenido pueden modificarse manteniendo el identificador.
    /// <see cref="NombreEjercicio"/> es el nombre que tenía el ejercicio al registrarse, no necesariamente al
    /// entrenar, porque las rutinas no conservan versiones; nunca se actualiza de forma retroactiva.
    /// </para>
    /// <para>
    /// Los valores son los realizados por el usuario, no los prescritos en <see cref="EjercicioRutina"/>. El peso es la
    /// carga externa en kilogramos: cero indica que no hubo carga externa adicional, no que no hubo entrenamiento, y el
    /// peso corporal nunca se suma. No se representan cargas negativas de ejercicios asistidos ni otras unidades.
    /// Los límites son restricciones técnicas para detectar errores de digitación, no recomendaciones de
    /// entrenamiento. Los valores nunca se redondean y las validaciones no dependen del reloj del equipo.
    /// </para>
    /// </remarks>
    public class RegistroPesoEntrenamiento
    {
        /// <summary>
        /// Peso máximo admitido, en kilogramos. El mínimo es cero.
        /// </summary>
        public const decimal PesoMaximoKg = 1000m;

        /// <summary>
        /// Cantidad máxima de decimales permitida en el peso.
        /// </summary>
        public const int DecimalesMaximos = 2;

        /// <summary>
        /// Cantidad máxima de series de un registro. El mínimo es uno.
        /// </summary>
        public const int SeriesMaximas = 50;

        /// <summary>
        /// Cantidad máxima de repeticiones por serie. El mínimo es uno.
        /// </summary>
        public const int RepeticionesMaximas = 500;

        /// <summary>
        /// Cantidad máxima de caracteres del nombre del ejercicio, igual a la permitida al crear o modificar rutinas.
        /// </summary>
        public const int LongitudMaximaNombreEjercicio = 100;

        /// <summary>
        /// Obtiene el identificador único del registro.
        /// </summary>
        public int Id { get; private set; }

        /// <summary>
        /// Obtiene el identificador del usuario que realizó el entrenamiento.
        /// </summary>
        public int IdUsuario { get; private set; }

        /// <summary>
        /// Obtiene el identificador de la asignación con la que se validó el registro.
        /// </summary>
        public int IdAsignacionRutina { get; private set; }

        /// <summary>
        /// Obtiene el identificador de la rutina a la que pertenece el ejercicio.
        /// </summary>
        public int IdRutina { get; private set; }

        /// <summary>
        /// Obtiene el identificador del ejercicio dentro de su rutina. No es un identificador global.
        /// </summary>
        public int IdEjercicioRutina { get; private set; }

        /// <summary>
        /// Obtiene el nombre que tenía el ejercicio en el momento del registro.
        /// </summary>
        public string NombreEjercicio { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora en que se realizó el entrenamiento.
        /// </summary>
        public DateTime FechaEntrenamiento { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora en que se registró el entrenamiento en el sistema.
        /// </summary>
        public DateTime FechaRegistro { get; private set; }

        /// <summary>
        /// Obtiene la carga externa utilizada, en kilogramos.
        /// </summary>
        public decimal PesoKg { get; private set; }

        /// <summary>
        /// Obtiene la cantidad de series realizadas con este peso y estas repeticiones.
        /// </summary>
        public int Series { get; private set; }

        /// <summary>
        /// Obtiene la cantidad de repeticiones realizadas en cada serie.
        /// </summary>
        public int Repeticiones { get; private set; }

        /// <summary>
        /// Inicializa un registro de peso de entrenamiento y valida que sus datos cumplan las reglas establecidas.
        /// Las excepciones se lanzan sin nombre de parámetro para que el mensaje pueda mostrarse al usuario.
        /// </summary>
        /// <param name="id">Identificador único del registro, mayor que cero.</param>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <param name="idAsignacionRutina">Identificador de la asignación, mayor que cero.</param>
        /// <param name="idRutina">Identificador de la rutina, mayor que cero.</param>
        /// <param name="idEjercicioRutina">Identificador del ejercicio dentro de la rutina, mayor que cero.</param>
        /// <param name="nombreEjercicio">
        /// Nombre del ejercicio, obligatorio y de hasta <see cref="LongitudMaximaNombreEjercicio"/> caracteres;
        /// se guarda sin espacios al inicio ni al final.
        /// </param>
        /// <param name="fechaEntrenamiento">Fecha y hora del entrenamiento; no puede ser posterior al registro.</param>
        /// <param name="fechaRegistro">Fecha y hora del registro.</param>
        /// <param name="pesoKg">Carga externa, entre 0 y <see cref="PesoMaximoKg"/>, inclusive.</param>
        /// <param name="series">Series realizadas, entre 1 y <see cref="SeriesMaximas"/>, inclusive.</param>
        /// <param name="repeticiones">Repeticiones por serie, entre 1 y <see cref="RepeticionesMaximas"/>, inclusive.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Se produce cuando el identificador del registro es menor o igual a cero.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún dato no cumple las reglas del registro o las fechas son incoherentes.
        /// </exception>
        [JsonConstructor]
        public RegistroPesoEntrenamiento(
            int id,
            int idUsuario,
            int idAsignacionRutina,
            int idRutina,
            int idEjercicioRutina,
            string nombreEjercicio,
            DateTime fechaEntrenamiento,
            DateTime fechaRegistro,
            decimal pesoKg,
            int series,
            int repeticiones)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));
            if (idUsuario <= 0)
                throw new ArgumentException("El registro debe pertenecer a un usuario.");
            if (idAsignacionRutina <= 0)
                throw new ArgumentException("El registro debe pertenecer a una asignación de rutina.");
            if (idRutina <= 0)
                throw new ArgumentException("El registro debe pertenecer a una rutina.");
            if (idEjercicioRutina <= 0)
                throw new ArgumentException("El registro debe pertenecer a un ejercicio de la rutina.");
            if (string.IsNullOrWhiteSpace(nombreEjercicio))
                throw new ArgumentException("El nombre del ejercicio es obligatorio.");
            if (nombreEjercicio.Trim().Length > LongitudMaximaNombreEjercicio)
                throw new ArgumentException(
                    $"El nombre del ejercicio no puede superar {LongitudMaximaNombreEjercicio} caracteres.");
            if (fechaEntrenamiento == default)
                throw new ArgumentException("La fecha del entrenamiento es obligatoria.");
            if (fechaRegistro == default)
                throw new ArgumentException("La fecha de registro es obligatoria.");
            if (fechaEntrenamiento > fechaRegistro)
                throw new ArgumentException("La fecha del entrenamiento no puede ser posterior a su fecha de registro.");
            if (pesoKg < 0 || pesoKg > PesoMaximoKg)
                throw new ArgumentException($"El peso debe estar entre 0 y {PesoMaximoKg} kg.");
            // Se rechaza en lugar de redondear, para no guardar un valor distinto del ingresado.
            if (decimal.Round(pesoKg, DecimalesMaximos) != pesoKg)
                throw new ArgumentException($"El peso admite como máximo {DecimalesMaximos} decimales.");
            if (series < 1 || series > SeriesMaximas)
                throw new ArgumentException($"Las series deben estar entre 1 y {SeriesMaximas}.");
            if (repeticiones < 1 || repeticiones > RepeticionesMaximas)
                throw new ArgumentException($"Las repeticiones deben estar entre 1 y {RepeticionesMaximas}.");
            Id = id;
            IdUsuario = idUsuario;
            IdAsignacionRutina = idAsignacionRutina;
            IdRutina = idRutina;
            IdEjercicioRutina = idEjercicioRutina;
            NombreEjercicio = nombreEjercicio.Trim();
            FechaEntrenamiento = fechaEntrenamiento;
            FechaRegistro = fechaRegistro;
            PesoKg = pesoKg;
            Series = series;
            Repeticiones = repeticiones;
        }
    }
}
