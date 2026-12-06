namespace Buddy.Models
{
    /// <summary>
    /// Define los posibles estados de una meta personal.
    /// El estado no se almacena: se calcula a partir de los valores y las fechas de la meta.
    /// </summary>
    public enum EstadoMeta
    {
        /// <summary>
        /// La meta aún no alcanza su objetivo y su fecha límite no ha pasado.
        /// </summary>
        EnProgreso,
        /// <summary>
        /// La meta alcanzó su objetivo dentro del plazo. Es un estado final.
        /// </summary>
        Cumplida,
        /// <summary>
        /// La fecha límite pasó sin que la meta alcanzara su objetivo. Es un estado final.
        /// </summary>
        Vencida
    }
}
