using System;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Entrada de solo lectura del historial de rutinas de un usuario. Reúne los datos de una asignación
    /// con el nombre de su rutina y de su entrenador, sin exponer los modelos completos ni datos sensibles.
    /// </summary>
    /// <remarks>
    /// Los nombres corresponden a la información disponible al consultar, no necesariamente a la que existía
    /// al asignar la rutina. Los identificadores originales se conservan aunque alguna referencia no exista.
    /// </remarks>
    /// <param name="IdAsignacion">Identificador de la asignación.</param>
    /// <param name="IdUsuario">Usuario al que se asignó la rutina.</param>
    /// <param name="IdRutina">Rutina asignada, aunque ya no exista.</param>
    /// <param name="IdEntrenador">Entrenador que realizó la asignación, aunque ya no exista.</param>
    /// <param name="NombreRutina">Nombre actual de la rutina, o null si no existe.</param>
    /// <param name="EstadoRutina">Estado actual de la rutina (activa o eliminada), o null si no existe.</param>
    /// <param name="RutinaModificadaDespuesDeAsignar">
    /// true si la última modificación registrada de la rutina es posterior a la asignación. Se basa en las
    /// fechas disponibles: false no garantiza que los ejercicios actuales sean los originales.
    /// </param>
    /// <param name="FechaAsignacion">Fecha y hora en que se creó la asignación.</param>
    /// <param name="FechaInicio">Primer día del período de la asignación.</param>
    /// <param name="FechaFin">Último día del período de la asignación.</param>
    /// <param name="Estado">
    /// Estado del período. Finalizada indica que el período terminó, no que el usuario completó los entrenamientos.
    /// </param>
    /// <param name="FrecuenciaSemanal">Días de entrenamiento por semana indicados en la asignación.</param>
    /// <param name="Indicaciones">Indicaciones de la asignación, o null si no tiene.</param>
    /// <param name="NombreEntrenador">Nombre completo actual del entrenador, o null si no existe.</param>
    public sealed record EntradaHistorialRutina(
        int IdAsignacion,
        int IdUsuario,
        int IdRutina,
        int IdEntrenador,
        string? NombreRutina,
        EstadoRutina? EstadoRutina,
        bool RutinaModificadaDespuesDeAsignar,
        DateTime FechaAsignacion,
        DateTime FechaInicio,
        DateTime FechaFin,
        EstadoAsignacion Estado,
        int FrecuenciaSemanal,
        string? Indicaciones,
        string? NombreEntrenador);
}
