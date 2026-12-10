using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Tests.Infraestructura;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="VisitaController"/>: entradas y salidas, visitas en curso, superposiciones,
/// reglas de fecha y hora, filtros del historial, consistencia del archivo, persistencia y errores.
/// Las visitas preparadas usan horas pasadas para no depender de la resolución del reloj.
/// </summary>
[TestClass]
public sealed class VisitaControllerTests : PruebaConDatosTemporales
{
    private UsuarioController usuarios = null!;

    private string ArchivoVisitas => Path.Combine(Carpeta, "visitas.json");

    [TestInitialize]
    public void PrepararUsuarios() => usuarios = DatosFicticios.UsuariosRegistrados(Carpeta);

    private VisitaController CrearControlador() =>
        new(new VisitaRepository(Carpeta), DatosFicticios.BusquedaDeUsuarios(usuarios));

    // Visita del día indicado (relativo a hoy) que empieza a la hora indicada y dura una hora, o queda abierta.
    private static Visita Visita(int id, int idUsuario, int dia, int hora = 10, bool abierta = false)
    {
        DateTime entrada = DateTime.Today.AddDays(dia).AddHours(hora);
        return new Visita(id, idUsuario, entrada, abierta ? null : entrada.AddHours(1));
    }

    // ===================== Constructor y carga =====================

    [TestMethod]
    public void Constructor_DependenciasNulas_LanzaArgumentNullException()
    {
        // Act
        var sinRepositorio = Assert.ThrowsExactly<ArgumentNullException>(
            () => new VisitaController(null!, DatosFicticios.BusquedaDeUsuarios(usuarios)));
        var sinBusqueda = Assert.ThrowsExactly<ArgumentNullException>(
            () => new VisitaController(new VisitaRepository(Carpeta), null!));

        // Assert
        Assert.AreEqual("repositorio", sinRepositorio.ParamName);
        Assert.AreEqual("buscarUsuario", sinBusqueda.ParamName);
    }

    [TestMethod]
    [DataRow("idRepetido", "El archivo de visitas contiene identificadores repetidos.")]
    [DataRow("superpuestas", "El archivo de visitas contiene visitas superpuestas del usuario 1.")]
    [DataRow("abiertaAnterior", "El archivo de visitas contiene visitas superpuestas del usuario 1.")]
    public void Constructor_ArchivoInconsistente_LanzaInvalidOperationException(string caso, string mensaje)
    {
        // Arrange
        DatosFicticios.GuardarVisitas(Carpeta, caso switch
        {
            "idRepetido" => [Visita(1, 1, -3), Visita(1, 2, -2)],
            "superpuestas" => [Visita(1, 1, -3, hora: 10), new Visita(2, 1, DateTime.Today.AddDays(-3).AddHours(10.5), null)],
            _ => [Visita(1, 1, -3, abierta: true), Visita(2, 1, -2)]
        });

        // Act
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => CrearControlador());

        // Assert
        Assert.AreEqual(mensaje, error.Message);
    }

    [TestMethod]
    public void Constructor_VisitasConsecutivasYDeOtrosUsuarios_SeCarganCorrectamente()
    {
        // Arrange: una visita termina justo cuando empieza la siguiente; otro usuario coincide en horario.
        DatosFicticios.GuardarVisitas(Carpeta, Visita(1, 1, -3, hora: 10), Visita(2, 1, -3, hora: 11), Visita(3, 2, -3, hora: 10));

        // Act
        var controlador = CrearControlador();

        // Assert
        Assert.AreEqual(3, controlador.ObtenerVisitas().Count);
    }

    // ===================== Entrada =====================

    [TestMethod]
    public void RegistrarEntrada_UsuarioSinVisitaEnCurso_LaRegistraYLaGuarda()
    {
        // Arrange
        DatosFicticios.GuardarVisitas(Carpeta, Visita(1, 1, -3));
        var controlador = CrearControlador();
        DateTime antes = DateTime.Now;

        // Act
        Visita visita = controlador.RegistrarEntrada(1);

        // Assert
        Assert.AreEqual(2, visita.Id);
        Assert.IsTrue(visita.EnCurso);
        Assert.IsNull(visita.Duracion);
        Assert.IsTrue(visita.FechaHoraEntrada >= antes && visita.FechaHoraEntrada <= DateTime.Now);
        Assert.AreEqual(2, CrearControlador().ObtenerVisitaEnCurso(1)?.Id);
    }

    [TestMethod]
    [DataRow(null, "Debe seleccionar un usuario.")]
    [DataRow(0, "El usuario seleccionado no es válido.")]
    [DataRow(99, "El usuario seleccionado no existe.")]
    public void RegistrarEntrada_UsuarioInvalido_LanzaExcepcion(int? idUsuario, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.RegistrarEntrada(idUsuario));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.IsFalse(File.Exists(ArchivoVisitas));
    }

    [TestMethod]
    public void RegistrarEntrada_VisitaEnCurso_LanzaExcepcionConLaHoraDeEntrada()
    {
        // Arrange
        Visita abierta = Visita(1, 1, -1, abierta: true);
        DatosFicticios.GuardarVisitas(Carpeta, abierta);
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.RegistrarEntrada(1));

        // Assert
        Assert.AreEqual(
            $"El usuario ya tiene una visita en curso desde el {abierta.FechaHoraEntrada:dd'/'MM'/'yyyy HH:mm}.",
            error.Message);
        Assert.AreEqual(1, controlador.ObtenerVisitas(1).Count);
    }

    [TestMethod]
    public void RegistrarEntrada_VisitaQueTerminaEnElFuturo_RechazaLaSuperposicion()
    {
        // Arrange: una visita cargada termina dentro de una hora (reloj del equipo atrasado).
        DatosFicticios.GuardarVisitas(Carpeta, new Visita(1, 1, DateTime.Now.AddHours(-1), DateTime.Now.AddHours(1)));
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.RegistrarEntrada(1));

        // Assert
        StringAssert.StartsWith(error.Message, "La entrada se superpone con una visita registrada del usuario");
        StringAssert.EndsWith(error.Message, "Verifique la fecha y hora del equipo.");
    }

    [TestMethod]
    public void RegistrarEntrada_OtroUsuarioConVisitaEnCurso_SePermite()
    {
        // Arrange
        DatosFicticios.GuardarVisitas(Carpeta, Visita(1, 2, -1, abierta: true));
        var controlador = CrearControlador();

        // Act
        Visita visita = controlador.RegistrarEntrada(1);

        // Assert
        Assert.AreEqual(1, visita.IdUsuario);
        Assert.AreEqual(2, controlador.ObtenerVisitas(enCurso: true).Count);
    }

    [TestMethod]
    public void RegistrarEntrada_FallaElGuardado_NoQuedaEnMemoriaNiConsumeElId()
    {
        // Arrange
        DatosFicticios.GuardarVisitas(Carpeta, Visita(1, 2, -3));
        var controlador = CrearControlador();
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoVisitas, () => error = Assert.Throws<Exception>(() => controlador.RegistrarEntrada(1)));

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.IsNull(controlador.ObtenerVisitaEnCurso(1));
        Assert.AreEqual(2, controlador.RegistrarEntrada(1).Id);
    }

    // ===================== Salida =====================

    [TestMethod]
    public void RegistrarSalida_HoraIndicada_CierraLaVisitaYCalculaLaDuracion()
    {
        // Arrange
        DateTime entrada = DateTime.Now.AddHours(-2);
        DatosFicticios.GuardarVisitas(Carpeta, new Visita(1, 1, entrada, null));
        var controlador = CrearControlador();

        // Act
        Visita cerrada = controlador.RegistrarSalida(1, entrada.AddMinutes(90));

        // Assert
        Assert.IsFalse(cerrada.EnCurso);
        Assert.AreEqual(TimeSpan.FromMinutes(90), cerrada.Duracion);
        Assert.IsNull(CrearControlador().ObtenerVisitaEnCurso(1));
    }

    [TestMethod]
    public void RegistrarSalida_SinHora_UsaLaHoraActual()
    {
        // Arrange
        DatosFicticios.GuardarVisitas(Carpeta, new Visita(1, 1, DateTime.Now.AddHours(-1), null));
        var controlador = CrearControlador();
        DateTime antes = DateTime.Now;

        // Act
        Visita cerrada = controlador.RegistrarSalida(1);

        // Assert
        Assert.IsTrue(cerrada.FechaHoraSalida >= antes && cerrada.FechaHoraSalida <= DateTime.Now);
    }

    [TestMethod]
    [DataRow(99, 0, "La visita seleccionada no existe.")]
    [DataRow(0, 0, "La visita seleccionada no es válida.")]
    [DataRow(2, 0, "La visita ya tiene registrada su salida.")]
    [DataRow(1, 60, "La hora de salida no puede ser posterior a la hora actual.")]
    [DataRow(1, -180, "La hora de salida debe ser posterior a la hora de entrada.")]
    public void RegistrarSalida_DatosInvalidos_LanzaExcepcion(int idVisita, int minutosDesdeAhora, string mensaje)
    {
        // Arrange: la visita 1 está abierta desde hace dos horas; la 2 ya terminó.
        DatosFicticios.GuardarVisitas(Carpeta,
            new Visita(1, 1, DateTime.Now.AddHours(-2), null), Visita(2, 2, -3));
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => controlador.RegistrarSalida(idVisita, minutosDesdeAhora == 0 ? null : DateTime.Now.AddMinutes(minutosDesdeAhora)));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.IsNotNull(controlador.ObtenerVisitaEnCurso(1));
    }

    // ===================== Consultas =====================

    [TestMethod]
    [DataRow(null, null, null, null, "4|3|2|1")]
    [DataRow(1, null, null, null, "4|2|1")]
    [DataRow(1, null, null, true, "4")]
    [DataRow(1, null, null, false, "2|1")]
    [DataRow(null, 3, null, null, "4|3|2")]
    [DataRow(null, null, 3, null, "3|2|1")]
    [DataRow(null, 3, 3, null, "3|2")]
    [DataRow(2, null, null, true, "")]
    public void ObtenerVisitas_CombinaFiltrosYOrdenaDeLaMasReciente(
        int? idUsuario, int? desdeDiasAtras, int? hastaDiasAtras, bool? enCurso, string esperadas)
    {
        // Arrange
        DatosFicticios.GuardarVisitas(Carpeta,
            Visita(1, 1, -10), Visita(2, 1, -3, hora: 10), Visita(3, 2, -3, hora: 12), Visita(4, 1, -1, abierta: true));
        var controlador = CrearControlador();

        // Act
        List<Visita> visitas = controlador.ObtenerVisitas(
            idUsuario,
            desdeDiasAtras == null ? null : DateTime.Today.AddDays(-desdeDiasAtras.Value),
            hastaDiasAtras == null ? null : DateTime.Today.AddDays(-hastaDiasAtras.Value),
            enCurso);

        // Assert
        Assert.AreEqual(esperadas, string.Join('|', visitas.Select(v => v.Id)));
    }

    [TestMethod]
    public void Consultas_ParametrosInvalidos_LanzanExcepcion()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act y Assert
        Assert.AreEqual("El usuario seleccionado no es válido.",
            Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerVisitas(0)).Message);
        Assert.AreEqual("La fecha inicial no puede ser posterior a la fecha final.",
            Assert.ThrowsExactly<ArgumentException>(
                () => controlador.ObtenerVisitas(desde: DateTime.Today, hasta: DateTime.Today.AddDays(-1))).Message);
        Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerVisitaEnCurso(0));
        Assert.ThrowsExactly<ArgumentException>(() => controlador.HayVisitasRegistradas(-1));
    }

    [TestMethod]
    public void HayVisitasRegistradas_DistingueGeneralYPorUsuario()
    {
        // Arrange
        bool sinVisitas = CrearControlador().HayVisitasRegistradas();
        DatosFicticios.GuardarVisitas(Carpeta, Visita(1, 2, -3));
        var controlador = CrearControlador();

        // Act y Assert
        Assert.IsFalse(sinVisitas);
        Assert.IsTrue(controlador.HayVisitasRegistradas());
        Assert.IsTrue(controlador.HayVisitasRegistradas(2));
        Assert.IsFalse(controlador.HayVisitasRegistradas(1));
    }

    [TestMethod]
    public void Constructor_ArchivoPrincipalDanado_PermiteConsultarPeroNoRegistrar()
    {
        // Arrange: el respaldo conserva la primera visita.
        DatosFicticios.GuardarVisitas(Carpeta, Visita(1, 2, -3));
        DatosFicticios.GuardarVisitas(Carpeta, Visita(1, 2, -3), Visita(2, 2, -2));
        File.WriteAllText(ArchivoVisitas, "[ dañado");

        // Act
        var controlador = CrearControlador();

        // Assert
        Assert.IsTrue(controlador.DatosRecuperadosDelRespaldo);
        Assert.AreEqual(1, controlador.ObtenerVisitas().Count);
        Assert.ThrowsExactly<InvalidOperationException>(() => controlador.RegistrarEntrada(1));
        Assert.IsNull(controlador.ObtenerVisitaEnCurso(1));
    }
}
