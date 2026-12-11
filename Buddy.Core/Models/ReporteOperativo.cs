using System.Collections.Generic;

namespace Buddy.Models
{
    /// <summary>
    /// Resultado del reporte operativo, con la situación del gimnasio el día de la consulta.
    /// Se calcula en cada consulta y nunca se guarda.
    /// </summary>
    /// <param name="TotalSocios">Cantidad de socios registrados.</param>
    /// <param name="SociosConCuentaActiva">Socios que pueden iniciar sesión.</param>
    /// <param name="SociosConCuentaInactiva">Socios con la cuenta desactivada.</param>
    /// <param name="SociosSinCuenta">Socios a los que no se les ha creado una cuenta de acceso.</param>
    /// <param name="TotalEntrenadores">Cantidad de entrenadores registrados.</param>
    /// <param name="EntrenadoresActivos">Entrenadores con la cuenta activa.</param>
    /// <param name="EntrenadoresInactivos">Entrenadores con la cuenta desactivada.</param>
    /// <param name="RutinasActivas">Rutinas disponibles, sin contar las eliminadas.</param>
    /// <param name="TotalAsignaciones">Cantidad de asignaciones de rutinas registradas.</param>
    /// <param name="AsignacionesProgramadas">Asignaciones que todavía no comienzan.</param>
    /// <param name="AsignacionesActivas">Asignaciones vigentes.</param>
    /// <param name="AsignacionesFinalizadas">Asignaciones cuya fecha final ya pasó.</param>
    /// <param name="TotalClases">Cantidad de clases grupales registradas.</param>
    /// <param name="ClasesActivas">Clases activas.</param>
    /// <param name="ClasesInactivas">Clases inactivas.</param>
    /// <param name="DatosDeRespaldo">Datos del reporte que se recuperaron desde una copia de respaldo.</param>
    public sealed record ReporteOperativo(
        int TotalSocios,
        int SociosConCuentaActiva,
        int SociosConCuentaInactiva,
        int SociosSinCuenta,
        int TotalEntrenadores,
        int EntrenadoresActivos,
        int EntrenadoresInactivos,
        int RutinasActivas,
        int TotalAsignaciones,
        int AsignacionesProgramadas,
        int AsignacionesActivas,
        int AsignacionesFinalizadas,
        int TotalClases,
        int ClasesActivas,
        int ClasesInactivas,
        IReadOnlyList<string> DatosDeRespaldo);
}
