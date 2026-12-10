using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Tests.Infraestructura;
using Moq;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="RegistroPesoEntrenamientoController"/>: registro de cargas, validación del contexto
/// (usuario, asignación, rutina y ejercicio), fechas y vigencia de la asignación, límites de los valores,
/// conservación del historial, filtros, evolución, persistencia, respaldos y errores.
/// </summary>
[TestClass]
public sealed class RegistroPesoEntrenamientoControllerTests : PruebaConDatosTemporales
{
    private UsuarioController usuarios = null!;
    private RutinaController rutinas = null!;
    private AsignacionRutinaController asignaciones = null!;

    private string ArchivoRegistros => Path.Combine(Carpeta, "pesos_entrenamiento.json");

    // Rutina 1 con los ejercicios A (id 1) y B (id 2) y rutina 2 eliminada.
    // Asignaciones: 1 del usuario 1 y 2 del usuario 2 (rutina 1, del día -30 al +30),
    // 3 del usuario 1 con la rutina eliminada (días -60 a -40) y 4 del usuario 1 con una rutina inexistente.
    [TestInitialize]
    public void PrepararContexto()
    {
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1));
        usuarios = DatosFicticios.UsuariosRegistrados(Carpeta);
        DatosFicticios.GuardarAsignaciones(Carpeta,
            Asignacion(1, 1, 1, -30, 30),
            Asignacion(2, 2, 1, -30, 30),
            Asignacion(3, 1, 2, -60, -40),
            Asignacion(4, 1, 99, -30, 30));
        CrearDependencias();
        DatosFicticios.CrearRutina(rutinas, ejercicios:
            [DatosFicticios.Ejercicio(orden: 1, nombre: "A"), DatosFicticios.Ejercicio(orden: 2, nombre: "B")]);
        DatosFicticios.CrearRutina(rutinas, nombre: "Rutina Retirada");
        rutinas.EliminarRutina(2, 1);
    }

    private static AsignacionRutina Asignacion(int id, int idUsuario, int idRutina, int inicio, int fin) =>
        DatosFicticios.Asignacion(id, idRutina, DateTime.Today.AddDays(inicio), DateTime.Today.AddDays(fin), 3, idUsuario);

    private void CrearDependencias()
    {
        var entrenadores = new EntrenadorController(new EntrenadorRepository(Carpeta), Mock.Of<ICuentasRegistradas>());
        rutinas = new RutinaController(new RutinaRepository(Carpeta), entrenadores);
        asignaciones = new AsignacionRutinaController(
            new AsignacionRutinaRepository(Carpeta), DatosFicticios.BusquedaDeUsuarios(usuarios), entrenadores, rutinas);
        rutinas.ConfigurarAsignaciones(asignaciones);
    }

    private RegistroPesoEntrenamientoController CrearControlador()
    {
        CrearDependencias();
        return new RegistroPesoEntrenamientoController(
            new RegistroPesoEntrenamientoRepository(Carpeta), DatosFicticios.BusquedaDeUsuarios(usuarios), rutinas, asignaciones);
    }

    // Entrenamiento de las 18:00 del día indicado (relativo a hoy).
    private static DatosPesoEntrenamiento Datos(
        int idAsignacion = 1, int idEjercicio = 1, int dia = -1, decimal pesoKg = 40m, int series = 3, int repeticiones = 10) =>
        new(idAsignacion, idEjercicio, DateTime.Today.AddDays(dia).AddHours(18), pesoKg, series, repeticiones);

    // ===================== Constructor y carga =====================

    [TestMethod]
    public void Constructor_DependenciasNulas_LanzaArgumentNullException()
    {
        // Arrange
        CrearDependencias();
        var repositorio = new RegistroPesoEntrenamientoRepository(Carpeta);
        Func<int, Usuario?> buscar = DatosFicticios.BusquedaDeUsuarios(usuarios);

        // Act
        string?[] parametros =
        [
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new RegistroPesoEntrenamientoController(null!, buscar, rutinas, asignaciones)).ParamName,
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new RegistroPesoEntrenamientoController(repositorio, null!, rutinas, asignaciones)).ParamName,
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new RegistroPesoEntrenamientoController(repositorio, buscar, null!, asignaciones)).ParamName,
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new RegistroPesoEntrenamientoController(repositorio, buscar, rutinas, null!)).ParamName
        ];

        // Assert
        CollectionAssert.AreEqual(
            new[] { "repositorio", "buscarUsuario", "rutinaController", "asignacionController" }, parametros);
    }

    [TestMethod]
    public void Constructor_IdentificadoresRepetidos_LanzaInvalidOperationException()
    {
        // Arrange
        var registro = new RegistroPesoEntrenamiento(1, 1, 1, 1, 1, "A", DateTime.Today.AddDays(-1), DateTime.Today, 40m, 3, 10);
        new RegistroPesoEntrenamientoRepository(Carpeta).GuardarRegistros([registro, registro]);

        // Act
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => CrearControlador());

        // Assert
        Assert.AreEqual("El archivo de cargas de entrenamiento contiene identificadores repetidos.", error.Message);
    }

    // ===================== Registro =====================

    [TestMethod]
    public void RegistrarPesoEntrenamiento_DatosValidos_CopiaElContextoDeLaRutinaYLoGuarda()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        RegistroPesoEntrenamiento registro = controlador.RegistrarPesoEntrenamiento(1, Datos(idEjercicio: 2, pesoKg: 42.5m));

        // Assert
        Assert.AreEqual(1, registro.Id);
        Assert.AreEqual(1, registro.IdRutina);
        Assert.AreEqual(2, registro.IdEjercicioRutina);
        Assert.AreEqual("B", registro.NombreEjercicio);
        Assert.AreEqual(42.5m, registro.PesoKg);
        Assert.IsTrue(registro.FechaRegistro >= registro.FechaEntrenamiento);
        Assert.AreEqual("B", CrearControlador().ObtenerRegistro(1, 1).NombreEjercicio);
    }

    [TestMethod]
    [DataRow(null, "Debe seleccionar un usuario.")]
    [DataRow(0, "El usuario seleccionado no es válido.")]
    [DataRow(99, "El usuario seleccionado no existe.")]
    public void RegistrarPesoEntrenamiento_UsuarioInvalido_LanzaExcepcion(int? idUsuario, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.RegistrarPesoEntrenamiento(idUsuario, Datos()));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.IsFalse(File.Exists(ArchivoRegistros));
    }

    [TestMethod]
    public void RegistrarPesoEntrenamiento_DatosNulos_LanzaArgumentNullException()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act y Assert
        Assert.ThrowsExactly<ArgumentNullException>(() => controlador.RegistrarPesoEntrenamiento(1, null!));
    }

    [TestMethod]
    [DataRow(0, 1, -1, "La asignación seleccionada no es válida.")]
    [DataRow(2, 1, -1, "La asignación seleccionada no existe.")]
    [DataRow(99, 1, -1, "La asignación seleccionada no existe.")]
    [DataRow(4, 1, -1, "La rutina de la asignación no está disponible.")]
    [DataRow(3, 1, -50, "La rutina de la asignación fue eliminada y no admite nuevos registros.")]
    [DataRow(1, 0, -1, "El ejercicio seleccionado no es válido.")]
    [DataRow(1, 9, -1, "El ejercicio seleccionado no pertenece a la rutina asignada.")]
    public void RegistrarPesoEntrenamiento_ContextoNoValido_LanzaExcepcion(int idAsignacion, int idEjercicio, int dia, string mensaje)
    {
        // Arrange: la asignación 2 pertenece a otro usuario y se trata como inexistente.
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => controlador.RegistrarPesoEntrenamiento(1, Datos(idAsignacion, idEjercicio, dia)));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.IsFalse(controlador.HayRegistros());
    }

    [TestMethod]
    [DataRow(-31, false)]
    [DataRow(-30, true)]
    [DataRow(0, true)]
    public void RegistrarPesoEntrenamiento_FechaDelEntrenamiento_DebeEstarDentroDeLaAsignacion(int dia, bool valida)
    {
        // Arrange: el día 0 se registra a la medianoche para no quedar en el futuro.
        var controlador = CrearControlador();
        DatosPesoEntrenamiento datos = Datos(dia: dia) with { FechaEntrenamiento = DateTime.Today.AddDays(dia) };

        // Act
        Exception? error = null;
        try
        {
            controlador.RegistrarPesoEntrenamiento(1, datos);
        }
        catch (ArgumentException ex)
        {
            error = ex;
        }

        // Assert
        Assert.AreEqual(valida, error == null);
        if (!valida)
            Assert.AreEqual(
                "La fecha del entrenamiento debe estar dentro del período de la asignación " +
                $"({DateTime.Today.AddDays(-30):dd'/'MM'/'yyyy} al {DateTime.Today.AddDays(30):dd'/'MM'/'yyyy}).",
                error!.Message);
    }

    [TestMethod]
    public void RegistrarPesoEntrenamiento_FechaFuturaOAnteriorAlNacimiento_LanzaExcepcion()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var futura = Assert.ThrowsExactly<ArgumentException>(() => controlador.RegistrarPesoEntrenamiento(
            1, Datos() with { FechaEntrenamiento = DateTime.Now.AddHours(1) }));
        var antesDeNacer = Assert.ThrowsExactly<ArgumentException>(() => controlador.RegistrarPesoEntrenamiento(
            1, Datos() with { FechaEntrenamiento = DatosFicticios.Nacimiento.AddDays(-1) }));

        // Assert
        Assert.AreEqual("La fecha del entrenamiento no puede ser futura.", futura.Message);
        Assert.AreEqual("La fecha del entrenamiento no puede ser anterior a la fecha de nacimiento del usuario.", antesDeNacer.Message);
    }

    [TestMethod]
    [DataRow(-1.0, 3, 10, "El peso debe estar entre 0 y 1000 kg.")]
    [DataRow(1000.01, 3, 10, "El peso debe estar entre 0 y 1000 kg.")]
    [DataRow(40.555, 3, 10, "El peso admite como máximo 2 decimales.")]
    [DataRow(40.0, 0, 10, "Las series deben estar entre 1 y 50.")]
    [DataRow(40.0, 51, 10, "Las series deben estar entre 1 y 50.")]
    [DataRow(40.0, 3, 0, "Las repeticiones deben estar entre 1 y 500.")]
    [DataRow(40.0, 3, 501, "Las repeticiones deben estar entre 1 y 500.")]
    public void RegistrarPesoEntrenamiento_ValoresFueraDeRango_LanzaExcepcion(double peso, int series, int repeticiones, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.RegistrarPesoEntrenamiento(
            1, Datos(pesoKg: (decimal)peso, series: series, repeticiones: repeticiones)));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
    }

    [TestMethod]
    public void RegistrarPesoEntrenamiento_ValoresLimiteYRegistrosIdenticos_SeAceptan()
    {
        // Arrange: peso cero (peso corporal), máximos permitidos y el mismo grupo de series dos veces.
        var controlador = CrearControlador();
        DatosPesoEntrenamiento maximos = Datos(pesoKg: 1000m, series: 50, repeticiones: 500);

        // Act
        RegistroPesoEntrenamiento sinPeso = controlador.RegistrarPesoEntrenamiento(1, Datos(pesoKg: 0m, series: 1, repeticiones: 1));
        RegistroPesoEntrenamiento primero = controlador.RegistrarPesoEntrenamiento(1, maximos);
        RegistroPesoEntrenamiento repetido = controlador.RegistrarPesoEntrenamiento(1, maximos);

        // Assert
        Assert.AreEqual(0m, sinPeso.PesoKg);
        Assert.AreEqual(2, primero.Id);
        Assert.AreEqual(3, repetido.Id);
    }

    [TestMethod]
    public void RegistrarPesoEntrenamiento_RutinaModificadaDespues_ConservaElNombreRegistrado()
    {
        // Arrange
        var controlador = CrearControlador();
        controlador.RegistrarPesoEntrenamiento(1, Datos());

        // Act: el ejercicio 1 cambia de nombre en la rutina.
        DatosFicticios.ModificarRutina(rutinas, 1,
            [DatosFicticios.Ejercicio(orden: 1, nombre: "A renombrado", id: 1), DatosFicticios.Ejercicio(orden: 2, nombre: "B", id: 2)]);

        // Assert
        Assert.AreEqual("A", CrearControlador().ObtenerRegistro(1, 1).NombreEjercicio);
    }

    [TestMethod]
    [DataRow("rutinas.json", "Las rutinas se recuperaron desde una copia de respaldo")]
    [DataRow("asignaciones_rutinas.json", "Las asignaciones de rutinas se recuperaron desde una copia de respaldo")]
    public void RegistrarPesoEntrenamiento_DatosDeReferenciaDeRespaldo_NoPermiteRegistrar(string archivo, string mensaje)
    {
        // Arrange: ambos archivos ya tienen respaldo; se daña el principal indicado.
        DatosFicticios.GuardarAsignaciones(Carpeta,
            Asignacion(1, 1, 1, -30, 30), Asignacion(2, 2, 1, -30, 30), Asignacion(3, 1, 2, -60, -40));
        File.WriteAllText(Path.Combine(Carpeta, archivo), "[ dañado");
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => controlador.RegistrarPesoEntrenamiento(1, Datos()));

        // Assert
        StringAssert.StartsWith(error.Message, mensaje);
        Assert.IsFalse(File.Exists(ArchivoRegistros));
    }

    [TestMethod]
    public void RegistrarPesoEntrenamiento_FallaElGuardado_NoQuedaEnMemoriaNiConsumeElId()
    {
        // Arrange
        var controlador = CrearControlador();
        controlador.RegistrarPesoEntrenamiento(1, Datos());
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoRegistros, () => error = Assert.Throws<Exception>(
            () => controlador.RegistrarPesoEntrenamiento(1, Datos(dia: -2))));

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.AreEqual(1, controlador.ObtenerRegistros(1).Count);
        Assert.AreEqual(2, controlador.RegistrarPesoEntrenamiento(1, Datos(dia: -2)).Id);
    }

    // ===================== Consultas y evolución =====================

    // Registros: 1 (ejercicio 1, día -10), 2 (ejercicio 1, día -5), 3 (ejercicio 2, día -3),
    // 4 (ejercicio 1, día -1) del usuario 1 y 5 (día -2) del usuario 2.
    private RegistroPesoEntrenamientoController CrearControladorConRegistros()
    {
        var controlador = CrearControlador();
        controlador.RegistrarPesoEntrenamiento(1, Datos(idEjercicio: 1, dia: -10, pesoKg: 30m));
        controlador.RegistrarPesoEntrenamiento(1, Datos(idEjercicio: 1, dia: -5, pesoKg: 35m));
        controlador.RegistrarPesoEntrenamiento(1, Datos(idEjercicio: 2, dia: -3, pesoKg: 20m));
        controlador.RegistrarPesoEntrenamiento(1, Datos(idEjercicio: 1, dia: -1, pesoKg: 37.5m));
        controlador.RegistrarPesoEntrenamiento(2, Datos(idAsignacion: 2, dia: -2));
        return controlador;
    }

    [TestMethod]
    [DataRow(null, null, null, null, null, "4|5|3|2|1")]
    [DataRow(1, null, null, null, null, "4|3|2|1")]
    [DataRow(1, 1, 1, null, null, "4|2|1")]
    [DataRow(1, 1, 2, null, null, "3")]
    [DataRow(1, null, null, 5, 3, "3|2")]
    [DataRow(2, 2, null, null, null, "")]
    public void ObtenerRegistros_CombinaFiltrosYOrdenaDelMasReciente(
        int? idUsuario, int? idRutina, int? idEjercicio, int? desdeDiasAtras, int? hastaDiasAtras, string esperados)
    {
        // Arrange
        var controlador = CrearControladorConRegistros();

        // Act
        List<RegistroPesoEntrenamiento> registros = controlador.ObtenerRegistros(
            idUsuario, idRutina, idEjercicio,
            desdeDiasAtras == null ? null : DateTime.Today.AddDays(-desdeDiasAtras.Value),
            hastaDiasAtras == null ? null : DateTime.Today.AddDays(-hastaDiasAtras.Value));

        // Assert
        Assert.AreEqual(esperados, string.Join('|', registros.Select(r => r.Id)));
    }

    [TestMethod]
    public void ObtenerEvolucion_DevuelveLasCargasDelEjercicioEnOrdenCronologico()
    {
        // Arrange
        var controlador = CrearControladorConRegistros();

        // Act
        List<RegistroPesoEntrenamiento> evolucion = controlador.ObtenerEvolucion(1, 1, 1);
        List<RegistroPesoEntrenamiento> periodo = controlador.ObtenerEvolucion(1, 1, 1, DateTime.Today.AddDays(-6));

        // Assert
        CollectionAssert.AreEqual(new[] { 30m, 35m, 37.5m }, evolucion.Select(r => r.PesoKg).ToArray());
        CollectionAssert.AreEqual(new[] { 2, 4 }, periodo.Select(r => r.Id).ToArray());
        Assert.AreEqual(4, controlador.ObtenerUltimoRegistro(1, 1, 1)?.Id);
        Assert.IsNull(controlador.ObtenerUltimoRegistro(2, 1, 2));
    }

    [TestMethod]
    [DataRow(1, 5, "El registro seleccionado no existe.")]
    [DataRow(1, 0, "El registro seleccionado no es válido.")]
    [DataRow(0, 1, "El usuario seleccionado no es válido.")]
    public void ObtenerRegistro_SoloDevuelveLosDelPropioUsuario(int idUsuario, int idRegistro, string mensaje)
    {
        // Arrange: el registro 5 es del usuario 2.
        var controlador = CrearControladorConRegistros();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerRegistro(idUsuario, idRegistro));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
    }

    [TestMethod]
    public void Consultas_FiltrosInvalidos_LanzanExcepcion()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act y Assert
        Assert.AreEqual("Debe seleccionar la rutina del ejercicio.",
            Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerRegistros(1, idEjercicioRutina: 1)).Message);
        Assert.AreEqual("La rutina seleccionada no es válida.",
            Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerRegistros(1, 0)).Message);
        Assert.AreEqual("El ejercicio seleccionado no es válido.",
            Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerRegistros(1, 1, 0)).Message);
        Assert.AreEqual("La fecha inicial no puede ser posterior a la fecha final.",
            Assert.ThrowsExactly<ArgumentException>(
                () => controlador.ObtenerRegistros(desde: DateTime.Today, hasta: DateTime.Today.AddDays(-1))).Message);
        Assert.ThrowsExactly<ArgumentException>(() => controlador.HayRegistros(0));
        Assert.IsFalse(controlador.HayRegistros(1));
    }
}
