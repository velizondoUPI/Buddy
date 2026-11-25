using System.Collections.Generic;
using Buddy.Models;

namespace Buddy.Data
{

    /// <summary>
    /// Proporciona acceso a los datos de las asignaciones
    /// de rutinas de entrenamiento en el sistema Buddy.
    /// Utiliza un repositorio JSON para cargar y guardar
    /// las asignaciones registradas.
    /// </summary>
    public class AsignacionRutinaRepository : RepositorioJson<AsignacionRutina>
    {

        /// <summary>
        /// Inicializa el repositorio de asignaciones de rutinas
        /// y configura el archivo JSON utilizado para su almacenamiento.
        /// </summary>
        /// <param name="carpetaDatos">
        /// Ruta opcional de la carpeta donde se almacenarán los datos.
        /// Si es null, se utiliza la ubicación predeterminada
        /// definida por el repositorio base.
        /// </param>
        public AsignacionRutinaRepository(string? carpetaDatos = null)
            : base("asignaciones_rutinas.json", "asignaciones de rutinas", carpetaDatos)
        {
        }


        /// <summary>
        /// Carga las asignaciones de rutinas almacenadas
        /// mediante el repositorio JSON.
        /// </summary>
        /// <returns>
        /// Lista de asignaciones de rutinas obtenidas
        /// del almacenamiento.
        /// </returns>
        public List<AsignacionRutina> CargarAsignaciones() => Cargar();


        /// <summary>
        /// Guarda una lista de asignaciones de rutinas
        /// utilizando el repositorio JSON.
        /// </summary>
        /// <param name="asignaciones">
        /// Lista de asignaciones de rutinas que se desea almacenar.
        /// </param>
        public void GuardarAsignaciones(List<AsignacionRutina> asignaciones) => Guardar(asignaciones);
    }
}
