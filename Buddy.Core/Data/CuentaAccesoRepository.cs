using System.Collections.Generic;
using Buddy.Models;

namespace Buddy.Data
{
    /// <summary>
    /// Proporciona acceso a las cuentas de administradores y socios
    /// mediante el archivo cuentas_acceso.json, con los mecanismos
    /// de respaldo y recuperación de <see cref="RepositorioJson{T}"/>.
    /// </summary>
    public class CuentaAccesoRepository : RepositorioJson<CuentaAcceso>
    {
        /// <summary>
        /// Inicializa el repositorio de cuentas de acceso.
        /// </summary>
        /// <param name="carpetaDatos">
        /// Ruta opcional de la carpeta donde se almacenarán las cuentas.
        /// Si es null, se utiliza la ubicación predeterminada de Buddy.
        /// </param>
        public CuentaAccesoRepository(string? carpetaDatos = null)
            : base("cuentas_acceso.json", "cuentas de acceso", carpetaDatos)
        {
        }

        /// <summary>
        /// Carga las cuentas almacenadas.
        /// </summary>
        public List<CuentaAcceso> CargarCuentas() => Cargar();

        /// <summary>
        /// Guarda la lista de cuentas.
        /// </summary>
        public void GuardarCuentas(List<CuentaAcceso> cuentas) => Guardar(cuentas);
    }
}
