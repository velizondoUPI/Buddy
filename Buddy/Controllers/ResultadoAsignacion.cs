using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Resultado de asignar una rutina y notificar al usuario.
    /// </summary>
    /// <param name="Asignacion">Asignación creada y guardada.</param>
    /// <param name="NotificacionPendiente">
    /// true si la asignación se guardó, pero su notificación no pudo guardarse y se generará
    /// en una sincronización posterior; false si la notificación quedó registrada.
    /// </param>
    public sealed record ResultadoAsignacion(AsignacionRutina Asignacion, bool NotificacionPendiente);
}
