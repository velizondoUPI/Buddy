using System.Collections.Generic;
using Buddy.Models;

namespace Buddy.Data
{
    /// <summary>
    /// Proporciona acceso a los datos de las clases del gimnasio
    /// mediante el archivo clases_gimnasio.json, con los mecanismos
    /// de respaldo y recuperación de <see cref="RepositorioJson{T}"/>.
    /// </summary>
    public class ClaseRepository : RepositorioJson<ClaseGimnasio>
    {
        /// <summary>
        /// Inicializa el repositorio de clases del gimnasio.
        /// </summary>
        /// <param name="carpetaDatos">
        /// Ruta opcional de la carpeta donde se almacenarán las clases.
        /// Si es null, se utiliza la ubicación predeterminada de Buddy.
        /// </param>
        public ClaseRepository(string? carpetaDatos = null)
            : base("clases_gimnasio.json", "clases del gimnasio", carpetaDatos)
        {
        }

        /// <summary>
        /// Carga las clases del gimnasio almacenadas.
        /// </summary>
        /// <returns>Lista de clases recuperadas del almacenamiento.</returns>
        public List<ClaseGimnasio> CargarClases() => Cargar();

        /// <summary>
        /// Guarda la lista de clases del gimnasio.
        /// </summary>
        /// <param name="clases">Lista de clases que se desea almacenar.</param>
        public void GuardarClases(List<ClaseGimnasio> clases) => Guardar(clases);
    }
}
