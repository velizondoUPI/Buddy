using System.Collections.Generic;
using Buddy.Models;

namespace Buddy.Data
{
    /// <summary>
    /// Proporciona acceso a los datos de las notificaciones mediante el archivo
    /// notificaciones.json, con los mecanismos de respaldo y recuperación de <see cref="RepositorioJson{T}"/>.
    /// </summary>
    public class NotificacionRepository : RepositorioJson<Notificacion>
    {
        /// <summary>
        /// Inicializa el repositorio de notificaciones.
        /// </summary>
        /// <param name="carpetaDatos">
        /// Ruta opcional de la carpeta donde se almacenarán las notificaciones.
        /// Si es null, se utiliza la ubicación predeterminada de Buddy.
        /// </param>
        public NotificacionRepository(string? carpetaDatos = null)
            : base("notificaciones.json", "notificaciones", carpetaDatos)
        {
        }

        /// <summary>
        /// Carga las notificaciones almacenadas.
        /// </summary>
        /// <returns>Lista de notificaciones recuperadas del almacenamiento.</returns>
        public List<Notificacion> CargarNotificaciones() => Cargar();

        /// <summary>
        /// Guarda la lista de notificaciones.
        /// </summary>
        /// <param name="notificaciones">Lista de notificaciones que se desea almacenar.</param>
        public void GuardarNotificaciones(List<Notificacion> notificaciones) => Guardar(notificaciones);
    }
}
