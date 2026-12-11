using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Resultado de registrar el pago de una mensualidad y notificar al socio.
    /// </summary>
    /// <param name="Pago">Pago registrado y guardado, con los datos de su factura.</param>
    /// <param name="NotificacionPendiente">
    /// true si el pago se guardó, pero su notificación no pudo guardarse y se generará
    /// en una sincronización posterior; false si la notificación quedó registrada.
    /// </param>
    public sealed record ResultadoPago(PagoMensualidad Pago, bool NotificacionPendiente);
}
