using System;

namespace Buddy.Controllers
{
    /// <summary>
    /// Período que cubre una mensualidad. Los dos días se incluyen completos, por lo que
    /// el período siguiente comienza el día después del vencimiento.
    /// </summary>
    /// <param name="Inicio">Primer día cubierto.</param>
    /// <param name="Vencimiento">Último día cubierto.</param>
    public sealed record PeriodoMensualidad(DateTime Inicio, DateTime Vencimiento);
}
