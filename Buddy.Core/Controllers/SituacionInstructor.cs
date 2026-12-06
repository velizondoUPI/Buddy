namespace Buddy.Controllers
{
    /// <summary>
    /// Define la situación del instructor asignado a una clase al momento de consultarla.
    /// </summary>
    public enum SituacionInstructor
    {
        /// <summary>
        /// La clase no tiene instructor asignado.
        /// </summary>
        SinInstructor,
        /// <summary>
        /// El instructor existe, es instructor de clases grupales y tiene la cuenta activa.
        /// </summary>
        Habilitado,
        /// <summary>
        /// El instructor existe, pero cambió de tipo o su cuenta ya no está activa.
        /// La asignación se conserva hasta que se reasigne o se retire.
        /// </summary>
        NoCumpleRequisitos,
        /// <summary>
        /// La clase indica un instructor que no está registrado.
        /// </summary>
        NoRegistrado
    }
}
