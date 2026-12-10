using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Tests.Infraestructura;
using Moq;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="AsignacionRutinaController"/>: asignación de rutinas a usuarios,
/// validación de participantes, fechas, frecuencia e indicaciones, solapamientos, consultas,
/// advertencias, persistencia, manejo de errores e integración con <see cref="RutinaController"/>.
/// </summary>
[TestClass]
public sealed class AsignacionRutinaControllerTests : PruebaConDatosTemporales
{
    // Entrenadores, usuarios y rutinas preparados en cada prueba.
    private const int Personal = 1;
    private const int Instructor = 2;
    private const int PersonalInactivo = 3;
    private const int UsuarioUno = 1;
    private const int UsuarioDos = 2;
    private const int RutinaUnDia = 1;
    private const int RutinaDosDias = 2;
    private const int RutinaEliminada = 3;

    private UsuarioController usuarios = null!;
    private RutinaController rutinas = null!;

    private string ArchivoAsignaciones => Path.Combine(Carpeta, "asignaciones_rutinas.json");

    [TestInitialize]
    public void PrepararDatos()
    {
        DatosFicticios.GuardarEntrenadores(
            Carpeta,
            DatosFicticios.EntrenadorFicticio(Personal),
            DatosFicticios.EntrenadorFicticio(Instructor, TipoEntrenador.InstructorClasesGrupales),
            DatosFicticios.EntrenadorFicticio(PersonalInactivo, estado: EstadoCuenta.Inactivo));
        CrearControlador();
        DatosFicticios.RegistrarUsuario(usuarios);
        DatosFicticios.RegistrarUsuario(usuarios, "ficticio.dos", "dos@ejemplo.com");
        DatosFicticios.CrearRutina(rutinas);
        DatosFicticios.CrearRutina(rutinas, nombre: "Rutina Dos", dias: [DiaSemana.Lunes, DiaSemana.Miercoles],
            ejercicios: [DatosFicticios.Ejercicio(DiaSemana.Lunes), DatosFicticios.Ejercicio(DiaSemana.Miercoles)]);
        DatosFicticios.CrearRutina(rutinas, nombre: "Rutina Retirada");
        rutinas.EliminarRutina(RutinaEliminada, Personal);
    }

    // Crea todos los controladores desde los archivos de la carpeta temporal,
    // conectados igual que en la aplicación.
    private AsignacionRutinaController CrearControlador()
    {
        var entrenadores = new EntrenadorController(new EntrenadorRepository(Carpeta), Mock.Of<ICuentasRegistradas>());
        usuarios = new UsuarioController(new UsuarioRepository(Carpeta));
        rutinas = new RutinaController(new RutinaRepository(Carpeta), entrenadores);
        var controlador = new AsignacionRutinaController(
            new AsignacionRutinaRepository(Carpeta), BuscarUsuario, entrenadores, rutinas);
        rutinas.ConfigurarAsignaciones(controlador);
        return controlador;
    }

    private Usuario? BuscarUsuario(int id) => usuarios.ObtenerUsuarios().FirstOrDefault(u => u.Id == id);

    // Asigna con datos válidos; las fechas se indican en días desde hoy.
    private static AsignacionRutina Asignar(
        AsignacionRutinaController controlador,
        int? idUsuario = UsuarioUno,
        int? idEntrenador = Personal,
        int? idRutina = RutinaUnDia,
        int diaInicio = 0,
        int diaFin = 30,
        int frecuencia = 1,
        string? indicaciones = null) =>
        controlador.AsignarRutina(
            idUsuario, idEntrenador, idRutina,
            DateTime.Today.AddDays(diaInicio), DateTime.Today.AddDays(diaFin), frecuencia, indicaciones);

    // ===================== Constructor y carga =====================

    [TestMethod]
    public void Constructor_DependenciasNulas_LanzaArgumentNullException()
    {
        // Arrange
        var repositorio = new AsignacionRutinaRepository(Carpeta);
        var entrenadores = new EntrenadorController(new EntrenadorRepository(Carpeta), Mock.Of<ICuentasRegistradas>());

        // Act
        string?[] parametros =
        [
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new AsignacionRutinaController(null!, BuscarUsuario, entrenadores, rutinas)).ParamName,
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new AsignacionRutinaController(repositorio, null!, entrenadores, rutinas)).ParamName,
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new AsignacionRutinaController(repositorio, BuscarUsuario, null!, rutinas)).ParamName,
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new AsignacionRutinaController(repositorio, BuscarUsuario, entrenadores, null!)).ParamName
        ];

        // Assert
        CollectionAssert.AreEqual(
            new[] { "repositorio", "buscarUsuario", "entrenadorController", "rutinaController" }, parametros);
    }

    [TestMethod]
    public void Constructor_ArchivoPrincipalDanado_RecuperaElRespaldoYBloqueaNuevasAsignaciones()
    {
        // Arrange: el respaldo conserva la primera asignación.
        var original = CrearControlador();
        Asignar(original);
        Asignar(original, UsuarioDos);
        File.WriteAllText(ArchivoAsignaciones, "{ dañado");

        // Act
        var recuperado = CrearControlador();

        // Assert
        Assert.IsTrue(recuperado.DatosRecuperadosDelRespaldo);
        Assert.AreEqual(1, recuperado.ObtenerAsignaciones().Single().Id);
        Assert.ThrowsExactly<InvalidOperationException>(() => Asignar(recuperado, UsuarioDos));
        Assert.AreEqual(1, recuperado.ObtenerAsignaciones().Count);
    }

    // ===================== Asignación =====================

    [TestMethod]
    public void AsignarRutina_DatosValidos_CreaLaAsignacionYLaGuarda()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        AsignacionRutina asignacion = controlador.AsignarRutina(
            UsuarioUno, Personal, RutinaUnDia, DateTime.Today.AddHours(15), DateTime.Today.AddDays(30), 3,
            "  Hidratarse bien.  ");

        // Assert
        Assert.AreEqual(1, asignacion.Id);
        Assert.AreEqual(UsuarioUno, asignacion.IdUsuario);
        Assert.AreEqual(Personal, asignacion.IdEntrenador);
        Assert.AreEqual(RutinaUnDia, asignacion.IdRutina);
        Assert.AreEqual(DateTime.Today, asignacion.FechaInicio);
        Assert.AreEqual(DateTime.Today.AddDays(30), asignacion.FechaFin);
        Assert.AreEqual(3, asignacion.FrecuenciaSemanal);
        Assert.AreEqual("Hidratarse bien.", asignacion.Indicaciones);
        Assert.AreEqual(EstadoAsignacion.Activa, asignacion.Estado);
        Assert.AreEqual(3, CrearControlador().ObtenerAsignacionPorId(1)?.FrecuenciaSemanal);
    }

    [TestMethod]
    public void AsignarRutina_InicioFuturo_QuedaProgramadaYContinuaLaNumeracionTrasReiniciar()
    {
        // Arrange
        Asignar(CrearControlador());

        // Act
        AsignacionRutina programada = Asignar(CrearControlador(), UsuarioDos, diaInicio: 5, indicaciones: "   ");

        // Assert
        Assert.AreEqual(2, programada.Id);
        Assert.AreEqual(EstadoAsignacion.Programada, programada.Estado);
        Assert.IsNull(programada.Indicaciones);
    }

    [TestMethod]
    [DataRow(null, Personal, RutinaUnDia, "Debe seleccionar un usuario.")]
    [DataRow(99, Personal, RutinaUnDia, "El usuario seleccionado no existe.")]
    [DataRow(UsuarioUno, null, RutinaUnDia, "Debe seleccionar el entrenador.")]
    [DataRow(UsuarioUno, 99, RutinaUnDia, "El entrenador seleccionado no existe.")]
    [DataRow(UsuarioUno, Instructor, RutinaUnDia,
        "Solo un entrenador personal puede realizar asignaciones individuales de rutinas.")]
    [DataRow(UsuarioUno, PersonalInactivo, RutinaUnDia, "El entrenador seleccionado no tiene la cuenta activa.")]
    [DataRow(UsuarioUno, Personal, null, "Debe seleccionar una rutina.")]
    [DataRow(UsuarioUno, Personal, 99, "La rutina seleccionada no existe.")]
    [DataRow(UsuarioUno, Personal, RutinaEliminada, "La rutina seleccionada no está disponible para asignación.")]
    public void AsignarRutina_ParticipanteNoValido_LanzaExcepcion(
        int? idUsuario, int? idEntrenador, int? idRutina, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => Asignar(controlador, idUsuario, idEntrenador, idRutina));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.IsFalse(File.Exists(ArchivoAsignaciones));
    }

    [TestMethod]
    [DataRow(-1, 30, 1, 0, "La fecha de inicio no puede ser anterior a hoy.")]
    [DataRow(5, 4, 1, 0, "La fecha de finalización no puede ser anterior a la fecha de inicio.")]
    [DataRow(0, 30, 0, 0, "La frecuencia semanal debe ser un número entero entre 1 y 7 días.")]
    [DataRow(0, 30, 8, 0, "La frecuencia semanal debe ser un número entero entre 1 y 7 días.")]
    [DataRow(0, 30, 1, 501, "Las indicaciones no pueden superar 500 caracteres.")]
    public void AsignarRutina_PlanNoValido_LanzaExcepcion(
        int diaInicio, int diaFin, int frecuencia, int largoIndicaciones, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => Asignar(
            controlador, diaInicio: diaInicio, diaFin: diaFin, frecuencia: frecuencia,
            indicaciones: new string('i', largoIndicaciones)));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.AreEqual(0, controlador.ObtenerAsignaciones().Count);
    }

    [TestMethod]
    public void AsignarRutina_ValoresLimite_SePermiten()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act: inicio y fin el mismo día, frecuencias 1 y 7, e indicaciones de 500 caracteres sin contar espacios.
        AsignacionRutina mismoDia = Asignar(controlador, diaInicio: 0, diaFin: 0, frecuencia: 7);
        AsignacionRutina indicacionesMaximas = Asignar(
            controlador, UsuarioDos, frecuencia: 1, indicaciones: $"  {new string('i', 500)}  ");

        // Assert
        Assert.AreEqual(mismoDia.FechaInicio, mismoDia.FechaFin);
        Assert.AreEqual(7, mismoDia.FrecuenciaSemanal);
        Assert.AreEqual(500, indicacionesMaximas.Indicaciones?.Length);
    }

    [TestMethod]
    [DataRow(15, 25, UsuarioUno, RutinaUnDia, true)]
    [DataRow(0, 10, UsuarioUno, RutinaUnDia, true)]
    [DataRow(20, 30, UsuarioUno, RutinaUnDia, true)]
    [DataRow(0, 9, UsuarioUno, RutinaUnDia, false)]
    [DataRow(21, 30, UsuarioUno, RutinaUnDia, false)]
    [DataRow(12, 18, UsuarioDos, RutinaUnDia, false)]
    [DataRow(12, 18, UsuarioUno, RutinaDosDias, false)]
    public void AsignarRutina_MismaRutinaYUsuario_RechazaSoloLasFechasQueSeSolapan(
        int diaInicio, int diaFin, int idUsuario, int idRutina, bool seSolapa)
    {
        // Arrange: el usuario 1 ya tiene la rutina 1 del día 10 al 20.
        var controlador = CrearControlador();
        Asignar(controlador, diaInicio: 10, diaFin: 20);

        // Act
        Exception? error = null;
        try
        {
            Asignar(controlador, idUsuario, idRutina: idRutina, diaInicio: diaInicio, diaFin: diaFin);
        }
        catch (ArgumentException ex)
        {
            error = ex;
        }

        // Assert
        if (seSolapa)
        {
            Assert.AreEqual(
                $"El usuario ya tiene asignada esta rutina del {DateTime.Today.AddDays(10):dd/MM/yyyy} " +
                $"al {DateTime.Today.AddDays(20):dd/MM/yyyy}. Las fechas no pueden coincidir.",
                error?.Message);
            Assert.AreEqual(1, controlador.ObtenerAsignaciones().Count);
        }
        else
        {
            Assert.IsNull(error);
            Assert.AreEqual(2, controlador.ObtenerAsignaciones().Count);
        }
    }

    [TestMethod]
    public void AsignarRutina_FallaElGuardado_NoQuedaEnMemoriaNiConsumeElId()
    {
        // Arrange
        var controlador = CrearControlador();
        Asignar(controlador);
        string huellaAntes = Huella(ArchivoAsignaciones);
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoAsignaciones, () => error = Assert.Throws<Exception>(
            () => Asignar(controlador, UsuarioDos)));

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.AreEqual(1, controlador.ObtenerAsignaciones().Count);
        Assert.AreEqual(huellaAntes, Huella(ArchivoAsignaciones));
        Assert.AreEqual(2, Asignar(controlador, UsuarioDos).Id);
    }

    // ===================== Consultas =====================

    [TestMethod]
    public void ObtenerAsignacionesPor_FiltranYOrdenanDeLaMasRecienteALaMasAntigua()
    {
        // Arrange: las asignaciones 2, 3 y 4 empiezan el mismo día; se desempata por Id descendente.
        var controlador = CrearControlador();
        Asignar(controlador, UsuarioUno, idRutina: RutinaUnDia, diaInicio: 0, diaFin: 5);
        Asignar(controlador, UsuarioUno, idRutina: RutinaDosDias, diaInicio: 10, diaFin: 20);
        Asignar(controlador, UsuarioDos, idRutina: RutinaUnDia, diaInicio: 10, diaFin: 20);
        Asignar(controlador, UsuarioUno, idRutina: RutinaUnDia, diaInicio: 10, diaFin: 15);

        // Act
        int[] porUsuario = controlador.ObtenerAsignacionesPorUsuario(UsuarioUno).Select(a => a.Id).ToArray();
        int[] porRutina = controlador.ObtenerAsignacionesPorRutina(RutinaUnDia).Select(a => a.Id).ToArray();
        int[] porEntrenador = controlador.ObtenerAsignacionesPorEntrenador(Personal).Select(a => a.Id).ToArray();
        int[] deOtroEntrenador = controlador.ObtenerAsignacionesPorEntrenador(Instructor).Select(a => a.Id).ToArray();

        // Assert
        CollectionAssert.AreEqual(new[] { 4, 2, 1 }, porUsuario);
        CollectionAssert.AreEqual(new[] { 4, 3, 1 }, porRutina);
        CollectionAssert.AreEqual(new[] { 4, 3, 2, 1 }, porEntrenador);
        Assert.AreEqual(0, deOtroEntrenador.Length);
    }

    [TestMethod]
    public void ObtenerAsignaciones_DevuelveUnaListaNuevaYBuscaPorId()
    {
        // Arrange
        var controlador = CrearControlador();
        Asignar(controlador);

        // Act
        controlador.ObtenerAsignaciones().Clear();

        // Assert
        Assert.AreEqual(1, controlador.ObtenerAsignaciones().Count);
        Assert.IsNotNull(controlador.ObtenerAsignacionPorId(1));
        Assert.IsNull(controlador.ObtenerAsignacionPorId(99));
    }

    [TestMethod]
    [DataRow(99, 1, null)]
    [DataRow(RutinaUnDia, 1, null)]
    [DataRow(RutinaUnDia, 3,
        "La rutina \"Rutina Ficticia\" tiene 1 día de entrenamiento por semana, pero la frecuencia indicada es de 3 días.")]
    [DataRow(RutinaDosDias, 1,
        "La rutina \"Rutina Dos\" tiene 2 días de entrenamiento por semana, pero la frecuencia indicada es de 1 día.")]
    public void ObtenerAdvertenciaFrecuencia_AvisaSoloSiNoCoincideConLosDiasDeLaRutina(
        int idRutina, int frecuencia, string? esperado)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        string? advertencia = controlador.ObtenerAdvertenciaFrecuencia(idRutina, frecuencia);

        // Assert
        Assert.AreEqual(esperado, advertencia);
    }

    // ===================== Integración con RutinaController =====================

    [TestMethod]
    [DataRow(0)]
    [DataRow(5)]
    public void EliminarRutina_ConAsignacionActivaOProgramada_LaBloquea(int diaInicio)
    {
        // Arrange: RutinaController consulta las asignaciones reales mediante IAsignacionesRutina.
        var controlador = CrearControlador();
        Asignar(controlador, diaInicio: diaInicio);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => rutinas.EliminarRutina(RutinaUnDia, Personal));

        // Assert
        StringAssert.Contains(error.Message, "1 asignación activa o programada");
        Assert.AreEqual(EstadoRutina.Activa, rutinas.ObtenerRutinaPorId(RutinaUnDia)!.Estado);
    }
}
