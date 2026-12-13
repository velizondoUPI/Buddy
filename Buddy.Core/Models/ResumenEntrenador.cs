using System.Collections.Generic;

namespace Buddy.Models
{
    /// <summary>
    /// Indicadores de la pantalla de inicio de un entrenador, limitados a sus propios datos.
    /// Se calculan en cada consulta y nunca se guardan.
    /// </summary>
    /// <param name="SociosAsignados">Socios distintos con alguna asignación activa del entrenador.</param>
    /// <param name="RutinasCreadasActivas">Rutinas que creó el entrenador, sin contar las eliminadas.</param>
    /// <param name="AsignacionesActivas">Asignaciones del entrenador vigentes en el día de la consulta.</param>
    /// <param name="ClasesProgramadas">Clases activas en las que el entrenador es el instructor.</param>
    /// <param name="DatosDeRespaldo">Datos que se recuperaron desde una copia de respaldo.</param>
    public sealed record ResumenEntrenador(
        int SociosAsignados,
        int RutinasCreadasActivas,
        int AsignacionesActivas,
        int ClasesProgramadas,
        IReadOnlyList<string> DatosDeRespaldo);
}
