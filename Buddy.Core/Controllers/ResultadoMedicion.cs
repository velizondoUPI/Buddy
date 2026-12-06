using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Resultado de registrar una medición física y notificar al usuario.
    /// </summary>
    /// <param name="Medicion">Medición registrada y guardada.</param>
    /// <param name="NotificacionPendiente">
    /// true si la medición se guardó, pero su notificación no pudo guardarse y se generará
    /// en una sincronización posterior; false si la notificación quedó registrada.
    /// </param>
    public sealed record ResultadoMedicion(MedicionFisica Medicion, bool NotificacionPendiente);
}
