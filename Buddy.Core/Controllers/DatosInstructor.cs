using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Representa los datos públicos de un instructor que se muestran
    /// en las consultas de clases. No incluye credenciales ni datos de la cuenta
    /// como el hash o la sal de la contraseña.
    /// </summary>
    /// <param name="Id">Identificador del entrenador.</param>
    /// <param name="NombreCompleto">Nombre y apellidos del entrenador.</param>
    /// <param name="Tipo">Tipo actual del entrenador.</param>
    /// <param name="Especialidad">Especialidad profesional del entrenador.</param>
    /// <param name="Estado">Estado actual de la cuenta del entrenador.</param>
    public sealed record DatosInstructor(
        int Id,
        string NombreCompleto,
        TipoEntrenador Tipo,
        EspecialidadEntrenador Especialidad,
        EstadoCuenta Estado)
    {
        /// <summary>
        /// Crea los datos públicos a partir de un entrenador registrado.
        /// </summary>
        /// <param name="entrenador">Entrenador del que se toman los datos.</param>
        /// <returns>Los datos públicos del entrenador.</returns>
        public static DatosInstructor Desde(Entrenador entrenador) => new(
            entrenador.Id,
            entrenador.NombreCompleto,
            entrenador.Tipo,
            entrenador.Especialidad,
            entrenador.Estado);
    }
}
