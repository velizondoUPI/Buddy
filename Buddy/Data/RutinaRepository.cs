using System.Collections.Generic;
using Buddy.Models;

namespace Buddy.Data
{

    /// <summary>
    /// Proporciona acceso a los datos de las rutinas
    /// de entrenamiento registradas en el sistema.
    /// Utiliza un repositorio JSON para cargar y guardar
    /// la información de las rutinas.
    /// </summary>
    public class RutinaRepository : RepositorioJson<Rutina>
    {

        /// <summary>
        /// Inicializa el repositorio de rutinas y configura
        /// el archivo JSON utilizado para su almacenamiento.
        /// </summary>
        /// <param name="carpetaDatos">
        /// Ruta opcional de la carpeta donde se almacenarán las rutinas.
        /// Si es null, se utiliza la ubicación predeterminada
        /// definida por el repositorio base.
        /// </param>
        public RutinaRepository(string? carpetaDatos = null)
            : base("rutinas.json", "rutinas", carpetaDatos)
        {
        }


        /// <summary>
        /// Carga las rutinas de entrenamiento almacenadas
        /// mediante el repositorio JSON.
        /// </summary>
        /// <returns>
        /// Lista de rutinas recuperadas del almacenamiento.
        /// </returns>
        public List<Rutina> CargarRutinas() => Cargar();


        /// <summary>
        /// Guarda una lista de rutinas de entrenamiento
        /// utilizando el repositorio JSON.
        /// </summary>
        /// <param name="rutinas">
        /// Lista de rutinas que se desea almacenar.
        /// </param>
        public void GuardarRutinas(List<Rutina> rutinas) => Guardar(rutinas);
    }
}
