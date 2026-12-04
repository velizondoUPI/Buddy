using System.Collections.Generic;
using Buddy.Models;

namespace Buddy.Data
{
    /// <summary>
    /// Proporciona acceso a los registros de pesos de entrenamiento mediante el archivo pesos_entrenamiento.json,
    /// con los mecanismos de respaldo y recuperación de <see cref="RepositorioJson{T}"/>.
    /// </summary>
    public class RegistroPesoEntrenamientoRepository : RepositorioJson<RegistroPesoEntrenamiento>
    {
        /// <summary>
        /// Inicializa el repositorio de registros de pesos de entrenamiento.
        /// </summary>
        /// <param name="carpetaDatos">
        /// Ruta opcional de la carpeta donde se almacenarán los registros.
        /// Si es null, se utiliza la ubicación predeterminada de Buddy.
        /// </param>
        public RegistroPesoEntrenamientoRepository(string? carpetaDatos = null)
            : base("pesos_entrenamiento.json", "cargas de entrenamiento", carpetaDatos)
        {
        }

        /// <summary>
        /// Carga los registros de pesos de entrenamiento almacenados.
        /// </summary>
        /// <returns>Lista de registros recuperados del almacenamiento.</returns>
        public List<RegistroPesoEntrenamiento> CargarRegistros() => Cargar();

        /// <summary>
        /// Guarda la lista de registros de pesos de entrenamiento.
        /// </summary>
        /// <param name="registros">Lista de registros que se desea almacenar.</param>
        public void GuardarRegistros(List<RegistroPesoEntrenamiento> registros) => Guardar(registros);
    }
}
