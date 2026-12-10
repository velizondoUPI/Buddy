namespace Buddy.Web.Configuracion;

/// <summary>
/// Opciones de la sección "Buddy" de appsettings.json.
/// </summary>
public sealed class OpcionesBuddy
{
    /// <summary>
    /// Nombre de la sección de configuración.
    /// </summary>
    public const string Seccion = "Buddy";

    /// <summary>
    /// Carpeta absoluta de los datos de Buddy.Web. Admite variables de entorno, como %LOCALAPPDATA%.
    /// Si está vacía, se usa %LOCALAPPDATA%\BuddyWeb.
    /// </summary>
    public string? CarpetaDatos { get; set; }

    /// <summary>
    /// Cultura de toda la interfaz: fechas, horas y números decimales.
    /// </summary>
    public string Cultura { get; set; } = "es-CR";
}
