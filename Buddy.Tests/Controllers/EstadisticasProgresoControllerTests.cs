using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Tests.Infraestructura;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="EstadisticasProgresoController"/>: resumen de progreso, valores inicial y final,
/// diferencias de cada indicador, medidas opcionales, datos insuficientes, períodos, evolución histórica,
/// nombres y unidades, y validaciones.
/// </summary>
[TestClass]
public sealed class EstadisticasProgresoControllerTests : PruebaConDatosTemporales
{
    private UsuarioController usuarios = null!;

    [TestInitialize]
    public void PrepararUsuarios() => usuarios = DatosFicticios.UsuariosRegistrados(Carpeta);

    private MedicionController CrearMediciones() =>
        new(new MedicionRepository(Carpeta), DatosFicticios.BusquedaDeUsuarios(usuarios));

    private EstadisticasProgresoController CrearControlador() => new(CrearMediciones());

    private static MedicionFisica Medicion(
        int id, int idUsuario, int diasAtras, decimal peso, decimal estatura, decimal? cintura, decimal? grasa)
    {
        DateTime fecha = DateTime.Today.AddDays(-diasAtras).AddHours(8);
        return new MedicionFisica(id, idUsuario, fecha, fecha.AddHours(1), peso, estatura, cintura, null, null, null, null, grasa);
    }

    // Tres mediciones del usuario 1 (la del día -15 sin cintura ni grasa) y una del usuario 2.
    private void GuardarMedicionesDeProgreso() =>
        new MedicionRepository(Carpeta).GuardarMediciones(
        [
            Medicion(1, 1, 30, 80m, 170m, 90m, 25.5m),
            Medicion(2, 1, 15, 78.5m, 170m, null, null),
            Medicion(3, 1, 1, 75m, 171m, 85m, 22m),
            Medicion(4, 2, 10, 60m, 160m, 70m, 30m)
        ]);

    private static EstadisticaIndicador Indicador(ResumenProgreso resumen, TipoIndicadorFisico tipo) =>
        resumen.Indicadores.Single(i => i.Tipo == tipo);

    // ===================== Constructor =====================

    [TestMethod]
    public void Constructor_MedicionesNulas_LanzaArgumentNullException()
    {
        // Act
        var error = Assert.ThrowsExactly<ArgumentNullException>(() => new EstadisticasProgresoController(null!));

        // Assert
        Assert.AreEqual("medicionController", error.ParamName);
    }

    // ===================== Resumen =====================

    [TestMethod]
    public void ObtenerEstadisticas_SinMediciones_DevuelveIndicadoresVacios()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        ResumenProgreso resumen = controlador.ObtenerEstadisticas(1);

        // Assert
        Assert.AreEqual(0, resumen.CantidadMediciones);
        Assert.IsNull(resumen.FechaPrimeraMedicion);
        Assert.AreEqual(9, resumen.Indicadores.Count);
        Assert.IsTrue(resumen.Indicadores.All(i => i.CantidadValores == 0 && i.ValorInicial == null && i.Diferencia == null));
    }

    [TestMethod]
    public void ObtenerEstadisticas_VariasMediciones_ResumeElPeriodoDelUsuario()
    {
        // Arrange
        GuardarMedicionesDeProgreso();
        var controlador = CrearControlador();

        // Act
        ResumenProgreso resumen = controlador.ObtenerEstadisticas(1);

        // Assert
        Assert.AreEqual(3, resumen.CantidadMediciones);
        Assert.AreEqual(DateTime.Today.AddDays(-30).AddHours(8), resumen.FechaPrimeraMedicion);
        Assert.AreEqual(DateTime.Today.AddDays(-1).AddHours(8), resumen.FechaUltimaMedicion);
        CollectionAssert.AreEqual(Enum.GetValues<TipoIndicadorFisico>(), resumen.Indicadores.Select(i => i.Tipo).ToArray());
    }

    [TestMethod]
    [DataRow(TipoIndicadorFisico.Peso, 3, 80.0, 75.0, -5.0, "kg", "kg")]
    [DataRow(TipoIndicadorFisico.Estatura, 3, 170.0, 171.0, 1.0, "cm", "cm")]
    [DataRow(TipoIndicadorFisico.Imc, 3, 27.68, 25.65, -2.03, "kg/m²", "kg/m²")]
    [DataRow(TipoIndicadorFisico.Cintura, 2, 90.0, 85.0, -5.0, "cm", "cm")]
    [DataRow(TipoIndicadorFisico.PorcentajeGrasa, 2, 25.5, 22.0, -3.5, "%", "puntos porcentuales")]
    public void ObtenerEstadisticas_CalculaValoresYDiferenciaDeCadaIndicador(
        TipoIndicadorFisico tipo, int cantidad, double inicial, double final, double diferencia,
        string unidad, string unidadDiferencia)
    {
        // Arrange: la medición sin cintura ni grasa no cuenta para esos indicadores.
        GuardarMedicionesDeProgreso();
        var controlador = CrearControlador();

        // Act
        EstadisticaIndicador indicador = Indicador(controlador.ObtenerEstadisticas(1), tipo);

        // Assert
        Assert.AreEqual(cantidad, indicador.CantidadValores);
        Assert.AreEqual((decimal)inicial, indicador.ValorInicial);
        Assert.AreEqual((decimal)final, indicador.ValorFinal);
        Assert.AreEqual((decimal)diferencia, indicador.Diferencia);
        Assert.AreEqual(unidad, indicador.Unidad);
        Assert.AreEqual(unidadDiferencia, indicador.UnidadDiferencia);
    }

    [TestMethod]
    public void ObtenerEstadisticas_IndicadorSinRegistrar_NoTieneValores()
    {
        // Arrange
        GuardarMedicionesDeProgreso();
        var controlador = CrearControlador();

        // Act
        EstadisticaIndicador pecho = Indicador(controlador.ObtenerEstadisticas(1), TipoIndicadorFisico.Pecho);

        // Assert
        Assert.AreEqual(0, pecho.CantidadValores);
        Assert.IsNull(pecho.ValorInicial);
        Assert.IsNull(pecho.FechaFinal);
    }

    [TestMethod]
    public void ObtenerEstadisticas_Periodo_UsaSoloLasMedicionesDelRangoYNoInventaDiferencias()
    {
        // Arrange
        GuardarMedicionesDeProgreso();
        var controlador = CrearControlador();

        // Act: desde hace 15 días, la cintura solo tiene un valor.
        ResumenProgreso resumen = controlador.ObtenerEstadisticas(1, DateTime.Today.AddDays(-15));

        // Assert
        Assert.AreEqual(2, resumen.CantidadMediciones);
        Assert.AreEqual(-3.5m, Indicador(resumen, TipoIndicadorFisico.Peso).Diferencia);
        EstadisticaIndicador cintura = Indicador(resumen, TipoIndicadorFisico.Cintura);
        Assert.AreEqual(1, cintura.CantidadValores);
        Assert.AreEqual(85m, cintura.ValorInicial);
        Assert.AreEqual(85m, cintura.ValorFinal);
        Assert.IsNull(cintura.Diferencia);
    }

    // ===================== Evolución =====================

    [TestMethod]
    [DataRow(TipoIndicadorFisico.Peso, "80|78.5|75")]
    [DataRow(TipoIndicadorFisico.Cintura, "90|-|85")]
    public void ObtenerEvolucion_DevuelveLosValoresEnOrdenCronologico(TipoIndicadorFisico tipo, string esperados)
    {
        // Arrange: un valor ausente se conserva como null para no ocultar la medición.
        GuardarMedicionesDeProgreso();
        var controlador = CrearControlador();

        // Act
        List<PuntoEvolucion> evolucion = controlador.ObtenerEvolucion(1, tipo);

        // Assert
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, evolucion.Select(p => p.IdMedicion).ToArray());
        Assert.AreEqual(esperados, string.Join('|', evolucion.Select(
            p => p.Valor?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "-")));
    }

    [TestMethod]
    public void ObtenerEvolucion_Periodo_FiltraPorFechaDeMedicion()
    {
        // Arrange
        GuardarMedicionesDeProgreso();
        var controlador = CrearControlador();

        // Act
        List<PuntoEvolucion> evolucion = controlador.ObtenerEvolucion(
            1, TipoIndicadorFisico.Peso, DateTime.Today.AddDays(-20), DateTime.Today.AddDays(-10));

        // Assert
        Assert.AreEqual(78.5m, evolucion.Single().Valor);
    }

    // ===================== Validaciones y nombres =====================

    [TestMethod]
    public void Consultas_ParametrosInvalidos_LanzanExcepcion()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act y Assert
        Assert.AreEqual("Debe seleccionar un usuario.",
            Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerEstadisticas(null)).Message);
        Assert.AreEqual("El usuario seleccionado no es válido.",
            Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerEstadisticas(0)).Message);
        Assert.AreEqual("El indicador seleccionado no es válido.",
            Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerEvolucion(1, (TipoIndicadorFisico)99)).Message);
        Assert.AreEqual("La fecha inicial no puede ser posterior a la fecha final.",
            Assert.ThrowsExactly<ArgumentException>(
                () => controlador.ObtenerEvolucion(1, TipoIndicadorFisico.Peso, DateTime.Today, DateTime.Today.AddDays(-1))).Message);
    }

    [TestMethod]
    [DataRow(TipoIndicadorFisico.Peso, "Peso")]
    [DataRow(TipoIndicadorFisico.Estatura, "Estatura")]
    [DataRow(TipoIndicadorFisico.Imc, "IMC")]
    [DataRow(TipoIndicadorFisico.Cintura, "Cintura")]
    [DataRow(TipoIndicadorFisico.Pecho, "Pecho")]
    [DataRow(TipoIndicadorFisico.Cadera, "Cadera")]
    [DataRow(TipoIndicadorFisico.Brazo, "Brazo")]
    [DataRow(TipoIndicadorFisico.Muslo, "Muslo")]
    [DataRow(TipoIndicadorFisico.PorcentajeGrasa, "Grasa corporal")]
    public void NombreIndicador_DevuelveElNombreParaMostrar(TipoIndicadorFisico tipo, string nombre)
    {
        // Act y Assert
        Assert.AreEqual(nombre, EstadisticasProgresoController.NombreIndicador(tipo));
    }

    [TestMethod]
    public void NombreIndicador_IndicadorInvalido_LanzaExcepcion()
    {
        // Act y Assert
        Assert.ThrowsExactly<ArgumentException>(() => EstadisticasProgresoController.NombreIndicador((TipoIndicadorFisico)99));
    }

    [TestMethod]
    public void DatosRecuperadosDelRespaldo_ReflejaElEstadoDeLasMediciones()
    {
        // Arrange: el respaldo conserva una versión anterior de las mediciones.
        new MedicionRepository(Carpeta).GuardarMediciones([Medicion(1, 1, 30, 80m, 170m, null, null)]);
        GuardarMedicionesDeProgreso();
        File.WriteAllText(Path.Combine(Carpeta, "mediciones_fisicas.json"), "[ dañado");

        // Act
        var controlador = CrearControlador();

        // Assert: las estadísticas siguen disponibles con los datos del respaldo.
        Assert.IsTrue(controlador.DatosRecuperadosDelRespaldo);
        Assert.AreEqual(1, controlador.ObtenerEstadisticas(1).CantidadMediciones);
        Assert.IsFalse(CrearControladorEnOtraCarpeta().DatosRecuperadosDelRespaldo);
    }

    private EstadisticasProgresoController CrearControladorEnOtraCarpeta() =>
        new(new MedicionController(new MedicionRepository(Subcarpeta("otra")), DatosFicticios.BusquedaDeUsuarios(usuarios)));
}
