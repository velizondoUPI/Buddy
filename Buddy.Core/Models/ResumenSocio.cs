using System.Collections.Generic;

namespace Buddy.Models
{
    /// <summary>
    /// Indicadores de la pantalla de inicio de un socio, limitados a sus propios datos.
    /// Se calculan en cada consulta y nunca se guardan.
    /// </summary>
    /// <param name="RutinasActivas">Rutinas distintas con una asignación vigente en el día de la consulta.</param>
    /// <param name="MetasAlcanzadas">Metas personales cumplidas.</param>
    /// <param name="InsigniasObtenidas">Insignias de logro obtenidas; no incluye las de incumplimiento.</param>
    /// <param name="EstadoMensualidad">Situación de la mensualidad en el día de la consulta.</param>
    /// <param name="DatosDeRespaldo">Datos que se recuperaron desde una copia de respaldo.</param>
    public sealed record ResumenSocio(
        int RutinasActivas,
        int MetasAlcanzadas,
        int InsigniasObtenidas,
        EstadoMensualidad EstadoMensualidad,
        IReadOnlyList<string> DatosDeRespaldo);
}
