using System;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Representa una insignia obtenida por un usuario, con la definición del catálogo
    /// y un mensaje de reconocimiento independiente de la interfaz.
    /// </summary>
    /// <param name="Insignia">Definición de la insignia en el catálogo.</param>
    /// <param name="IdUsuario">Identificador del usuario que obtuvo la insignia.</param>
    /// <param name="IdMetaOrigen">Identificador de la meta que originó la insignia.</param>
    /// <param name="FechaObtencion">Fecha y hora del logro.</param>
    public sealed record InsigniaObtenida(Insignia Insignia, int IdUsuario, int IdMetaOrigen, DateTime FechaObtencion)
    {
        /// <summary>
        /// Obtiene el mensaje de reconocimiento que puede mostrarse al usuario.
        /// </summary>
        public string Mensaje =>
            $"¡Felicidades! Obtuviste la insignia \"{Insignia.Nombre}\". {Insignia.MensajeReconocimiento}";
    }
}
