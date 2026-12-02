namespace Buddy.Models
{
    /// <summary>
    /// Define las condiciones que permiten obtener una insignia.
    /// Todas se comprueban con las metas personales cumplidas del usuario.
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
        CumplidaAntesDeTiempo
    }
}
