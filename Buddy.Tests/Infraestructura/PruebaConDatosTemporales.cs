namespace Buddy.Tests.Infraestructura;

/// <summary>
/// Clase base de las pruebas que guardan datos. Antes de cada prueba crea una carpeta temporal
/// exclusiva y, al terminar, la elimina aunque la prueba haya fallado.
/// </summary>
public abstract class PruebaConDatosTemporales
{
    /// <summary>
    /// Carpeta temporal exclusiva de la prueba en ejecución.
    /// </summary>
    protected string Carpeta { get; private set; } = string.Empty;

    /// <summary>
    /// Crea la carpeta temporal de la prueba.
    /// </summary>
    [TestInitialize]
    public void CrearCarpetaTemporal() => Carpeta = EjecucionDePruebas.CrearCarpetaPrueba();

    /// <summary>
    /// Elimina la carpeta temporal de la prueba. MSTest lo ejecuta también cuando la prueba falla.
    /// </summary>
    [TestCleanup]
    public void EliminarCarpetaTemporal()
    {
        if (Carpeta.Length > 0)
            EjecucionDePruebas.EliminarCarpetaPrueba(Carpeta);
    }

    /// <summary>
    /// Obtiene la ruta de una subcarpeta de la carpeta temporal, para pruebas que necesitan varias.
    /// </summary>
    /// <param name="nombre">Nombre de la subcarpeta.</param>
    /// <returns>Ruta de la subcarpeta; el repositorio que la utilice la creará.</returns>
    protected string Subcarpeta(string nombre) => Path.Combine(Carpeta, nombre);

    /// <summary>
    /// Ejecuta una acción con un archivo marcado como de solo lectura, para provocar un fallo de guardado.
    /// El atributo se restablece aunque la acción lance una excepción.
    /// </summary>
    /// <param name="ruta">Archivo que se bloqueará.</param>
    /// <param name="accion">Acción que se ejecutará con el archivo bloqueado.</param>
    protected static void ConArchivoDeSoloLectura(string ruta, Action accion)
    {
        File.SetAttributes(ruta, FileAttributes.ReadOnly);
        try
        {
            accion();
        }
        finally
        {
            File.SetAttributes(ruta, FileAttributes.Normal);
        }
    }

    /// <summary>
    /// Calcula la huella SHA-256 de un archivo, para comprobar que no cambió.
    /// </summary>
    /// <param name="ruta">Archivo cuya huella se calculará.</param>
    /// <returns>Huella en hexadecimal.</returns>
    protected static string Huella(string ruta) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(ruta)));
}
