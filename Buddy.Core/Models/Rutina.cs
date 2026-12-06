using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Buddy.Models
{

    /// <summary>
    /// Representa una rutina de entrenamiento creada por un entrenador
    /// dentro del sistema Buddy.
    /// Almacena su información general, días de entrenamiento,
    /// ejercicios asociados y estado, y valida la consistencia
    /// de sus datos al momento de su creación.
    /// </summary>
    public class Rutina
    {
        public int Id { get; private set; }

        public string Nombre { get; private set; }

        public ObjetivoRutina Objetivo { get; private set; }

        public NivelDificultad Dificultad { get; private set; }

        public string Descripcion { get; private set; }

        public int DuracionMinutos { get; private set; }

        
        public IReadOnlyList<DiaSemana> DiasEntrenamiento { get; private set; }

        
        public IReadOnlyList<EjercicioRutina> Ejercicios { get; private set; }

        public int IdEntrenadorCreador { get; private set; }

        public DateTime FechaCreacion { get; private set; }

        public EstadoRutina Estado { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora de la última modificación de la rutina.
        /// Es null si la rutina nunca se ha modificado.
        /// </summary>
        public DateTime? FechaModificacion { get; private set; }

        /// <summary>
        /// Obtiene el identificador que recibirá el próximo ejercicio nuevo.
        /// Solo aumenta: los identificadores de ejercicios eliminados
        /// no se vuelven a utilizar, ni siquiera después de reiniciar.
        /// No conserva versiones históricas de los ejercicios
        /// modificados o eliminados.
        /// </summary>
        public int SiguienteIdEjercicio { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora en que la rutina se eliminó de forma lógica.
        /// Es null si la rutina está activa o si se eliminó antes de existir
        /// este dato. Es independiente de FechaModificacion, que solo indica
        /// cambios en el contenido de la rutina.
        /// </summary>
        public DateTime? FechaEliminacion { get; private set; }



        /// <summary>
        /// Inicializa una nueva rutina de entrenamiento y valida
        /// que sus datos generales, días y ejercicios asociados
        /// cumplan con los requisitos establecidos.
        /// </summary>
        /// <param name="id">
        /// Identificador único de la rutina, mayor que cero.
        /// </param>
        /// <param name="nombre">
        /// Nombre obligatorio de la rutina.
        /// </param>
        /// <param name="objetivo">
        /// Objetivo principal de entrenamiento de la rutina.
        /// </param>
        /// <param name="dificultad">
        /// Nivel de dificultad de la rutina.
        /// </param>
        /// <param name="descripcion">
        /// Descripción obligatoria de la rutina.
        /// </param>
        /// <param name="duracionMinutos">
        /// Duración estimada de la rutina en minutos,
        /// que debe ser mayor que cero.
        /// </param>
        /// <param name="diasEntrenamiento">
        /// Días programados para realizar la rutina.
        /// Debe contener al menos un día válido y sin duplicados.
        /// </param>
        /// <param name="ejercicios">
        /// Ejercicios asociados a la rutina.
        /// Debe contener al menos un ejercicio, sin identificadores
        /// duplicados ni posiciones repetidas dentro de un mismo día.
        /// Cada ejercicio debe pertenecer a un día programado
        /// y cada día debe tener al menos un ejercicio.
        /// </param>
        /// <param name="idEntrenadorCreador">
        /// Identificador del entrenador que creó la rutina,
        /// que debe ser mayor que cero.
        /// </param>
        /// <param name="fechaCreacion">
        /// Fecha y hora de creación de la rutina.
        /// </param>
        /// <param name="estado">
        /// Estado registrado de la rutina.
        /// </param>
        /// <param name="fechaModificacion">
        /// Fecha y hora de la última modificación, o null si la rutina
        /// nunca se ha modificado. No puede ser anterior a la fecha de creación.
        /// </param>
        /// <param name="siguienteIdEjercicio">
        /// Identificador que recibirá el próximo ejercicio nuevo.
        /// Si es cero, por ejemplo en archivos JSON anteriores a este dato,
        /// se calcula como el identificador de ejercicio más alto más uno.
        /// </param>
        /// <param name="fechaEliminacion">
        /// Fecha y hora de la eliminación lógica, o null. Solo se permite
        /// en rutinas eliminadas y no puede ser anterior a la fecha
        /// de creación ni a la fecha de modificación.
        /// </param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Se produce cuando el identificador de la rutina
        /// es menor o igual a cero, o cuando el siguiente
        /// identificador de ejercicio es negativo.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún dato obligatorio es inválido,
        /// la duración no es positiva, los días o ejercicios
        /// no cumplen con las restricciones establecidas,
        /// el entrenador creador no es válido,
        /// la fecha de creación no está definida,
        /// el estado de la rutina no es válido,
        /// la fecha de modificación es anterior a la de creación
        /// el siguiente identificador de ejercicio no es mayor
        /// que los identificadores existentes, o la fecha de eliminación
        /// se indica en una rutina no eliminada o es anterior
        /// a la fecha de creación o de modificación.
        /// </exception>
        [JsonConstructor]
        public Rutina(
            int id,
            string nombre,
            ObjetivoRutina objetivo,
            NivelDificultad dificultad,
            string descripcion,
            int duracionMinutos,
            IReadOnlyList<DiaSemana> diasEntrenamiento,
            IReadOnlyList<EjercicioRutina> ejercicios,
            int idEntrenadorCreador,
            DateTime fechaCreacion,
            EstadoRutina estado,
            DateTime? fechaModificacion = null,
            int siguienteIdEjercicio = 0,
            DateTime? fechaEliminacion = null)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));

            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException(
                    "El nombre de la rutina es obligatorio.", nameof(nombre));

            if (!Enum.IsDefined(objetivo))
                throw new ArgumentException(
                    "El objetivo de la rutina no es válido.", nameof(objetivo));

            if (!Enum.IsDefined(dificultad))
                throw new ArgumentException(
                    "El nivel de dificultad no es válido.", nameof(dificultad));

            if (string.IsNullOrWhiteSpace(descripcion))
                throw new ArgumentException(
                    "La descripción de la rutina es obligatoria.", nameof(descripcion));

            if (duracionMinutos <= 0)
                throw new ArgumentException(
                    "La duración estimada debe ser mayor que cero.", nameof(duracionMinutos));

            if (diasEntrenamiento == null || diasEntrenamiento.Count == 0)
                throw new ArgumentException(
                    "La rutina debe tener al menos un día de entrenamiento.",
                    nameof(diasEntrenamiento));

            if (diasEntrenamiento.Any(d => !Enum.IsDefined(d)) ||
                diasEntrenamiento.Distinct().Count() != diasEntrenamiento.Count)
                throw new ArgumentException(
                    "Los días de entrenamiento no son válidos.", nameof(diasEntrenamiento));

            if (ejercicios == null || ejercicios.Count == 0 || ejercicios.Any(e => e == null))
                throw new ArgumentException(
                    "La rutina debe contener al menos un ejercicio.", nameof(ejercicios));

            if (ejercicios.Any(e => !diasEntrenamiento.Contains(e.Dia)))
                throw new ArgumentException(
                    "Todos los ejercicios deben pertenecer a un día de entrenamiento de la rutina.",
                    nameof(ejercicios));

            if (diasEntrenamiento.Any(d => ejercicios.All(e => e.Dia != d)))
                throw new ArgumentException(
                    "Cada día de entrenamiento debe tener al menos un ejercicio.",
                    nameof(ejercicios));

            if (ejercicios.GroupBy(e => new { e.Dia, e.Orden }).Any(g => g.Count() > 1))
                throw new ArgumentException(
                    "No puede haber dos ejercicios con el mismo orden en un mismo día.",
                    nameof(ejercicios));

            if (ejercicios.Select(e => e.Id).Distinct().Count() != ejercicios.Count)
                throw new ArgumentException(
                    "Los identificadores de los ejercicios no pueden repetirse.",
                    nameof(ejercicios));

            if (idEntrenadorCreador <= 0)
                throw new ArgumentException(
                    "La rutina debe tener un entrenador creador.", nameof(idEntrenadorCreador));

            if (fechaCreacion == default)
                throw new ArgumentException(
                    "La fecha de creación es obligatoria.", nameof(fechaCreacion));

            if (!Enum.IsDefined(estado))
                throw new ArgumentException(
                    "El estado de la rutina no es válido.", nameof(estado));

            if (fechaModificacion != null && fechaModificacion < fechaCreacion)
                throw new ArgumentException(
                    "La fecha de modificación no puede ser anterior a la fecha de creación.",
                    nameof(fechaModificacion));

            if (siguienteIdEjercicio < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(siguienteIdEjercicio),
                    "El siguiente identificador de ejercicio no puede ser negativo.");

            int idMaximoEjercicio = ejercicios.Max(e => e.Id);

            if (siguienteIdEjercicio > 0 && siguienteIdEjercicio <= idMaximoEjercicio)
                throw new ArgumentException(
                    "El siguiente identificador de ejercicio debe ser mayor " +
                    "que los identificadores de los ejercicios existentes.",
                    nameof(siguienteIdEjercicio));

            if (fechaEliminacion != null && estado != EstadoRutina.Eliminada)
                throw new ArgumentException(
                    "Solo una rutina eliminada puede tener fecha de eliminación.",
                    nameof(fechaEliminacion));

            if (fechaEliminacion != null &&
                (fechaEliminacion < fechaCreacion || fechaEliminacion < fechaModificacion))
                throw new ArgumentException(
                    "La fecha de eliminación no puede ser anterior a la fecha de creación ni a la de modificación.",
                    nameof(fechaEliminacion));

            Id = id;
            Nombre = nombre.Trim();
            Objetivo = objetivo;
            Dificultad = dificultad;
            Descripcion = descripcion.Trim();
            DuracionMinutos = duracionMinutos;
            DiasEntrenamiento = diasEntrenamiento.OrderBy(d => d).ToList().AsReadOnly();
            Ejercicios = ejercicios
                .OrderBy(e => e.Dia)
                .ThenBy(e => e.Orden)
                .ToList()
                .AsReadOnly();
            IdEntrenadorCreador = idEntrenadorCreador;
            FechaCreacion = fechaCreacion;
            Estado = estado;
            FechaModificacion = fechaModificacion;
            SiguienteIdEjercicio = siguienteIdEjercicio == 0
                ? idMaximoEjercicio + 1
                : siguienteIdEjercicio;
            FechaEliminacion = fechaEliminacion;
        }


        /// <summary>
        /// Obtiene los ejercicios de la rutina correspondientes
        /// a un día específico de la semana, ordenados
        /// según su posición de ejecución.
        /// </summary>
        /// <param name="dia">
        /// Día de la semana del cual se desean obtener los ejercicios.
        /// </param>
        /// <returns>
        /// Colección de ejercicios correspondientes al día indicado,
        /// ordenados por su posición. Devuelve una colección vacía
        /// si no existen ejercicios para ese día.
        /// </returns>
        public IEnumerable<EjercicioRutina> ObtenerEjerciciosDelDia(DiaSemana dia)
        {
            return Ejercicios.Where(e => e.Dia == dia).OrderBy(e => e.Orden);
        }
    }
}
