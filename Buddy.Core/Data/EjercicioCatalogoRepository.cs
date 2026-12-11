using System.Collections.Generic;
using System.IO;
using Buddy.Models;

namespace Buddy.Data
{
    /// <summary>
    /// Proporciona acceso al catálogo de ejercicios mediante el archivo catalogo_ejercicios.json,
    /// con los mecanismos de respaldo y recuperación de <see cref="RepositorioJson{T}"/>.
    /// </summary>
    public class EjercicioCatalogoRepository : RepositorioJson<EjercicioCatalogo>
    {
        private const string NombreArchivo = "catalogo_ejercicios.json";

        private readonly string rutaArchivo;

        /// <summary>
        /// Inicializa el repositorio del catálogo de ejercicios.
        /// </summary>
        /// <param name="carpetaDatos">Ruta de la carpeta donde se almacenará el catálogo.</param>
        public EjercicioCatalogoRepository(string carpetaDatos)
            : base(NombreArchivo, "entradas del catálogo de ejercicios", carpetaDatos)
        {
            rutaArchivo = Path.Combine(carpetaDatos, NombreArchivo);
        }

        /// <summary>
        /// Indica si el catálogo ya se guardó alguna vez: existe el archivo principal o su respaldo, aunque estén dañados.
        /// Permite distinguir una instalación nueva de un catálogo que no puede leerse.
        /// </summary>
        public bool ExisteCatalogo => File.Exists(rutaArchivo) || File.Exists(rutaArchivo + ".bak");

        /// <summary>
        /// Carga los ejercicios almacenados.
        /// </summary>
        /// <returns>Lista de ejercicios recuperados del almacenamiento.</returns>
        public List<EjercicioCatalogo> CargarEjercicios() => Cargar();

        /// <summary>
        /// Guarda la lista de ejercicios.
        /// </summary>
        /// <param name="ejercicios">Lista de ejercicios que se desea almacenar.</param>
        public void GuardarEjercicios(List<EjercicioCatalogo> ejercicios) => Guardar(ejercicios);
    }
}
