using System.Collections.Generic;
using Buddy.Models;

namespace Buddy.Data
{
    /// <summary>
    /// Proporciona acceso a las insignias obtenidas por los usuarios
    /// mediante el archivo insignias_usuarios.json, con los mecanismos
    /// de respaldo y recuperación de <see cref="RepositorioJson{T}"/>.
    /// </summary>
    public class InsigniaUsuarioRepository : RepositorioJson<InsigniaUsuario>
    {
        /// <summary>
        /// Inicializa el repositorio de insignias de los usuarios.
        /// </summary>
        /// <param name="carpetaDatos">
        /// Ruta opcional de la carpeta donde se almacenarán las insignias.
        /// Si es null, se utiliza la ubicación predeterminada de Buddy.
        /// </param>
        public InsigniaUsuarioRepository(string? carpetaDatos = null)
            : base("insignias_usuarios.json", "insignias de los usuarios", carpetaDatos)
        {
        }

        /// <summary>
        /// Carga las insignias obtenidas por los usuarios.
        /// </summary>
        /// <returns>Lista de insignias recuperadas del almacenamiento.</returns>
        public List<InsigniaUsuario> CargarInsignias() => Cargar();

        /// <summary>
        /// Guarda la lista de insignias obtenidas por los usuarios.
        /// </summary>
        /// <param name="insignias">Lista de insignias que se desea almacenar.</param>
        public void GuardarInsignias(List<InsigniaUsuario> insignias) => Guardar(insignias);
    }
}
