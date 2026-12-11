using System;
using System.Collections.Generic;

namespace Buddy.Models
{
    /// <summary>
    /// Resultado del reporte financiero. Se calcula en cada consulta y nunca se guarda.
    /// Los pagos e ingresos corresponden al período; la situación de los socios, al día de la consulta.
    /// </summary>
    /// <param name="Desde">Primer día del período, incluido.</param>
    /// <param name="Hasta">Último día del período, incluido.</param>
    /// <param name="Pagos">Pagos realizados en el período, del más reciente al más antiguo.</param>
    /// <param name="TotalIngresos">Suma en colones de los pagos del período.</param>
    /// <param name="TotalSocios">Cantidad de socios registrados.</param>
    /// <param name="SociosAlDia">Socios con la mensualidad al día.</param>
    /// <param name="SociosPorVencer">Socios cuya mensualidad está próxima a vencer.</param>
    /// <param name="SociosAtrasados">Socios con la mensualidad vencida.</param>
    /// <param name="SociosSinPagos">Socios que nunca han registrado un pago.</param>
    /// <param name="DatosDeRespaldo">Datos del reporte que se recuperaron desde una copia de respaldo.</param>
    public sealed record ReporteFinanciero(
        DateTime Desde,
        DateTime Hasta,
        IReadOnlyList<PagoMensualidad> Pagos,
        decimal TotalIngresos,
        int TotalSocios,
        int SociosAlDia,
        int SociosPorVencer,
        int SociosAtrasados,
        int SociosSinPagos,
        IReadOnlyList<string> DatosDeRespaldo);
}
