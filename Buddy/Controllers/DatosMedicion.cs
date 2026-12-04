using System;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Valores ingresados para registrar una medición física. No contiene el identificador, la fecha de
    /// registro ni el IMC, que se generan o calculan; las reglas de los valores se validan en <see cref="MedicionFisica"/>.
    /// </summary>
    /// <param name="FechaMedicion">
    /// Fecha y hora en que se tomó la medición. Debe conservarse al reintentar una misma operación.
    /// </param>
    /// <param name="PesoKg">Peso en kilogramos.</param>
    /// <param name="EstaturaCm">Estatura en centímetros.</param>
    /// <param name="CinturaCm">Perímetro de la cintura en centímetros, o null si no se midió.</param>
    /// <param name="PechoCm">Perímetro del pecho en centímetros, o null si no se midió.</param>
    /// <param name="CaderaCm">Perímetro de la cadera en centímetros, o null si no se midió.</param>
    /// <param name="BrazoCm">Perímetro del brazo en centímetros, o null si no se midió.</param>
    /// <param name="MusloCm">Perímetro del muslo en centímetros, o null si no se midió.</param>
    /// <param name="PorcentajeGrasa">Porcentaje de grasa corporal, o null si no se midió.</param>
    public sealed record DatosMedicion(
        DateTime FechaMedicion,
        decimal PesoKg,
        decimal EstaturaCm,
        decimal? CinturaCm = null,
        decimal? PechoCm = null,
        decimal? CaderaCm = null,
        decimal? BrazoCm = null,
        decimal? MusloCm = null,
        decimal? PorcentajeGrasa = null);
}
