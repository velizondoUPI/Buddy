using Buddy.Importacion;

namespace Buddy.Tests.Importacion;

/// <summary>
/// Pruebas de <see cref="ResultadoImportacion"/>: registro de aceptados y rechazados,
/// orden por línea, totales y validación de los datos recibidos.
/// </summary>
[TestClass]
public sealed class ResultadoImportacionTests
{
    [TestMethod]
    public void ResultadoNuevo_NoTieneRegistros()
    {
        ResultadoImportacion resultado = new();

        Assert.IsEmpty(resultado.Importados);
        Assert.IsEmpty(resultado.Rechazados);
        Assert.AreEqual(0, resultado.TotalProcesados);
    }

    [TestMethod]
    public void Agregar_RegistrosDesordenados_LosDevuelveOrdenadosPorLinea()
    {
        // Arrange
        ResultadoImportacion resultado = new();

        // Act
        resultado.AgregarImportado(5, " luis.ficticio ");
        resultado.AgregarImportado(2, "ana.ficticia");
        resultado.AgregarRechazado(4, "eva.ficticia", " El correo electrónico ya está registrado. ");
        resultado.AgregarRechazado(3, "", "La columna \"correo\" es obligatoria.");

        // Assert
        CollectionAssert.AreEqual(
            new[] { new RegistroImportado(2, "ana.ficticia"), new RegistroImportado(5, "luis.ficticio") },
            resultado.Importados.ToArray());
        CollectionAssert.AreEqual(
            new[]
            {
                new RegistroRechazado(3, "", "La columna \"correo\" es obligatoria."),
                new RegistroRechazado(4, "eva.ficticia", "El correo electrónico ya está registrado.")
            },
            resultado.Rechazados.ToArray());
        Assert.AreEqual(4, resultado.TotalProcesados);
    }

    [TestMethod]
    public void AgregarRechazados_FilasDelLector_LasIncorpora()
    {
        ResultadoImportacion resultado = new();
        ArchivoCsv archivo = LectorCsv.Leer(
            System.Text.Encoding.UTF8.GetBytes("nombre,correo\nAna\nLuis,l@ejemplo.test"), ["nombre", "correo"]);

        resultado.AgregarRechazados(archivo.FilasRechazadas);

        Assert.HasCount(1, resultado.Rechazados);
        Assert.AreEqual(2, resultado.Rechazados[0].Linea);
    }

    [TestMethod]
    public void Listas_NoSePuedenModificarDesdeAfuera()
    {
        ResultadoImportacion resultado = new();
        resultado.AgregarImportado(2, "ana.ficticia");

        IList<RegistroImportado> lista = (IList<RegistroImportado>)resultado.Importados;

        Assert.ThrowsExactly<NotSupportedException>(() => lista.Add(new RegistroImportado(3, "otro")));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void AgregarImportado_LineaInvalida_LanzaArgumentOutOfRangeException(int linea)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new ResultadoImportacion().AgregarImportado(linea, "x"));
    }

    [TestMethod]
    public void AgregarImportado_IdentificadorNull_LanzaArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new ResultadoImportacion().AgregarImportado(2, null!));
    }

    [TestMethod]
    public void AgregarRechazado_LineaInvalida_LanzaArgumentOutOfRangeException()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new ResultadoImportacion().AgregarRechazado(0, "x", "Motivo."));
    }

    [TestMethod]
    public void AgregarRechazado_IdentificadorNull_LanzaArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new ResultadoImportacion().AgregarRechazado(2, null!, "Motivo."));
    }

    [TestMethod]
    [DataRow("", DisplayName = "Vacío")]
    [DataRow("  ", DisplayName = "Solo espacios")]
    public void AgregarRechazado_MotivoVacio_LanzaArgumentException(string motivo)
    {
        Assert.ThrowsExactly<ArgumentException>(() => new ResultadoImportacion().AgregarRechazado(2, "x", motivo));
    }

    [TestMethod]
    public void AgregarRechazado_MotivoNull_LanzaArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new ResultadoImportacion().AgregarRechazado(2, "x", null!));
    }

    [TestMethod]
    public void AgregarRechazados_ColeccionNull_LanzaArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new ResultadoImportacion().AgregarRechazados(null!));
    }
}
