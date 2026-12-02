using System.Collections.Generic;
using System.Linq;

namespace Buddy.Models
{
    /// <summary>
    /// Contiene el catálogo fijo de insignias del sistema Buddy: por logros (1 a 5)
    /// y por incumplimiento (6 a 8).
    /// </summary>
    /// <remarks>
    /// Los identificadores se guardan en insignias_usuarios.json, por lo que nunca deben
    /// cambiarse ni reutilizarse. Una definición referenciada por asignaciones guardadas
    /// no debe eliminarse del catálogo: esas asignaciones dejarían de poder cargarse.
    /// Las colecciones, también las filtradas por tipo, son de solo lectura y sus elementos son inmutables.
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
        /// Identificador fijo de la insignia "Objetivo pendiente".
        /// </summary>
        public const int ObjetivoPendiente = 6;

        /// <summary>
        /// Identificador fijo de la insignia "Oportunidad de mejora".
        /// </summary>
        public const int OportunidadDeMejora = 7;

        /// <summary>
        /// Identificador fijo de la insignia "Momento de retomar".
        /// </summary>
        public const int MomentoDeRetomar = 8;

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
                CondicionInsignia.CumplidaAntesDeTiempo, 1),
            new(ObjetivoPendiente, "Objetivo pendiente", "Tener una meta personal vencida sin cumplir.",
                "Una de tus metas venció sin alcanzar el objetivo. Revisa si el plazo era realista y registra una nueva meta.",
                TipoInsignia.Incumplimiento, CondicionInsignia.MetasVencidas, 1),
            new(OportunidadDeMejora, "Oportunidad de mejora", "Tener tres metas personales vencidas sin cumplir.",
                "Tres de tus metas vencieron sin cumplirse. Prueba con metas más pequeñas o plazos más amplios.",
                TipoInsignia.Incumplimiento, CondicionInsignia.MetasVencidas, 3),
            new(MomentoDeRetomar, "Momento de retomar", "Tener cinco metas personales vencidas sin cumplir.",
                "Cinco de tus metas vencieron sin cumplirse. Es un buen momento para retomar con un objetivo alcanzable.",
                TipoInsignia.Incumplimiento, CondicionInsignia.MetasVencidas, 5)
        }.AsReadOnly();

        /// <summary>
        /// Busca una insignia del catálogo mediante su identificador.
        /// </summary>
        /// <param name="id">Identificador de la insignia.</param>
        /// <returns>La insignia encontrada, o null si no existe.</returns>
        public static Insignia? ObtenerPorId(int id) => Todas.FirstOrDefault(i => i.Id == id);

        /// <summary>
        /// Obtiene las insignias de un tipo, ordenadas por identificador.
        /// </summary>
        /// <param name="tipo">Tipo de insignia.</param>
        /// <returns>Nueva colección de solo lectura con las insignias del tipo indicado.</returns>
        public static IReadOnlyList<Insignia> ObtenerPorTipo(TipoInsignia tipo) =>
            Todas.Where(i => i.Tipo == tipo).ToList().AsReadOnly();
    }
}
