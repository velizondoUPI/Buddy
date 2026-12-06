using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Resultado de actualizar el progreso de una meta y procesar sus logros.
    /// </summary>
    /// <param name="Meta">Meta actualizada y guardada.</param>
    /// <param name="Logros">
    /// Insignias y notificaciones generadas, o <see cref="ResultadoLogros.Vacio"/> si la meta no quedó cumplida.
    /// </param>
    public sealed record ResultadoProgreso(MetaPersonal Meta, ResultadoLogros Logros);
}
