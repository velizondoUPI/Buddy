using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Tests.Infraestructura;
using Moq;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="HistorialRutinasController"/>: historial de asignaciones, filtros por usuario,
/// fecha y estado, propiedad de las asignaciones, ejercicios, rutinas modificadas o eliminadas,
/// referencias inexistentes y respaldos.
/// </summary>
[TestClass]
public sealed class HistorialRutinasControllerTests : PruebaConDatosTemporales
{
    private AsignacionRutinaController asignaciones = null!;
    private RutinaController rutinas = null!;
    private EntrenadorController entrenadores = null!;

    // Asignaciones del usuario 1: la 1 finalizada (rutina modificada después), la 2 activa (rutina eliminada)
    // y la 3 programada (rutina y entrenador inexistentes). La 4 es del usuario 2.
    [TestInitialize]
    public void PrepararHistorial()
    {
        DatosFicticios.GuardarEntrenadores(Carpeta,
            DatosFicticios.EntrenadorFicticio(1), DatosFicticios.EntrenadorFicticio(2, nombre: "Ana"));
        CrearControladores();
        DatosFicticios.CrearRutina(rutinas, ejercicios:
            [DatosFicticios.Ejercicio(orden: 1, nombre: "A"), DatosFicticios.Ejercicio(orden: 2, nombre: "B")]);
        DatosFicticios.CrearRutina(rutinas, nombre: "Rutina Retirada");
        var sinAsignaciones = new Mock<IAsignacionesRutina>();
        sinAsignaciones.Setup(a => a.ObtenerAsignacionesPorRutina(2)).Returns([]);
        rutinas.ConfigurarAsignaciones(sinAsignaciones.Object);
        rutinas.EliminarRutina(2, 1);
        DatosFicticios.ModificarRutina(rutinas, 1, [DatosFicticios.Ejercicio(orden: 1, nombre: "A", id: 1)]);
        DatosFicticios.GuardarAsignaciones(Carpeta,
            Asignacion(1, 1, 1, 1, inicio: -60, fin: -30, creacion: -61),
            Asignacion(2, 1, 2, 2, inicio: -5, fin: 5, creacion: -6),
            Asignacion(3, 1, 99, 99, inicio: 5, fin: 20, creacion: -1),
            Asignacion(4, 2, 1, 1, inicio: -5, fin: 5, creacion: -3));
    }

    private void CrearControladores()
    {
        entrenadores = new EntrenadorController(new EntrenadorRepository(Carpeta), Mock.Of<ICuentasRegistradas>());
        rutinas = new RutinaController(new RutinaRepository(Carpeta), entrenadores);
        asignaciones = new AsignacionRutinaController(
            new AsignacionRutinaRepository(Carpeta), _ => null, entrenadores, rutinas);
    }

    private HistorialRutinasController CrearControlador()
    {
        CrearControladores();
        return new HistorialRutinasController(asignaciones, rutinas, entrenadores);
    }

    private static AsignacionRutina Asignacion(
        int id, int idUsuario, int idEntrenador, int idRutina, int inicio, int fin, int creacion) =>
        new(id, idUsuario, idEntrenador, idRutina, DateTime.Today.AddDays(inicio), DateTime.Today.AddDays(fin), 2,
            null, DateTime.Today.AddDays(creacion).AddHours(9));

    // ===================== Constructor =====================

    [TestMethod]
    public void Constructor_DependenciasNulas_LanzaArgumentNullException()
    {
        // Arrange
        CrearControladores();

        // Act y Assert
        Assert.AreEqual("asignaciones", Assert.ThrowsExactly<ArgumentNullException>(
            () => new HistorialRutinasController(null!, rutinas, entrenadores)).ParamName);
        Assert.AreEqual("rutinas", Assert.ThrowsExactly<ArgumentNullException>(
            () => new HistorialRutinasController(asignaciones, null!, entrenadores)).ParamName);
        Assert.AreEqual("entrenadores", Assert.ThrowsExactly<ArgumentNullException>(
            () => new HistorialRutinasController(asignaciones, rutinas, null!)).ParamName);
    }

    // ===================== Historial =====================

    [TestMethod]
    [DataRow(null, null, null, null, "3|4|2|1")]
    [DataRow(1, null, null, null, "3|2|1")]
    [DataRow(2, null, null, null, "4")]
    [DataRow(1, null, null, (int)EstadoAsignacion.Finalizada, "1")]
    [DataRow(1, null, null, (int)EstadoAsignacion.Activa, "2")]
    [DataRow(1, null, null, (int)EstadoAsignacion.Programada, "3")]
    [DataRow(1, 6, null, null, "3|2")]
    [DataRow(1, null, 6, null, "2|1")]
    [DataRow(null, 6, 1, (int)EstadoAsignacion.Activa, "4|2")]
    public void ObtenerHistorial_CombinaFiltrosYOrdenaPorFechaDeAsignacion(
        int? idUsuario, int? desdeDiasAtras, int? hastaDiasAtras, int? estado, string esperadas)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        List<EntradaHistorialRutina> historial = controlador.ObtenerHistorial(
            idUsuario,
            desdeDiasAtras == null ? null : DateTime.Today.AddDays(-desdeDiasAtras.Value),
            hastaDiasAtras == null ? null : DateTime.Today.AddDays(-hastaDiasAtras.Value),
            (EstadoAsignacion?)estado);

        // Assert
        Assert.AreEqual(esperadas, string.Join('|', historial.Select(e => e.IdAsignacion)));
    }

    [TestMethod]
    public void ObtenerHistorial_RutinaModificadaDespuesDeAsignar_LoIndicaYMuestraLaVersionActual()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        EntradaHistorialRutina entrada = controlador.ObtenerEntrada(1, 1);

        // Assert
        Assert.AreEqual("Rutina Modificada", entrada.NombreRutina);
        Assert.AreEqual(EstadoRutina.Activa, entrada.EstadoRutina);
        Assert.IsTrue(entrada.RutinaModificadaDespuesDeAsignar);
        Assert.AreEqual(EstadoAsignacion.Finalizada, entrada.Estado);
        Assert.AreEqual("Entrenador Ficticio", entrada.NombreEntrenador);
        Assert.AreEqual(2, entrada.FrecuenciaSemanal);
    }

    [TestMethod]
    public void ObtenerHistorial_RutinaEliminada_SeConservaEnElHistorial()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        EntradaHistorialRutina entrada = controlador.ObtenerEntrada(1, 2);

        // Assert: eliminar la rutina no cuenta como modificación.
        Assert.AreEqual("Rutina Retirada", entrada.NombreRutina);
        Assert.AreEqual(EstadoRutina.Eliminada, entrada.EstadoRutina);
        Assert.IsFalse(entrada.RutinaModificadaDespuesDeAsignar);
        Assert.AreEqual("Ana Ficticio", entrada.NombreEntrenador);
        Assert.AreEqual(EstadoAsignacion.Activa, entrada.Estado);
    }

    [TestMethod]
    public void ObtenerHistorial_ReferenciasInexistentes_NoOcultanLaAsignacion()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        EntradaHistorialRutina entrada = controlador.ObtenerEntrada(1, 3);

        // Assert
        Assert.AreEqual(99, entrada.IdRutina);
        Assert.IsNull(entrada.NombreRutina);
        Assert.IsNull(entrada.EstadoRutina);
        Assert.IsNull(entrada.NombreEntrenador);
        Assert.IsFalse(entrada.RutinaModificadaDespuesDeAsignar);
        Assert.AreEqual(EstadoAsignacion.Programada, entrada.Estado);
        Assert.AreEqual(0, controlador.ObtenerEjercicios(1, 3).Count);
    }

    [TestMethod]
    public void ObtenerEjercicios_DevuelveLosEjerciciosActualesDeLaRutina()
    {
        // Arrange: la modificación dejó solo el ejercicio A.
        var controlador = CrearControlador();

        // Act
        IReadOnlyList<EjercicioRutina> ejercicios = controlador.ObtenerEjercicios(1, 1);

        // Assert
        Assert.AreEqual("A", ejercicios.Single().Nombre);
    }

    [TestMethod]
    [DataRow(2, 1, "La asignación seleccionada no existe.")]
    [DataRow(1, 4, "La asignación seleccionada no existe.")]
    [DataRow(1, 99, "La asignación seleccionada no existe.")]
    [DataRow(1, 0, "La asignación seleccionada no es válida.")]
    [DataRow(0, 1, "El usuario seleccionado no es válido.")]
    public void ConsultasIndividuales_AsignacionAjenaOInvalida_LanzaExcepcion(int idUsuario, int idAsignacion, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var entrada = Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerEntrada(idUsuario, idAsignacion));
        var ejercicios = Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerEjercicios(idUsuario, idAsignacion));

        // Assert
        Assert.AreEqual(mensaje, entrada.Message);
        Assert.AreEqual(mensaje, ejercicios.Message);
    }

    [TestMethod]
    public void Consultas_FiltrosInvalidos_LanzanExcepcion()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act y Assert
        Assert.AreEqual("El usuario seleccionado no es válido.",
            Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerHistorial(0)).Message);
        Assert.AreEqual("El estado seleccionado no es válido.",
            Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerHistorial(estado: (EstadoAsignacion)9)).Message);
        Assert.AreEqual("La fecha inicial no puede ser posterior a la fecha final.",
            Assert.ThrowsExactly<ArgumentException>(
                () => controlador.ObtenerHistorial(desde: DateTime.Today, hasta: DateTime.Today.AddDays(-1))).Message);
        Assert.ThrowsExactly<ArgumentException>(() => controlador.HayAsignaciones(-1));
    }

    [TestMethod]
    public void HayAsignaciones_DistingueGeneralYPorUsuario()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act y Assert
        Assert.IsTrue(controlador.HayAsignaciones());
        Assert.IsTrue(controlador.HayAsignaciones(2));
        Assert.IsFalse(controlador.HayAsignaciones(3));
    }

    [TestMethod]
    public void DatosRecuperadosDelRespaldo_ReflejaCualquierDependenciaRecuperada()
    {
        // Arrange: se reescriben las asignaciones para crear un respaldo y se daña el archivo principal.
        bool antes = CrearControlador().DatosRecuperadosDelRespaldo;
        DatosFicticios.GuardarAsignaciones(Carpeta, Asignacion(1, 1, 1, 1, inicio: -60, fin: -30, creacion: -61));
        File.WriteAllText(Path.Combine(Carpeta, "asignaciones_rutinas.json"), "[ dañado");

        // Act
        var controlador = CrearControlador();

        // Assert: el historial sigue disponible con los datos del respaldo.
        Assert.IsFalse(antes);
        Assert.IsTrue(controlador.DatosRecuperadosDelRespaldo);
        Assert.AreEqual(4, controlador.ObtenerHistorial().Count);
    }
}
