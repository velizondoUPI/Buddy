namespace Buddy.Models
{
    /// <summary>
    /// Define los tipos de notificación. Los valores nuevos se agregan al final y nunca
    /// se reordenan, para conservar los valores existentes.
    /// </summary>
    public enum TipoNotificacion
    {
        /// <summary>
        /// Notificación generada cuando un entrenador asigna una rutina al usuario.
        /// </summary>
        RutinaAsignada,
        /// <summary>
        /// Notificación generada cuando el usuario alcanza el objetivo de una meta personal.
        /// </summary>
        MetaCumplida,
        /// <summary>
        /// Notificación generada cuando el usuario obtiene una insignia por logros.
        /// </summary>
        InsigniaLogro,
        /// <summary>
        /// Notificación generada cuando se registra una medición física del usuario.
        /// </summary>
        MedicionRegistrada
    }
}
