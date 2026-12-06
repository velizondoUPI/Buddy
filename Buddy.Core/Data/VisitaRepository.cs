using System.Collections.Generic;
using Buddy.Models;

namespace Buddy.Data
{
    /// <summary>
    /// Proporciona acceso a los datos de las visitas mediante el archivo visitas.json,
    /// con los mecanismos de respaldo y recuperación de <see cref="RepositorioJson{T}"/>.
    /// </summary>
    public class VisitaRepository : RepositorioJson<Visita>
    {
        /// <summary>
        /// Inicializa el repositorio de visitas.
        /// </summary>
        /// <param name="carpetaDatos">
        /// Ruta opcional de la carpeta donde se almacenarán las visitas.
        /// Si es null, se utiliza la ubicación predeterminada de Buddy.
        /// </param>
        public VisitaRepository(string? carpetaDatos = null)
            : base("visitas.json", "visitas", carpetaDatos)
        {
        }

        /// <summary>
        /// Carga las visitas almacenadas.
        /// </summary>
        /// <returns>Lista de visitas recuperadas del almacenamiento.</returns>
        public List<Visita> CargarVisitas() => Cargar();

        /// <summary>
        /// Guarda la lista de visitas.
        /// </summary>
        /// <param name="visitas">Lista de visitas que se desea almacenar.</param>
        public void GuardarVisitas(List<Visita> visitas) => Guardar(visitas);
    }
}
