using System.Collections.Generic;
using Buddy.Models;

namespace Buddy.Data
{
    /// <summary>
    /// Proporciona acceso a los pagos de mensualidades y sus facturas mediante el archivo pagos_mensualidades.json,
    /// con los mecanismos de respaldo y recuperación de <see cref="RepositorioJson{T}"/>.
    /// </summary>
    public class PagoMensualidadRepository : RepositorioJson<PagoMensualidad>
    {
        /// <summary>
        /// Inicializa el repositorio de pagos de mensualidades.
        /// </summary>
        /// <param name="carpetaDatos">
        /// Ruta opcional de la carpeta donde se almacenarán los pagos.
        /// Si es null, se utiliza la ubicación predeterminada de Buddy.
        /// </param>
        public PagoMensualidadRepository(string? carpetaDatos = null)
            : base("pagos_mensualidades.json", "mensualidades", carpetaDatos)
        {
        }

        /// <summary>
        /// Carga los pagos almacenados.
        /// </summary>
        /// <returns>Lista de pagos recuperados del almacenamiento.</returns>
        public List<PagoMensualidad> CargarPagos() => Cargar();

        /// <summary>
        /// Guarda la lista de pagos.
        /// </summary>
        /// <param name="pagos">Lista de pagos que se desea almacenar.</param>
        public void GuardarPagos(List<PagoMensualidad> pagos) => Guardar(pagos);
    }
}
