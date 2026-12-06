using System;

namespace Buddy.Controllers
{
    /// <summary>
    /// Valor de un indicador físico en una medición, para mostrar su evolución en una tabla o gráfica.
    /// </summary>
    /// <param name="IdMedicion">Identificador de la medición.</param>
    /// <param name="FechaMedicion">Fecha y hora de la medición.</param>
    /// <param name="Valor">
    /// Valor del indicador, o null si no se registró en esa medición. Un null nunca equivale a cero: la gráfica
    /// puede representarlo como una interrupción de la serie u omitir el punto.
    /// </param>
    public sealed record PuntoEvolucion(int IdMedicion, DateTime FechaMedicion, decimal? Valor);
}
