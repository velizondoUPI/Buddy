using System.Collections.Generic;
using Buddy.Models;

namespace Buddy.Data
{
    /// <summary>
    /// Proporciona acceso a los datos de las metas personales
    /// mediante el archivo metas_personales.json, con los mecanismos
    /// de respaldo y recuperación de <see cref="RepositorioJson{T}"/>.
    /// </summary>
    public class MetaRepository : RepositorioJson<MetaPersonal>
    {
        /// <summary>
        /// Inicializa el repositorio de metas personales.
        /// </summary>
        /// <param name="carpetaDatos">
        /// Ruta opcional de la carpeta donde se almacenarán las metas.
        /// Si es null, se utiliza la ubicación predeterminada de Buddy.
        /// </param>
        public MetaRepository(string? carpetaDatos = null)
            : base("metas_personales.json", "metas personales", carpetaDatos)
        {
        }

        /// <summary>
        /// Carga las metas personales almacenadas.
        /// </summary>
        /// <returns>Lista de metas recuperadas del almacenamiento.</returns>
        public List<MetaPersonal> CargarMetas() => Cargar();

        /// <summary>
        /// Guarda la lista de metas personales.
        /// </summary>
        /// <param name="metas">Lista de metas que se desea almacenar.</param>
        public void GuardarMetas(List<MetaPersonal> metas) => Guardar(metas);
    }
}
