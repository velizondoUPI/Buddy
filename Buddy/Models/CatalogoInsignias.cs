using System.Collections.Generic;
using System.Linq;

namespace Buddy.Models
{
    /// <summary>
    /// Contiene el catálogo fijo de insignias por logros del sistema Buddy.
    /// </summary>
    /// <remarks>
    /// Los identificadores se guardan en insignias_usuarios.json, por lo que nunca deben
    /// cambiarse ni reutilizarse. Una definición referenciada por asignaciones guardadas
    /// no debe eliminarse del catálogo: esas asignaciones dejarían de poder cargarse.
    /// La colección es de solo lectura y sus elementos son inmutables.
    /// </remarks>
    public static class CatalogoInsignias
    {
        /// <summary>
        /// Identificador fijo de la insignia "Primer logro".
        /// </summary>
        public const int PrimerLogro = 1;

        /// <summary>
        /// Identificador fijo de la insignia "Constancia".
        /// </summary>
        public const int Constancia = 2;

        /// <summary>
        /// Identificador fijo de la insignia "Superación personal".
        /// </summary>
        public const int SuperacionPersonal = 3;

        /// <summary>
        /// Identificador fijo de la insignia "Objetivo superado".
        /// </summary>
        public const int ObjetivoSuperado = 4;

        /// <summary>
        /// Identificador fijo de la insignia "Antes de tiempo".
        /// </summary>
        public const int AntesDeTiempo = 5;

        /// <summary>
        /// Obtiene todas las insignias del catálogo, ordenadas por identificador.
        /// </summary>
        public static IReadOnlyList<Insignia> Todas { get; } = new List<Insignia>
        {
            new(PrimerLogro, "Primer logro", "Completar la primera meta personal.",
                "Completaste tu primera meta personal.", TipoInsignia.Logro, CondicionInsignia.MetasCumplidas, 1),
            new(Constancia, "Constancia", "Completar cinco metas personales.",
                "Completaste cinco metas personales.", TipoInsignia.Logro, CondicionInsignia.MetasCumplidas, 5),
            new(SuperacionPersonal, "Superación personal", "Completar diez metas personales.",
                "Completaste diez metas personales.", TipoInsignia.Logro, CondicionInsignia.MetasCumplidas, 10),
            new(ObjetivoSuperado, "Objetivo superado", "Superar el valor objetivo de una meta personal.",
                "Superaste el valor objetivo de una meta personal.", TipoInsignia.Logro, CondicionInsignia.ObjetivoSuperado, 1),
            new(AntesDeTiempo, "Antes de tiempo", "Completar una meta en la primera mitad de su plazo.",
                "Completaste una meta en la primera mitad de su plazo.", TipoInsignia.Logro,
                CondicionInsignia.CumplidaAntesDeTiempo, 1)
        }.AsReadOnly();

        /// <summary>
        /// Busca una insignia del catálogo mediante su identificador.
        /// </summary>
        /// <param name="id">Identificador de la insignia.</param>
        /// <returns>La insignia encontrada, o null si no existe.</returns>
        public static Insignia? ObtenerPorId(int id) => Todas.FirstOrDefault(i => i.Id == id);
    }
}
