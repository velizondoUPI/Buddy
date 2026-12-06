using System;
using System.Collections.Generic;

namespace Buddy.Controllers
{
    /// <summary>
    /// Resumen del progreso físico de un usuario en un período, calculado a partir de sus mediciones.
    /// </summary>
    /// <param name="CantidadMediciones">Cantidad de mediciones del período, con o sin valores opcionales.</param>
    /// <param name="FechaPrimeraMedicion">Fecha de la primera medición del período, o null si no hay mediciones.</param>
    /// <param name="FechaUltimaMedicion">Fecha de la última medición del período, o null si no hay mediciones.</param>
    /// <param name="Indicadores">
    /// Estadísticas de los nueve indicadores, siempre presentes y en el orden de
    /// <see cref="Buddy.Models.TipoIndicadorFisico"/>, aunque no tengan valores.
    /// </param>
    public sealed record ResumenProgreso(
        int CantidadMediciones,
        DateTime? FechaPrimeraMedicion,
        DateTime? FechaUltimaMedicion,
        IReadOnlyList<EstadisticaIndicador> Indicadores);
}
