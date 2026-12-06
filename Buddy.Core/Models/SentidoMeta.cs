namespace Buddy.Models
{
    /// <summary>
    /// Define si una meta personal busca aumentar o disminuir un valor.
    /// Se deduce comparando el valor objetivo con el valor inicial.
    /// </summary>
    public enum SentidoMeta
    {
        /// <summary>
        /// El valor objetivo es mayor que el inicial; por ejemplo, correr más kilómetros.
        /// </summary>
        Ascendente,
        /// <summary>
        /// El valor objetivo es menor que el inicial; por ejemplo, reducir el peso.
        /// </summary>
        Descendente
    }
}
