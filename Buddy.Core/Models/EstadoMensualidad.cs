namespace Buddy.Models
{
    /// <summary>
    /// Define la situación de un socio respecto al pago de su mensualidad.
    /// Se calcula al consultarla y no se almacena.
    /// </summary>
    public enum EstadoMensualidad
    {
        /// <summary>
        /// El socio no tiene ningún pago registrado.
        /// </summary>
        SinPagos,
        /// <summary>
        /// La cobertura del socio está vigente y faltan más de siete días para su vencimiento.
        /// </summary>
        AlDia,
        /// <summary>
        /// La cobertura del socio está vigente y vence dentro de siete días o menos, incluido el mismo día.
        /// </summary>
        PorVencer,
        /// <summary>
        /// La cobertura del socio ya venció y no se ha registrado un nuevo pago.
        /// </summary>
        Atrasado
    }
}
