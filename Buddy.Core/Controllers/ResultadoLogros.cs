using System;
using System.Collections.Generic;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Resultado de procesar los logros de un usuario: insignias otorgadas, notificaciones generadas
    /// e indicación de lo que quedó pendiente para una sincronización posterior.
    /// </summary>
    /// <param name="InsigniasOtorgadas">
    /// Insignias por logros otorgadas en esta operación. No incluye las que ya tenía el usuario,
    /// aunque se hayan notificado ahora.
    /// </param>
    /// <param name="NotificacionesGeneradas">
    /// Notificaciones registradas en esta operación, de metas cumplidas y de insignias nuevas o ya existentes.
    /// </param>
    /// <param name="InsigniasPendientes">
    /// true si no se pudieron evaluar las insignias, porque las metas o las insignias se recuperaron
    /// desde el respaldo o porque falló el almacenamiento.
    /// </param>
    /// <param name="NotificacionesPendientes">
    /// true si no se pudieron registrar las notificaciones, porque se recuperaron desde el respaldo
    /// o porque falló el almacenamiento.
    /// </param>
    public sealed record ResultadoLogros(
        IReadOnlyList<InsigniaObtenida> InsigniasOtorgadas,
        IReadOnlyList<Notificacion> NotificacionesGeneradas,
        bool InsigniasPendientes,
        bool NotificacionesPendientes)
    {
        /// <summary>
        /// Resultado sin insignias, sin notificaciones y sin pendientes.
        /// </summary>
        public static ResultadoLogros Vacio { get; } =
            new(Array.Empty<InsigniaObtenida>(), Array.Empty<Notificacion>(), false, false);
    }
}
