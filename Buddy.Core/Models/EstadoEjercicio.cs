namespace Buddy.Models
{
    /// <summary>
    /// Define si un ejercicio del catálogo puede seleccionarse al crear o modificar rutinas.
    /// </summary>
    public enum EstadoEjercicio
    {
        /// <summary>
        /// El ejercicio está disponible para nuevas selecciones.
        /// </summary>
        Activo,
        /// <summary>
        /// El ejercicio ya no puede seleccionarse, pero se conserva en las rutinas que lo tenían.
        /// </summary>
        Inactivo
    }
}
