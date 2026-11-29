using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Buddy.Models
{
    /// <summary>
    /// Representa una clase grupal que ofrece el gimnasio, con su información,
    /// sus horarios semanales y la capacidad de cada sesión.
    /// Valida sus datos al crearse, también cuando se cargan desde el JSON.
    /// </summary>
    public class ClaseGimnasio
    {
        /// <summary>
        /// Longitud máxima permitida para el nombre de la clase.
        /// </summary>
        public const int LongitudMaximaNombre = 100;

        /// <summary>
        /// Longitud máxima permitida para la descripción de la clase.
        /// </summary>
        public const int LongitudMaximaDescripcion = 500;

        /// <summary>
        /// Cantidad mínima de participantes permitida por sesión.
        /// </summary>
        public const int CapacidadMinimaPermitida = 1;

        /// <summary>
        /// Cantidad máxima de participantes permitida por sesión.
        /// </summary>
        public const int CapacidadMaximaPermitida = 100;

        /// <summary>
        /// Obtiene el identificador único de la clase.
        /// </summary>
        public int Id { get; private set; }

        /// <summary>
        /// Obtiene el nombre de la clase.
        /// </summary>
        public string Nombre { get; private set; }

        /// <summary>
        /// Obtiene la descripción de la clase.
        /// </summary>
        public string Descripcion { get; private set; }

        /// <summary>
        /// Obtiene los horarios semanales de la clase, ordenados por día y hora de inicio.
        /// </summary>
        public IReadOnlyList<HorarioClase> Horarios { get; private set; }

        /// <summary>
        /// Obtiene la cantidad máxima de participantes de cada sesión.
        /// No es la suma de todos los horarios semanales.
        /// </summary>
        public int CapacidadMaxima { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora en que se registró la clase.
        /// </summary>
        public DateTime FechaCreacion { get; private set; }

        /// <summary>
        /// Obtiene el estado de la clase.
        /// </summary>
        public EstadoClase Estado { get; private set; }

        /// <summary>
        /// Obtiene el identificador del instructor responsable de todos los horarios
        /// de la clase, o null si no tiene instructor asignado.
        /// Solo se conserva el instructor actual, sin historial de instructores anteriores.
        /// </summary>
        public int? IdInstructor { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora en que se asignó el instructor actual,
        /// o null si la clase no tiene instructor asignado.
        /// </summary>
        public DateTime? FechaAsignacionInstructor { get; private set; }

        /// <summary>
        /// Inicializa una clase del gimnasio y valida que sus datos
        /// cumplan las reglas establecidas.
        /// </summary>
        /// <param name="id">Identificador único de la clase, mayor que cero.</param>
        /// <param name="nombre">
        /// Nombre obligatorio de hasta <see cref="LongitudMaximaNombre"/> caracteres.
        /// </param>
        /// <param name="descripcion">
        /// Descripción obligatoria de hasta <see cref="LongitudMaximaDescripcion"/> caracteres.
        /// </param>
        /// <param name="horarios">
        /// Horarios semanales de la clase. Debe contener al menos uno
        /// y no puede haber dos que se superpongan.
        /// </param>
        /// <param name="capacidadMaxima">
        /// Participantes por sesión, entre <see cref="CapacidadMinimaPermitida"/>
        /// y <see cref="CapacidadMaximaPermitida"/>.
        /// </param>
        /// <param name="fechaCreacion">Fecha y hora del registro de la clase.</param>
        /// <param name="estado">Estado registrado de la clase.</param>
        /// <param name="idInstructor">
        /// Identificador del instructor asignado, mayor que cero, o null si no tiene.
        /// Los archivos JSON anteriores a este dato se leen con null.
        /// </param>
        /// <param name="fechaAsignacionInstructor">
        /// Fecha de asignación del instructor, o null. Debe tener valor solo si hay
        /// instructor asignado y no puede ser anterior a la fecha de creación.
        /// </param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Se produce cuando el identificador es menor o igual a cero.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el nombre o la descripción están vacíos o superan
        /// su longitud máxima, no hay horarios, alguno es null o se superponen,
        /// la capacidad está fuera del rango permitido, la fecha de creación
        /// no está definida, el estado no es válido, el identificador del instructor
        /// no es mayor que cero, solo uno de los datos del instructor tiene valor
        /// o la fecha de asignación es anterior a la fecha de creación.
        /// </exception>
        [JsonConstructor]
        public ClaseGimnasio(
            int id,
            string nombre,
            string descripcion,
            IReadOnlyList<HorarioClase> horarios,
            int capacidadMaxima,
            DateTime fechaCreacion,
            EstadoClase estado,
            int? idInstructor = null,
            DateTime? fechaAsignacionInstructor = null)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));
            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException("El nombre de la clase es obligatorio.", nameof(nombre));
            if (nombre.Trim().Length > LongitudMaximaNombre)
                throw new ArgumentException(
                    $"El nombre de la clase no puede superar {LongitudMaximaNombre} caracteres.", nameof(nombre));
            if (string.IsNullOrWhiteSpace(descripcion))
                throw new ArgumentException("La descripción de la clase es obligatoria.", nameof(descripcion));
            if (descripcion.Trim().Length > LongitudMaximaDescripcion)
                throw new ArgumentException(
                    $"La descripción de la clase no puede superar {LongitudMaximaDescripcion} caracteres.",
                    nameof(descripcion));
            if (horarios == null || horarios.Count == 0 || horarios.Any(h => h == null))
                throw new ArgumentException("La clase debe tener al menos un horario.", nameof(horarios));
            if (horarios.Where((h, i) => horarios.Skip(i + 1).Any(h.SeSuperponeCon)).Any())
                throw new ArgumentException("Los horarios de la clase no pueden superponerse.", nameof(horarios));
            if (capacidadMaxima < CapacidadMinimaPermitida || capacidadMaxima > CapacidadMaximaPermitida)
                throw new ArgumentException(
                    $"La capacidad máxima debe estar entre {CapacidadMinimaPermitida} y {CapacidadMaximaPermitida} personas.",
                    nameof(capacidadMaxima));
            if (fechaCreacion == default)
                throw new ArgumentException("La fecha de creación es obligatoria.", nameof(fechaCreacion));
            if (!Enum.IsDefined(estado))
                throw new ArgumentException("El estado de la clase no es válido.", nameof(estado));
            if (idInstructor != null && idInstructor <= 0)
                throw new ArgumentException("El instructor asignado no es válido.", nameof(idInstructor));
            if ((idInstructor == null) != (fechaAsignacionInstructor == null))
                throw new ArgumentException(
                    "El instructor y su fecha de asignación deben indicarse juntos.", nameof(fechaAsignacionInstructor));
            if (fechaAsignacionInstructor < fechaCreacion)
                throw new ArgumentException(
                    "La fecha de asignación del instructor no puede ser anterior a la fecha de creación.",
                    nameof(fechaAsignacionInstructor));
            Id = id;
            Nombre = nombre.Trim();
            Descripcion = descripcion.Trim();
            Horarios = horarios.OrderBy(h => h.Dia).ThenBy(h => h.HoraInicio).ToList().AsReadOnly();
            CapacidadMaxima = capacidadMaxima;
            FechaCreacion = fechaCreacion;
            Estado = estado;
            IdInstructor = idInstructor;
            FechaAsignacionInstructor = fechaAsignacionInstructor;
        }
    }
}
