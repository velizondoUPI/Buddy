using System.Collections.Generic;

namespace Buddy.Models
{
    /// <summary>
    /// Indicadores de la pantalla de inicio del administrador. Se calculan en cada consulta y nunca se guardan.
    /// </summary>
    /// <param name="SociosActivos">Socios con la cuenta de acceso activa.</param>
    /// <param name="EntrenadoresActivos">Entrenadores con la cuenta activa.</param>
    /// <param name="MensualidadesPendientes">Socios con la mensualidad atrasada o sin ningún pago.</param>
    /// <param name="IngresosDelMes">Suma en colones de los pagos con fecha de pago en el mes actual.</param>
    /// <param name="DatosDeRespaldo">Datos que se recuperaron desde una copia de respaldo.</param>
    public sealed record ResumenAdministrador(
        int SociosActivos,
        int EntrenadoresActivos,
        int MensualidadesPendientes,
        decimal IngresosDelMes,
        IReadOnlyList<string> DatosDeRespaldo);
}
