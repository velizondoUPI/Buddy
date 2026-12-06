using System;

namespace Buddy.Controllers
{
    /// <summary>
    /// Representa el resultado de consultar el instructor asignado a una clase.
    /// Permite distinguir una clase sin instructor, una con un instructor
    /// no registrado y una con un instructor que ya no cumple los requisitos.
    /// </summary>
    /// <param name="Situacion">Situación actual del instructor asignado.</param>
    /// <param name="IdInstructor">
    /// Identificador guardado en la clase, o null si no tiene instructor.
    /// </param>
    /// <param name="FechaAsignacion">
    /// Fecha en que se asignó el instructor, o null si no tiene instructor.
    /// </param>
    /// <param name="Instructor">
    /// Datos públicos del instructor, o null si no tiene instructor
    /// o si el instructor no está registrado.
    /// </param>
    public sealed record InstructorAsignado(
        SituacionInstructor Situacion,
        int? IdInstructor,
        DateTime? FechaAsignacion,
        DatosInstructor? Instructor);
}
