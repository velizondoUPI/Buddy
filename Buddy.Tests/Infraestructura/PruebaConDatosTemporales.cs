namespace Buddy.Tests.Infraestructura;

/// <summary>
/// Clase base de las pruebas que guardan datos. Antes de cada prueba crea una carpeta temporal
/// exclusiva y, al terminar, la elimina aunque la prueba haya fallado.
/// </summary>
public abstract class PruebaConDatosTemporales
{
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

    protected string Subcarpeta(string nombre) => Path.Combine(Carpeta, nombre);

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

    protected static string Huella(string ruta) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(ruta)));
}
