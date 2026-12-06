using System.Collections.Generic;
using Buddy.Models;

namespace Buddy.Data
{
    /// <summary>
    /// Proporciona acceso a las mediciones físicas mediante el archivo mediciones_fisicas.json,
    /// con los mecanismos de respaldo y recuperación de <see cref="RepositorioJson{T}"/>.
    /// </summary>
    public class MedicionRepository : RepositorioJson<MedicionFisica>
    {
        /// <summary>
        /// Inicializa el repositorio de mediciones físicas.
        /// </summary>
        /// <param name="carpetaDatos">
        /// Ruta opcional de la carpeta donde se almacenarán las mediciones.
        /// Si es null, se utiliza la ubicación predeterminada de Buddy.
        /// </param>
        public MedicionRepository(string? carpetaDatos = null)
            : base("mediciones_fisicas.json", "mediciones físicas", carpetaDatos)
        {
        }

        /// <summary>
        /// Carga las mediciones físicas almacenadas.
        /// </summary>
        /// <returns>Lista de mediciones recuperadas del almacenamiento.</returns>
        public List<MedicionFisica> CargarMediciones() => Cargar();

        /// <summary>
        /// Guarda la lista de mediciones físicas.
        /// </summary>
        /// <param name="mediciones">Lista de mediciones que se desea almacenar.</param>
        public void GuardarMediciones(List<MedicionFisica> mediciones) => Guardar(mediciones);
    }
}
