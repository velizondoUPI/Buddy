using Buddy.Importacion;

namespace Buddy.Tests.Importacion;

/// <summary>
/// Pruebas de <see cref="ImportacionInterrumpidaException"/>: mensaje para la persona,
/// resumen de una importación parcial y conservación del error original.
/// </summary>
[TestClass]
public sealed class ImportacionInterrumpidaExceptionTests
{
    [TestMethod]
    public void Constructor_ImportacionParcial_ConservaElResumenYElErrorOriginal()
    {
        // Arrange: dos registros se guardaron antes de que fallara el tercero.
        ResultadoImportacion resultado = new();
        resultado.AgregarImportado(2, "ana.ficticia");
        resultado.AgregarImportado(3, "luis.ficticio");
        resultado.AgregarRechazado(4, "eva.ficticia", "No se pudo guardar el registro.");
        IOException causa = new(@"C:\ruta\interna\usuarios.json está en uso.");

        // Act
        ImportacionInterrumpidaException error = new(resultado, 4, causa);

        // Assert: el mensaje no incluye la ruta del error original.
        Assert.AreEqual("La importación se detuvo en la línea 4 porque no se pudieron guardar los datos. " +
            "Se importaron 2 registros antes del error; las filas siguientes no se procesaron.", error.Message);
        Assert.AreSame(resultado, error.Resultado);
        Assert.AreEqual(4, error.Linea);
        Assert.AreSame(causa, error.InnerException);
        Assert.IsInstanceOfType<InvalidOperationException>(error);
    }

    [TestMethod]
    public void Constructor_ArgumentosNull_LanzaArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new ImportacionInterrumpidaException(null!, 2, new IOException()));
        Assert.ThrowsExactly<ArgumentNullException>(() => new ImportacionInterrumpidaException(new ResultadoImportacion(), 2, null!));
    }
}
