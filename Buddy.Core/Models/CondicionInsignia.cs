namespace Buddy.Models
{
    /// <summary>
    /// Define las condiciones que permiten obtener una insignia. Se comprueban con las metas
    /// personales del usuario: las de logro con las cumplidas y las de incumplimiento con las vencidas.
    /// Los valores nuevos se agregan al final para conservar los valores numéricos existentes.
    /// </summary>
    public enum CondicionInsignia
    {
        /// <summary>
        /// Haber cumplido al menos la cantidad de metas indicada por el umbral de la insignia.
        /// </summary>
        MetasCumplidas,
        /// <summary>
        /// Haber cumplido una meta con un valor estrictamente más allá de su objetivo.
        /// </summary>
        ObjetivoSuperado,
        /// <summary>
        /// Haber cumplido una meta en la primera mitad de su plazo, nunca el mismo día de la fecha límite.
        /// </summary>
        CumplidaAntesDeTiempo,
        /// <summary>
        /// Tener al menos la cantidad de metas vencidas sin cumplir indicada por el umbral de la insignia.
        /// Una meta que vence hoy aún no cuenta.
        /// </summary>
        MetasVencidas
    }
}
