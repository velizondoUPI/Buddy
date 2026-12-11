using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Tests.Infraestructura;
using Moq;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="RutinaController"/>: creación, modificación, eliminación lógica, búsqueda,
/// validaciones de datos y ejercicios, permisos del entrenador, consulta de asignaciones (con Moq),
/// persistencia y manejo de errores.
/// </summary>
[TestClass]
public sealed class RutinaControllerTests : PruebaConDatosTemporales
{
    // Entrenadores preparados en cada prueba.
    private const int Personal = 1;
    private const int Instructor = 2;
    private const int PersonalInactivo = 3;
    private const int OtroPersonal = 4;

    private Mock<IAsignacionesRutina> asignaciones = null!;

    private string ArchivoRutinas => Path.Combine(Carpeta, "rutinas.json");

    [TestInitialize]
    public void PrepararEntrenadores()
    {
        DatosFicticios.GuardarEntrenadores(
            Carpeta,
            DatosFicticios.EntrenadorFicticio(Personal),
            DatosFicticios.EntrenadorFicticio(Instructor, TipoEntrenador.InstructorClasesGrupales),
            DatosFicticios.EntrenadorFicticio(PersonalInactivo, estado: EstadoCuenta.Inactivo),
            DatosFicticios.EntrenadorFicticio(OtroPersonal));
        asignaciones = new Mock<IAsignacionesRutina>();
    }

    private RutinaController CrearControlador(bool configurarAsignaciones = true)
    {
        var entrenadores = new EntrenadorController(
            new EntrenadorRepository(Carpeta), Mock.Of<ICuentasRegistradas>());
        var controlador = new RutinaController(new RutinaRepository(Carpeta), entrenadores);

        if (configurarAsignaciones)
            controlador.ConfigurarAsignaciones(asignaciones.Object);

        return controlador;
    }

    private void ConAsignaciones(params AsignacionRutina[] deLaRutina) =>
        asignaciones.Setup(a => a.ObtenerAsignacionesPorRutina(1)).Returns(deLaRutina.ToList());

    private static AsignacionRutina Vigente(int id, int diasHastaElFin = 10) =>
        DatosFicticios.Asignacion(id, 1, DateTime.Today, DateTime.Today.AddDays(diasHastaElFin));

    private static AsignacionRutina Finalizada(int id) =>
        DatosFicticios.Asignacion(id, 1, DatosFicticios.Fecha(2025, 1, 1), DatosFicticios.Fecha(2025, 1, 31));

    // ===================== Constructor =====================

    [TestMethod]
    public void Constructor_DependenciasNulas_LanzaArgumentNullException()
    {
        // Arrange
        var entrenadores = new EntrenadorController(new EntrenadorRepository(Carpeta), Mock.Of<ICuentasRegistradas>());

        // Act
        var sinRepositorio = Assert.ThrowsExactly<ArgumentNullException>(
            () => new RutinaController(null!, entrenadores));
        var sinEntrenadores = Assert.ThrowsExactly<ArgumentNullException>(
            () => new RutinaController(new RutinaRepository(Carpeta), null!));

        // Assert
        Assert.AreEqual("repositorio", sinRepositorio.ParamName);
        Assert.AreEqual("entrenadorController", sinEntrenadores.ParamName);
    }

    // ===================== Creación =====================

    [TestMethod]
    public void CrearRutina_DatosValidos_OrdenaDiasYEjerciciosYNumeraLosEjercicios()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        Rutina rutina = DatosFicticios.CrearRutina(
            controlador,
            nombre: "  Rutina Completa  ",
            dias: [DiaSemana.Miercoles, DiaSemana.Lunes, DiaSemana.Lunes],
            ejercicios:
            [
                DatosFicticios.Ejercicio(DiaSemana.Miercoles, 1, "C"),
                DatosFicticios.Ejercicio(DiaSemana.Lunes, 2, "B"),
                DatosFicticios.Ejercicio(DiaSemana.Lunes, 1, "A")
            ]);

        // Assert
        Assert.AreEqual(1, rutina.Id);
        Assert.AreEqual("Rutina Completa", rutina.Nombre);
        CollectionAssert.AreEqual(new[] { DiaSemana.Lunes, DiaSemana.Miercoles }, rutina.DiasEntrenamiento.ToArray());
        CollectionAssert.AreEqual(new[] { "A", "B", "C" }, rutina.Ejercicios.Select(e => e.Nombre).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, rutina.Ejercicios.Select(e => e.Id).ToArray());
        Assert.AreEqual(4, rutina.SiguienteIdEjercicio);
        Assert.AreEqual(Personal, rutina.IdEntrenadorCreador);
        Assert.AreEqual(EstadoRutina.Activa, rutina.Estado);
        Assert.IsNull(rutina.FechaModificacion);
    }

    [TestMethod]
    public void CrearRutina_Reinicio_ConservaLasRutinasYContinuaLaNumeracion()
    {
        // Arrange
        DatosFicticios.CrearRutina(CrearControlador(), nombre: "Primera");

        // Act
        var reiniciado = CrearControlador();
        Rutina segunda = DatosFicticios.CrearRutina(reiniciado, nombre: "Segunda");

        // Assert
        Assert.AreEqual(2, segunda.Id);
        Assert.AreEqual("Primera", reiniciado.ObtenerRutinaPorId(1)?.Nombre);
        Assert.IsNull(reiniciado.ObtenerRutinaPorId(99));
    }

    [TestMethod]
    [DataRow(null, "Debe seleccionar el entrenador creador.")]
    [DataRow(99, "El entrenador creador seleccionado no existe.")]
    [DataRow(Instructor, "Solo un entrenador personal puede crear rutinas de ejercicio.")]
    [DataRow(PersonalInactivo, "El entrenador creador no tiene la cuenta activa.")]
    public void CrearRutina_EntrenadorNoHabilitado_LanzaExcepcion(int? idEntrenador, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.CrearRutina(controlador, idEntrenador));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.IsFalse(File.Exists(ArchivoRutinas));
    }

    [TestMethod]
    [DataRow("nombre", "Debe ingresar el nombre de la rutina.")]
    [DataRow("nombreLargo", "El nombre de la rutina no puede superar 100 caracteres.")]
    [DataRow("objetivo", "Debe seleccionar el objetivo de la rutina.")]
    [DataRow("dificultad", "Debe seleccionar el nivel de dificultad.")]
    [DataRow("descripcion", "Debe ingresar la descripción de la rutina.")]
    [DataRow("descripcionLarga", "La descripción de la rutina no puede superar 1000 caracteres.")]
    [DataRow("duracion", "La duración estimada debe ser un número entero de minutos mayor que cero.")]
    [DataRow("sinDias", "Debe seleccionar al menos un día de entrenamiento.")]
    [DataRow("diaInvalido", "Los días de entrenamiento seleccionados no son válidos.")]
    [DataRow("sinEjercicios", "La rutina debe contener al menos un ejercicio.")]
    public void CrearRutina_DatoGeneralInvalido_LanzaExcepcion(string campo, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.CrearRutina(
            controlador,
            nombre: campo switch { "nombre" => "  ", "nombreLargo" => new string('a', 101), _ => "Rutina" },
            objetivo: campo == "objetivo" ? null : ObjetivoRutina.PerdidaGrasa,
            dificultad: campo == "dificultad" ? null : NivelDificultad.Avanzado,
            descripcion: campo switch { "descripcion" => "", "descripcionLarga" => new string('d', 1001), _ => "Válida" },
            duracionMinutos: campo == "duracion" ? 0 : 30,
            dias: campo switch { "sinDias" => [], "diaInvalido" => [(DiaSemana)0], _ => null },
            ejercicios: campo == "sinEjercicios" ? [] : null));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.AreEqual(0, controlador.ObtenerRutinas().Count);
    }

    [TestMethod]
    [DataRow("nombre", "Ejercicio 2: debe ingresar el nombre del ejercicio.")]
    [DataRow("nombreLargo", "el nombre no puede superar 100 caracteres.")]
    [DataRow("descripcion", "debe ingresar la descripción o indicación básica de ejecución.")]
    [DataRow("descripcionLarga", "la descripción no puede superar 500 caracteres.")]
    [DataRow("sinDia", "debe seleccionar el día de entrenamiento del ejercicio.")]
    [DataRow("diaNoSeleccionado", "el día martes no está seleccionado como día de entrenamiento.")]
    [DataRow("orden", "el orden de ejecución debe ser un número entero mayor que cero.")]
    [DataRow("series", "las series deben ser un número entero mayor que cero.")]
    [DataRow("repeticiones", "las repeticiones deben ser un número entero mayor que cero.")]
    [DataRow("descanso", "el tiempo de descanso no puede ser negativo.")]
    [DataRow("peso", "el peso recomendado no puede ser negativo.")]
    [DataRow("indicaciones", "las indicaciones no pueden superar 500 caracteres.")]
    public void CrearRutina_EjercicioInvalido_IndicaElEjercicioConError(string campo, string mensaje)
    {
        // Arrange: el primer ejercicio es válido y el segundo tiene el error.
        var controlador = CrearControlador();
        DatosEjercicio invalido = DatosFicticios.Ejercicio(
            dia: campo switch { "sinDia" => null, "diaNoSeleccionado" => DiaSemana.Martes, _ => DiaSemana.Lunes },
            orden: campo == "orden" ? 0 : 2,
            nombre: campo switch { "nombre" => " ", "nombreLargo" => new string('n', 101), _ => "Plancha" },
            descripcion: campo switch { "descripcion" => " ", "descripcionLarga" => new string('d', 501), _ => "Abdomen firme." },
            series: campo == "series" ? 0 : 3,
            repeticiones: campo == "repeticiones" ? 0 : 10,
            descansoSegundos: campo == "descanso" ? -1 : 30,
            pesoKg: campo == "peso" ? -1m : null,
            indicaciones: campo == "indicaciones" ? new string('i', 501) : null);

        // Act
        var error = Assert.ThrowsExactly<ValidacionEjercicioException>(() => DatosFicticios.CrearRutina(
            controlador, ejercicios: [DatosFicticios.Ejercicio(), invalido]));

        // Assert
        Assert.AreEqual(1, error.IndiceEjercicio);
        StringAssert.StartsWith(error.Message, "Ejercicio 2");
        StringAssert.EndsWith(error.Message, mensaje);
    }

    [TestMethod]
    public void CrearRutina_OrdenRepetidoEnElMismoDia_IndicaElSegundoEjercicio()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ValidacionEjercicioException>(() => DatosFicticios.CrearRutina(
            controlador,
            ejercicios: [DatosFicticios.Ejercicio(orden: 1, nombre: "A"), DatosFicticios.Ejercicio(orden: 1, nombre: "B")]));

        // Assert
        Assert.AreEqual(1, error.IndiceEjercicio);
        Assert.AreEqual("Ejercicio 2 (B): ya existe otro ejercicio con el orden 1 en ese día.", error.Message);
    }

    [TestMethod]
    public void CrearRutina_MismoOrdenEnDiasDistintos_SePermite()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        Rutina rutina = DatosFicticios.CrearRutina(
            controlador,
            dias: [DiaSemana.Lunes, DiaSemana.Viernes],
            ejercicios: [DatosFicticios.Ejercicio(DiaSemana.Lunes, 1), DatosFicticios.Ejercicio(DiaSemana.Viernes, 1)]);

        // Assert
        Assert.AreEqual(2, rutina.Ejercicios.Count);
    }

    [TestMethod]
    public void CrearRutina_DiaSinEjercicios_LanzaExcepcion()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.CrearRutina(
            controlador, dias: [DiaSemana.Lunes, DiaSemana.Miercoles]));

        // Assert
        Assert.AreEqual(
            "El día miércoles no tiene ejercicios. Agregue al menos un ejercicio o desmárquelo.", error.Message);
    }

    [TestMethod]
    public void CrearRutina_EjercicioNuevoConIdentificador_LanzaExcepcion()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ValidacionEjercicioException>(() => DatosFicticios.CrearRutina(
            controlador, ejercicios: [DatosFicticios.Ejercicio(id: 5)]));

        // Assert
        Assert.AreEqual(0, error.IndiceEjercicio);
        StringAssert.EndsWith(error.Message, "un ejercicio nuevo no puede tener un identificador asignado.");
    }

    [TestMethod]
    public void CrearRutina_FallaElGuardado_NoQuedaEnMemoriaNiConsumeElId()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador);
        string huellaAntes = Huella(ArchivoRutinas);
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoRutinas, () => error = Assert.Throws<Exception>(
            () => DatosFicticios.CrearRutina(controlador, nombre: "No Guardada")));

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.AreEqual(1, controlador.ObtenerRutinas().Count);
        Assert.AreEqual(huellaAntes, Huella(ArchivoRutinas));
        Assert.AreEqual(2, DatosFicticios.CrearRutina(controlador).Id);
    }

    // ===================== Modificación =====================

    [TestMethod]
    public void ModificarRutina_DatosValidos_ConservaCreadorEIdentificadoresDeEjercicios()
    {
        // Arrange: ejercicios A (id 1) y B (id 2).
        var controlador = CrearControlador();
        Rutina original = DatosFicticios.CrearRutina(controlador, ejercicios:
            [DatosFicticios.Ejercicio(orden: 1, nombre: "A"), DatosFicticios.Ejercicio(orden: 2, nombre: "B")]);

        // Act: otro entrenador personal conserva A, quita B y agrega uno nuevo.
        Rutina modificada = DatosFicticios.ModificarRutina(controlador, 1,
            [DatosFicticios.Ejercicio(orden: 1, nombre: "A editado", id: 1), DatosFicticios.Ejercicio(orden: 2, nombre: "Nuevo")],
            idEntrenador: OtroPersonal);

        // Assert
        Assert.AreEqual("Rutina Modificada", modificada.Nombre);
        Assert.AreEqual(Personal, modificada.IdEntrenadorCreador);
        Assert.AreEqual(original.FechaCreacion, modificada.FechaCreacion);
        Assert.IsNotNull(modificada.FechaModificacion);
        CollectionAssert.AreEqual(new[] { 1, 3 }, modificada.Ejercicios.Select(e => e.Id).ToArray());
        Assert.AreEqual("A editado", modificada.Ejercicios[0].Nombre);
        Assert.AreEqual(4, modificada.SiguienteIdEjercicio);
        Assert.AreEqual("Rutina Modificada", CrearControlador().ObtenerRutinaPorId(1)!.Nombre);
    }

    [TestMethod]
    [DataRow(2, "el ejercicio con identificador 2 no pertenece a esta rutina.")]
    [DataRow(1, "el identificador 1 está repetido.")]
    public void ModificarRutina_IdentificadorDeEjercicioNoValido_LanzaExcepcion(int idSegundo, string mensaje)
    {
        // Arrange: la rutina queda solo con el ejercicio 1; el 2 se eliminó.
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador, ejercicios:
            [DatosFicticios.Ejercicio(orden: 1), DatosFicticios.Ejercicio(orden: 2)]);
        DatosFicticios.ModificarRutina(controlador, 1, [DatosFicticios.Ejercicio(orden: 1, id: 1)]);

        // Act
        var error = Assert.ThrowsExactly<ValidacionEjercicioException>(() => DatosFicticios.ModificarRutina(
            controlador, 1, [DatosFicticios.Ejercicio(orden: 1, id: 1), DatosFicticios.Ejercicio(orden: 2, id: idSegundo)]));

        // Assert
        Assert.AreEqual(1, error.IndiceEjercicio);
        StringAssert.EndsWith(error.Message, mensaje);
    }

    [TestMethod]
    [DataRow(null, "Debe seleccionar el entrenador responsable.")]
    [DataRow(99, "El entrenador responsable seleccionado no existe.")]
    [DataRow(Instructor, "Solo un entrenador personal puede modificar rutinas de ejercicio.")]
    [DataRow(PersonalInactivo, "El entrenador responsable no tiene la cuenta activa.")]
    public void ModificarRutina_ResponsableNoHabilitado_LanzaExcepcion(int? idEntrenador, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.ModificarRutina(
            controlador, 1, [DatosFicticios.Ejercicio(id: 1)], idEntrenador));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.AreEqual("Rutina Ficticia", controlador.ObtenerRutinaPorId(1)!.Nombre);
    }

    [TestMethod]
    public void ModificarRutina_RutinaInexistenteOEliminada_LanzaExcepcion()
    {
        // Arrange
        ConAsignaciones();
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador);
        controlador.EliminarRutina(1, Personal);

        // Act
        var inexistente = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.ModificarRutina(controlador, 99, [DatosFicticios.Ejercicio()]));
        var eliminada = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.ModificarRutina(controlador, 1, [DatosFicticios.Ejercicio(id: 1)]));

        // Assert
        Assert.AreEqual("La rutina seleccionada no existe.", inexistente.Message);
        Assert.AreEqual("No se puede modificar una rutina eliminada.", eliminada.Message);
    }

    [TestMethod]
    public void ModificarRutina_FallaElGuardado_ConservaLaVersionAnterior()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador);
        string huellaAntes = Huella(ArchivoRutinas);
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoRutinas, () => error = Assert.Throws<Exception>(
            () => DatosFicticios.ModificarRutina(controlador, 1, [DatosFicticios.Ejercicio(id: 1)])));

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.AreEqual("Rutina Ficticia", controlador.ObtenerRutinaPorId(1)!.Nombre);
        Assert.AreEqual(huellaAntes, Huella(ArchivoRutinas));
    }

    // ===================== Asignaciones (Moq) y eliminación =====================

    [TestMethod]
    public void ConfigurarAsignaciones_Nulo_LanzaArgumentNullException()
    {
        // Arrange
        var controlador = CrearControlador(configurarAsignaciones: false);

        // Act y Assert
        Assert.ThrowsExactly<ArgumentNullException>(() => controlador.ConfigurarAsignaciones(null!));
    }

    [TestMethod]
    public void EvaluarEliminacion_SinConsultaConfigurada_NoAsumeQueNoHayAsignaciones()
    {
        // Arrange
        var controlador = CrearControlador(configurarAsignaciones: false);
        DatosFicticios.CrearRutina(controlador);

        // Act
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => controlador.EvaluarEliminacion(1));

        // Assert
        StringAssert.Contains(error.Message, "no está configurada");
    }

    [TestMethod]
    public void EvaluarEliminacion_SinAsignaciones_PermiteEliminar()
    {
        // Arrange
        ConAsignaciones();
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador);

        // Act
        EvaluacionEliminacion evaluacion = controlador.EvaluarEliminacion(1);

        // Assert
        Assert.IsTrue(evaluacion.SePuedeEliminar);
        Assert.AreEqual(
            "La rutina \"Rutina Ficticia\" dejará de estar disponible para consultas y nuevas asignaciones.",
            evaluacion.Mensaje);
        asignaciones.Verify(a => a.ObtenerAsignacionesPorRutina(1), Times.Once);
        asignaciones.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void EvaluarEliminacion_AsignacionesVigentes_NoPermiteEliminarEIndicaLaUltimaFecha()
    {
        // Arrange: una activa, una programada y una finalizada.
        DateTime ultimaFecha = DateTime.Today.AddDays(30);
        ConAsignaciones(
            Vigente(1),
            DatosFicticios.Asignacion(2, 1, DateTime.Today.AddDays(5), ultimaFecha),
            Finalizada(3));
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador);

        // Act
        EvaluacionEliminacion evaluacion = controlador.EvaluarEliminacion(1);

        // Assert
        Assert.IsFalse(evaluacion.SePuedeEliminar);
        Assert.AreEqual(2, evaluacion.AsignacionesVigentes);
        Assert.AreEqual(1, evaluacion.AsignacionesFinalizadas);
        StringAssert.Contains(evaluacion.Mensaje, "2 asignaciones activas o programadas");
        StringAssert.Contains(evaluacion.Mensaje, $"La última finaliza el {ultimaFecha:dd/MM/yyyy}.");
    }

    [TestMethod]
    [DataRow(1, " Su asignación finalizada conservará el historial.")]
    [DataRow(2, " Sus 2 asignaciones finalizadas conservarán el historial.")]
    public void EvaluarEliminacion_SoloFinalizadas_PermiteEliminarYConservaElHistorial(int cantidad, string aviso)
    {
        // Arrange
        ConAsignaciones(Enumerable.Range(1, cantidad).Select(Finalizada).ToArray());
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador);

        // Act
        EvaluacionEliminacion evaluacion = controlador.EvaluarEliminacion(1);

        // Assert
        Assert.IsTrue(evaluacion.SePuedeEliminar);
        Assert.AreEqual(cantidad, evaluacion.AsignacionesFinalizadas);
        StringAssert.EndsWith(evaluacion.Mensaje, aviso);
    }

    [TestMethod]
    public void EvaluarEliminacion_ConsultaDevuelveNull_LanzaInvalidOperationException()
    {
        // Arrange
        asignaciones.Setup(a => a.ObtenerAsignacionesPorRutina(1)).Returns((List<AsignacionRutina>)null!);
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador);

        // Act
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => controlador.EvaluarEliminacion(1));

        // Assert
        StringAssert.Contains(error.Message, "no devolvió resultados");
    }

    [TestMethod]
    public void EvaluarEliminacion_ConsultaFalla_EnvuelveElErrorOriginal()
    {
        // Arrange
        asignaciones.Setup(a => a.ObtenerAsignacionesPorRutina(1)).Throws(new IOException("Archivo no disponible."));
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador);

        // Act
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => controlador.EvaluarEliminacion(1));

        // Assert
        Assert.IsInstanceOfType<IOException>(error.InnerException);
        StringAssert.EndsWith(error.Message, "Archivo no disponible.");
    }

    [TestMethod]
    public void EliminarRutina_SinAsignacionesVigentes_LaMarcaComoEliminadaYLaOculta()
    {
        // Arrange
        ConAsignaciones(Finalizada(1));
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador);

        // Act
        Rutina eliminada = controlador.EliminarRutina(1, OtroPersonal);

        // Assert
        Assert.AreEqual(EstadoRutina.Eliminada, eliminada.Estado);
        Assert.IsNotNull(eliminada.FechaEliminacion);
        Assert.AreEqual(0, controlador.ObtenerRutinasDisponibles().Count);
        Assert.IsFalse(controlador.HayRutinasRegistradas());
        Assert.IsTrue(controlador.HayRutinasRegistradas(incluirEliminadas: true));
        Assert.AreEqual(EstadoRutina.Eliminada, CrearControlador().ObtenerRutinaPorId(1)!.Estado);
        asignaciones.Verify(a => a.ObtenerAsignacionesPorRutina(1), Times.Once);
    }

    [TestMethod]
    public void EliminarRutina_YaEliminada_LanzaExcepcion()
    {
        // Arrange
        ConAsignaciones();
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador);
        controlador.EliminarRutina(1, Personal);

        // Act
        var eliminar = Assert.ThrowsExactly<ArgumentException>(() => controlador.EliminarRutina(1, Personal));
        var evaluar = Assert.ThrowsExactly<ArgumentException>(() => controlador.EvaluarEliminacion(1));

        // Assert
        Assert.AreEqual("La rutina ya fue eliminada.", eliminar.Message);
        Assert.AreEqual("La rutina ya fue eliminada.", evaluar.Message);
    }

    [TestMethod]
    public void EliminarRutina_ConAsignacionesVigentes_LanzaExcepcionYNoLaModifica()
    {
        // Arrange
        ConAsignaciones(Vigente(1));
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador);
        string huellaAntes = Huella(ArchivoRutinas);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.EliminarRutina(1, Personal));

        // Assert
        StringAssert.StartsWith(error.Message, "No se puede eliminar la rutina \"Rutina Ficticia\"");
        Assert.AreEqual(EstadoRutina.Activa, controlador.ObtenerRutinaPorId(1)!.Estado);
        Assert.AreEqual(huellaAntes, Huella(ArchivoRutinas));
    }

    [TestMethod]
    public void EliminarRutina_ResponsableNoHabilitado_NoConsultaLasAsignaciones()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.EliminarRutina(1, Instructor));

        // Assert
        Assert.AreEqual("Solo un entrenador personal puede eliminar rutinas de ejercicio.", error.Message);
        asignaciones.Verify(a => a.ObtenerAsignacionesPorRutina(It.IsAny<int>()), Times.Never);
    }

    [TestMethod]
    public void ObtenerAdvertenciaModificacion_SinAsignaciones_DevuelveNull()
    {
        // Arrange
        ConAsignaciones();
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador);

        // Act
        string? advertencia = controlador.ObtenerAdvertenciaModificacion(1);

        // Assert
        Assert.IsNull(advertencia);
    }

    [TestMethod]
    public void ObtenerAdvertenciaModificacion_ConAsignacionesYDiasNuevos_AvisaCadaSituacion()
    {
        // Arrange: la asignación vigente tiene frecuencia 1 y la rutina pasará a 2 días.
        ConAsignaciones(Vigente(1), Finalizada(2));
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador);

        // Act
        string? sinCambioDeDias = controlador.ObtenerAdvertenciaModificacion(1);
        string? conDosDias = controlador.ObtenerAdvertenciaModificacion(1, [DiaSemana.Lunes, DiaSemana.Jueves]);

        // Assert
        string[] avisos = conDosDias!.Split('\n');
        Assert.AreEqual(2, sinCambioDeDias!.Split('\n').Length);
        Assert.AreEqual(3, avisos.Length);
        StringAssert.Contains(avisos[0], "1 asignación activa o programada");
        StringAssert.Contains(avisos[1], "1 asignación finalizada");
        Assert.AreEqual(
            "1 asignación vigente tiene una frecuencia semanal distinta de 2 días de entrenamiento.", avisos[2]);
    }

    [TestMethod]
    public void ObtenerAdvertenciaModificacion_RutinaInexistente_LanzaExcepcion()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act y Assert
        Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerAdvertenciaModificacion(99));
        asignaciones.VerifyNoOtherCalls();
    }

    // ===================== Búsqueda =====================

    [TestMethod]
    [DataRow(null, null, false, "Fuerza Total|fuerza básica|Movilidad")]
    [DataRow("  FUERZA ", null, false, "fuerza básica|Fuerza Total")]
    [DataRow(null, (int)ObjetivoRutina.DesarrolloFuerza, false, "Fuerza Total")]
    [DataRow("cardio", null, false, "")]
    [DataRow("cardio", null, true, "Cardio")]
    public void BuscarRutinas_FiltraPorTextoObjetivoYEstado(
        string? texto, int? objetivo, bool incluirEliminadas, string esperadas)
    {
        // Arrange: "Cardio" está eliminada.
        ConAsignaciones();
        var controlador = CrearControlador();
        DatosFicticios.CrearRutina(controlador, nombre: "Cardio", objetivo: ObjetivoRutina.PerdidaGrasa);
        DatosFicticios.CrearRutina(controlador, nombre: "Fuerza Total", objetivo: ObjetivoRutina.DesarrolloFuerza);
        DatosFicticios.CrearRutina(controlador, nombre: "fuerza básica", objetivo: ObjetivoRutina.AumentoMasaMuscular);
        DatosFicticios.CrearRutina(controlador, nombre: "Movilidad");
        controlador.EliminarRutina(1, Personal);

        // Act
        List<Rutina> resultado = controlador.BuscarRutinas(texto, (ObjetivoRutina?)objetivo, incluirEliminadas);

        // Assert: se ordenan por nombre sin distinguir mayúsculas.
        string[] nombresEsperados = esperadas.Length == 0 ? [] : esperadas.Split('|');
        CollectionAssert.AreEquivalent(nombresEsperados, resultado.Select(r => r.Nombre).ToArray());
        CollectionAssert.AreEqual(
            nombresEsperados.Order(StringComparer.CurrentCultureIgnoreCase).ToArray(),
            resultado.Select(r => r.Nombre).ToArray());
    }

    [TestMethod]
    public void BuscarRutinas_ObjetivoInvalido_LanzaExcepcion()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => controlador.BuscarRutinas(objetivo: (ObjetivoRutina)99));

        // Assert
        Assert.AreEqual("El objetivo seleccionado no es válido.", error.Message);
    }
}
