using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Situación de un socio respecto a su mensualidad en un día determinado.
    /// </summary>
    /// <param name="Estado">Estado calculado para ese día.</param>
    /// <param name="UltimoPago">Pago con la cobertura más reciente, o null si no hay pagos.</param>
    /// <param name="DiasRestantes">
    /// Días que faltan para el vencimiento: 0 si vence ese mismo día, negativo si ya venció y null si no hay pagos.
    /// </param>
    public sealed record SituacionMensualidad(EstadoMensualidad Estado, PagoMensualidad? UltimoPago, int? DiasRestantes);
}
