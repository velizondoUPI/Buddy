using System.Collections.Generic;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Permite consultar las asignaciones de una rutina sin depender
    /// de la forma en que se almacenan. Evita una dependencia circular
    /// entre el controlador de rutinas y el de asignaciones.
    /// </summary>
    public interface IAsignacionesRutina
    {
        /// <summary>
        /// Obtiene todas las asignaciones registradas de una rutina,
        /// sin importar su estado.
        /// </summary>
        /// <param name="idRutina">
        /// Identificador de la rutina cuyas asignaciones se desean consultar.
        /// </param>
        /// <returns>
        /// Lista de asignaciones de la rutina, o una lista vacía
        /// si la rutina no tiene asignaciones.
        /// </returns>
        List<AsignacionRutina> ObtenerAsignacionesPorRutina(int idRutina);
    }
}
