using System;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Contiene los datos de una notificación que se desea registrar, antes de asignarle un identificador.
    /// </summary>
    /// <param name="IdUsuario">Identificador del usuario que recibirá la notificación.</param>
    /// <param name="Tipo">Tipo de evento que origina la notificación.</param>
    /// <param name="IdOrigen">Identificador del registro que origina la notificación.</param>
    /// <param name="Titulo">Título de la notificación.</param>
    /// <param name="Mensaje">Mensaje de la notificación.</param>
    /// <param name="Fecha">Fecha y hora del evento.</param>
    public sealed record DatosNotificacion(
        int IdUsuario, TipoNotificacion Tipo, int IdOrigen, string Titulo, string Mensaje, DateTime Fecha);
}
