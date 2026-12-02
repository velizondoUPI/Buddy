using System;
using System.Text.Json.Serialization;

namespace Buddy.Models
{
    /// <summary>
    /// Representa una insignia obtenida por un usuario, junto con la meta que la originó.
    /// El nombre, el tipo y la condición no se almacenan: se obtienen de <see cref="CatalogoInsignias"/>.
    /// Valida sus datos al crearse, también cuando se cargan desde el JSON.
    /// </summary>
    public class InsigniaUsuario
    {
        /// <summary>
        /// Obtiene el identificador único de la asignación.
        /// </summary>
        public int Id { get; private set; }

        /// <summary>
        /// Obtiene el identificador del usuario que obtuvo la insignia.
        /// </summary>
        public int IdUsuario { get; private set; }

        /// <summary>
        /// Obtiene el identificador de la insignia en el catálogo.
        /// </summary>
        public int IdInsignia { get; private set; }

        /// <summary>
        /// Obtiene el identificador de la meta que sirve de evidencia para la insignia.
        /// </summary>
        public int IdMetaOrigen { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora del logro, que es la fecha de cumplimiento de la meta de origen.
        /// </summary>
        public DateTime FechaObtencion { get; private set; }

        /// <summary>
        /// Inicializa una insignia obtenida y valida sus datos.
        /// Las excepciones se lanzan sin nombre de parámetro, igual que en <see cref="MetaPersonal"/>.
        /// </summary>
        /// <param name="id">Identificador único de la asignación, mayor que cero.</param>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <param name="idInsignia">Identificador de una insignia existente en el catálogo.</param>
        /// <param name="idMetaOrigen">Identificador de la meta que originó la insignia, mayor que cero.</param>
        /// <param name="fechaObtencion">Fecha y hora del logro.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Se produce cuando el identificador de la asignación es menor o igual a cero.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el usuario o la meta no son válidos, la insignia no existe
        /// en el catálogo o la fecha de obtención no está definida.
        /// </exception>
        [JsonConstructor]
        public InsigniaUsuario(int id, int idUsuario, int idInsignia, int idMetaOrigen, DateTime fechaObtencion)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));
            if (idUsuario <= 0)
                throw new ArgumentException("La insignia debe pertenecer a un usuario.");
            if (CatalogoInsignias.ObtenerPorId(idInsignia) == null)
                throw new ArgumentException("La insignia indicada no existe en el catálogo.");
            if (idMetaOrigen <= 0)
                throw new ArgumentException("La insignia debe indicar la meta que la originó.");
            if (fechaObtencion == default)
                throw new ArgumentException("La fecha de obtención es obligatoria.");
            Id = id;
            IdUsuario = idUsuario;
            IdInsignia = idInsignia;
            IdMetaOrigen = idMetaOrigen;
            FechaObtencion = fechaObtencion;
        }
    }
}
