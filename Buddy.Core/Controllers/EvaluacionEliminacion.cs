namespace Buddy.Controllers
{
    /// <summary>
    /// Representa el resultado de evaluar si una rutina se puede eliminar.
    /// Permite que la interfaz muestre la información y solicite
    /// confirmación antes de ejecutar la eliminación.
    /// </summary>
    /// <param name="SePuedeEliminar">
    /// true si la rutina no tiene asignaciones activas ni programadas.
    /// </param>
    /// <param name="Mensaje">
    /// Motivo del bloqueo o información para la confirmación.
    /// </param>
    /// <param name="AsignacionesVigentes">
    /// Cantidad de asignaciones activas o programadas de la rutina.
    /// </param>
    /// <param name="AsignacionesFinalizadas">
    /// Cantidad de asignaciones finalizadas, cuyo historial se conserva.
    /// </param>
    public sealed record EvaluacionEliminacion(
        bool SePuedeEliminar,
        string Mensaje,
        int AsignacionesVigentes,
        int AsignacionesFinalizadas);
}
