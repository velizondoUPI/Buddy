namespace Buddy.Models
{
    /// <summary>
    /// Define los tipos de insignia. Los valores nuevos se agregan al final
    /// para conservar los valores numéricos existentes.
    /// </summary>
    public enum TipoInsignia
    {
        /// <summary>
        /// Insignia que reconoce un logro del usuario, como cumplir o superar sus metas.
        /// </summary>
        Logro,
        /// <summary>
        /// Insignia informativa que señala metas no cumplidas, para identificar oportunidades de mejora.
        /// </summary>
        Incumplimiento
    }
}
