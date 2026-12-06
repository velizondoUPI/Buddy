using System;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Representa una insignia obtenida por un usuario, con la definición del catálogo
    /// y un mensaje independiente de la interfaz.
    /// </summary>
    /// <param name="Insignia">Definición de la insignia en el catálogo.</param>
    /// <param name="IdUsuario">Identificador del usuario que obtuvo la insignia.</param>
    /// <param name="IdMetaOrigen">Identificador de la meta que originó la insignia.</param>
    /// <param name="FechaObtencion">
    /// Momento en que se cumplió la condición, no necesariamente el momento en que se guardó la asignación.
    /// </param>
    public sealed record InsigniaObtenida(Insignia Insignia, int IdUsuario, int IdMetaOrigen, DateTime FechaObtencion)
    {
        /// <summary>
        /// Obtiene el mensaje que puede mostrarse al usuario: de felicitación para los logros
        /// e informativo, con el motivo y una sugerencia, para los incumplimientos.
        /// </summary>
        public string Mensaje =>
            $"{(Insignia.Tipo == TipoInsignia.Logro ? "¡Felicidades! Obtuviste" : "Recibiste")} " +
            $"la insignia \"{Insignia.Nombre}\". {Insignia.MensajeReconocimiento}";
    }
}
