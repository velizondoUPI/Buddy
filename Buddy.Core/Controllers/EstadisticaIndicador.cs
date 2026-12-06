using System;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Estadística de un indicador físico dentro de un período: su primer y su último valor disponibles y la
    /// diferencia entre ambos. Solo considera las mediciones en las que el indicador tiene valor, por lo que sus
    /// fechas pueden no coincidir con las de la primera y la última medición del período.
    /// </summary>
    /// <param name="Tipo">Indicador al que corresponde la estadística.</param>
    /// <param name="Unidad">Unidad de los valores, por ejemplo "kg" o "%".</param>
    /// <param name="UnidadDiferencia">
    /// Unidad de la diferencia; coincide con <paramref name="Unidad"/>, excepto en el porcentaje de grasa,
    /// cuya diferencia se expresa en puntos porcentuales.
    /// </param>
    /// <param name="CantidadValores">Cantidad de mediciones del período en las que el indicador tiene valor.</param>
    /// <param name="ValorInicial">Primer valor disponible, o null si no hay ninguno.</param>
    /// <param name="FechaInicial">Fecha de la medición del primer valor disponible, o null si no hay ninguno.</param>
    /// <param name="ValorFinal">Último valor disponible, o null si no hay ninguno.</param>
    /// <param name="FechaFinal">Fecha de la medición del último valor disponible, o null si no hay ninguno.</param>
    /// <param name="Diferencia">
    /// Último valor menos el inicial, con su signo y sin redondear; null si hay menos de dos valores, para no
    /// confundir la falta de datos con la ausencia de cambios.
    /// </param>
    public sealed record EstadisticaIndicador(
        TipoIndicadorFisico Tipo,
        string Unidad,
        string UnidadDiferencia,
        int CantidadValores,
        decimal? ValorInicial,
        DateTime? FechaInicial,
        decimal? ValorFinal,
        DateTime? FechaFinal,
        decimal? Diferencia);
}
