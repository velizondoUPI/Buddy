namespace Buddy.Tests.Infraestructura;

/// <summary>
/// Administra las carpetas temporales de una ejecución de las pruebas.
/// Cada ejecución tiene su propia carpeta raíz dentro de %TEMP%\BuddyTests y cada prueba,
/// una subcarpeta dentro de ella. Antes de cualquier eliminación se verifica la ruta,
/// de modo que nunca se borre la carpeta compartida, otra ejecución ni los datos reales.
/// </summary>
[TestClass]
public sealed class EjecucionDePruebas
{
    /// <summary>
    /// Carpeta compartida por todas las ejecuciones. Nunca se elimina.
    /// </summary>
    public static string CarpetaCompartida { get; } =
        Path.Combine(Path.GetFullPath(Path.GetTempPath()), "BuddyTests");

    /// <summary>
    /// Carpeta raíz exclusiva de esta ejecución.
    /// </summary>
    public static string RaizEjecucion { get; } =
        Path.Combine(CarpetaCompartida, "ejecucion-" + Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Carpeta de datos reales de Buddy, que las pruebas nunca deben utilizar.
    /// </summary>
    public static string CarpetaReal { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Buddy");

    /// <summary>
    /// Crea una subcarpeta nueva y exclusiva para una prueba.
    /// </summary>
    /// <returns>Ruta completa de la carpeta creada.</returns>
    /// <exception cref="InvalidOperationException">
    /// Se produce cuando la ruta resultante corresponde a la carpeta de datos reales.
    /// </exception>
    public static string CrearCarpetaPrueba()
    {
        string carpeta = Path.Combine(RaizEjecucion, Guid.NewGuid().ToString("N"));
        if (EstaDentroDe(carpeta, CarpetaReal) || !EstaDentroDe(carpeta, RaizEjecucion))
            throw new InvalidOperationException($"La carpeta de prueba no es válida: {carpeta}");

        Directory.CreateDirectory(carpeta);
        return carpeta;
    }

    /// <summary>
    /// Elimina la carpeta de una prueba, después de verificar que pertenece a esta ejecución.
    /// </summary>
    /// <param name="carpeta">Carpeta creada con <see cref="CrearCarpetaPrueba"/>.</param>
    public static void EliminarCarpetaPrueba(string carpeta) => Eliminar(carpeta, RaizEjecucion);

    /// <summary>
    /// Elimina la carpeta raíz de esta ejecución al terminar todas las pruebas.
    /// No elimina la carpeta compartida ni las carpetas de otras ejecuciones.
    /// </summary>
    [AssemblyCleanup]
    public static void EliminarCarpetaEjecucion() => Eliminar(RaizEjecucion, CarpetaCompartida);

    private static void Eliminar(string carpeta, string contenedor)
    {
        if (!EstaDentroDe(carpeta, contenedor) || EstaDentroDe(carpeta, CarpetaReal))
            throw new InvalidOperationException($"Se rechazó eliminar una carpeta fuera de las pruebas: {carpeta}");
        if (!Directory.Exists(carpeta))
            return;

        // Algunas pruebas marcan archivos como de solo lectura para provocar fallos de guardado.
        foreach (string archivo in Directory.EnumerateFiles(carpeta, "*", SearchOption.AllDirectories))
            File.SetAttributes(archivo, FileAttributes.Normal);
        Directory.Delete(carpeta, recursive: true);
    }

    // Exige que la ruta sea una subcarpeta del contenedor, nunca el contenedor mismo.
    private static bool EstaDentroDe(string ruta, string contenedor)
    {
        string rutaCompleta = Path.GetFullPath(ruta).TrimEnd(Path.DirectorySeparatorChar);
        string contenedorCompleto = Path.GetFullPath(contenedor).TrimEnd(Path.DirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        return rutaCompleta.StartsWith(contenedorCompleto, StringComparison.OrdinalIgnoreCase);
    }
}
