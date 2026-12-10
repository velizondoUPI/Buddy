using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Tests.Infraestructura;
using Moq;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="MetaController"/>: registro de metas, plazos, validaciones de valores,
/// descripciones repetidas, actualización del progreso, estados, consultas, persistencia y errores.
/// </summary>
[TestClass]
public sealed class MetaControllerTests : PruebaConDatosTemporales
{
    private UsuarioController usuarios = null!;

    private string ArchivoMetas => Path.Combine(Carpeta, "metas_personales.json");

    [TestInitialize]
    public void PrepararUsuarios() => usuarios = DatosFicticios.UsuariosRegistrados(Carpeta);

    private MetaController CrearControlador() =>
        new(new MetaRepository(Carpeta), DatosFicticios.BusquedaDeUsuarios(usuarios));

    private static MetaPersonal Registrar(
        MetaController controlador,
        int? idUsuario = 1,
        string descripcion = "Bajar de peso",
        decimal inicial = 80m,
        decimal objetivo = 70m,
        int diasPlazo = 30,
        string unidad = "kg") =>
        controlador.RegistrarMeta(idUsuario, descripcion, unidad, inicial, objetivo, DateTime.Today.AddDays(diasPlazo));

    // ===================== Constructor =====================

    [TestMethod]
    public void Constructor_DependenciasNulas_LanzaArgumentNullException()
    {
        // Act
        var sinRepositorio = Assert.ThrowsExactly<ArgumentNullException>(
            () => new MetaController(null!, DatosFicticios.BusquedaDeUsuarios(usuarios)));
        var sinBusqueda = Assert.ThrowsExactly<ArgumentNullException>(
            () => new MetaController(new MetaRepository(Carpeta), null!));

        // Assert
        Assert.AreEqual("repositorio", sinRepositorio.ParamName);
        Assert.AreEqual("buscarUsuario", sinBusqueda.ParamName);
    }

    // ===================== Registro =====================

    [TestMethod]
    public void RegistrarMeta_DatosValidos_NormalizaLosTextosYLaDejaEnProgreso()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        MetaPersonal meta = Registrar(controlador, descripcion: "  Bajar   de  peso  ", unidad: "  kg ");

        // Assert
        Assert.AreEqual(1, meta.Id);
        Assert.AreEqual("Bajar de peso", meta.Descripcion);
        Assert.AreEqual("kg", meta.UnidadMedida);
        Assert.AreEqual(80m, meta.ValorActual);
        Assert.AreEqual(SentidoMeta.Descendente, meta.Sentido);
        Assert.AreEqual(EstadoMeta.EnProgreso, meta.Estado);
        Assert.AreEqual(0m, meta.PorcentajeCumplimiento);
        Assert.IsNull(meta.FechaUltimaActualizacion);
        Assert.AreEqual("Bajar de peso", CrearControlador().ObtenerMetaPorId(1)?.Descripcion);
    }

    [TestMethod]
    public void RegistrarMeta_ConsultaAlUsuarioUnaSolaVez()
    {
        // Arrange: Moq sustituye la búsqueda de usuarios para verificar la consulta.
        var buscarUsuario = new Mock<Func<int, Usuario?>>();
        buscarUsuario.Setup(b => b(7)).Returns(usuarios.ObtenerUsuarios()[0]);
        var controlador = new MetaController(new MetaRepository(Carpeta), buscarUsuario.Object);

        // Act
        MetaPersonal meta = Registrar(controlador, idUsuario: 7);

        // Assert
        Assert.AreEqual(7, meta.IdUsuario);
        buscarUsuario.Verify(b => b(7), Times.Once);
        buscarUsuario.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(null, "Debe seleccionar un usuario.")]
    [DataRow(0, "El usuario seleccionado no es válido.")]
    [DataRow(-3, "El usuario seleccionado no es válido.")]
    public void RegistrarMeta_UsuarioNoIndicadoOInvalido_NoConsultaLosUsuarios(int? idUsuario, string mensaje)
    {
        // Arrange
        var buscarUsuario = new Mock<Func<int, Usuario?>>();
        var controlador = new MetaController(new MetaRepository(Carpeta), buscarUsuario.Object);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => Registrar(controlador, idUsuario));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        buscarUsuario.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void RegistrarMeta_UsuarioInexistente_LanzaExcepcion()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => Registrar(controlador, 99));

        // Assert
        Assert.AreEqual("El usuario seleccionado no existe.", error.Message);
        Assert.IsFalse(File.Exists(ArchivoMetas));
    }

    [TestMethod]
    [DataRow(0, "La fecha límite debe ser posterior a hoy.")]
    [DataRow(-1, "La fecha límite debe ser posterior a hoy.")]
    [DataRow(1, null)]
    public void RegistrarMeta_FechaLimiteCercana_SoloAceptaFechasPosterioresAHoy(int diasPlazo, string? mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act y Assert
        if (mensaje == null)
            Assert.AreEqual(1, Registrar(controlador, diasPlazo: diasPlazo).Id);
        else
            Assert.AreEqual(mensaje, Assert.ThrowsExactly<ArgumentException>(
                () => Registrar(controlador, diasPlazo: diasPlazo)).Message);
    }

    [TestMethod]
    public void RegistrarMeta_PlazoMaximo_AceptaDosAniosYRechazaUnDiaMas()
    {
        // Arrange
        var controlador = CrearControlador();
        DateTime limite = DateTime.Today.AddYears(MetaController.PlazoMaximoAnios);

        // Act
        MetaPersonal enElLimite = controlador.RegistrarMeta(1, "Correr", "km", 0m, 10m, limite);
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => controlador.RegistrarMeta(1, "Nadar", "km", 0m, 10m, limite.AddDays(1)));

        // Assert
        Assert.AreEqual(limite, enElLimite.FechaLimite);
        Assert.AreEqual("La fecha límite no puede superar 2 años a partir de hoy.", error.Message);
    }

    [TestMethod]
    [DataRow("descripcion", "La descripción de la meta es obligatoria.")]
    [DataRow("descripcionLarga", "La descripción de la meta no puede superar 200 caracteres.")]
    [DataRow("unidad", "La unidad de medida es obligatoria.")]
    [DataRow("unidadLarga", "La unidad de medida no puede superar 20 caracteres.")]
    [DataRow("negativo", "El valor inicial debe estar entre 0 y 1000000.")]
    [DataRow("excesivo", "El valor objetivo debe estar entre 0 y 1000000.")]
    [DataRow("decimales", "El valor objetivo admite como máximo 2 decimales.")]
    [DataRow("iguales", "El valor objetivo debe ser distinto del valor inicial.")]
    public void RegistrarMeta_DatoInvalido_LanzaExcepcion(string caso, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => Registrar(
            controlador,
            descripcion: caso switch { "descripcion" => "   ", "descripcionLarga" => new string('d', 201), _ => "Meta" },
            unidad: caso switch { "unidad" => "", "unidadLarga" => new string('u', 21), _ => "kg" },
            inicial: caso switch { "negativo" => -1m, "iguales" => 70m, _ => 80m },
            objetivo: caso switch { "excesivo" => 1000001m, "decimales" => 70.123m, _ => 70m }));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.IsFalse(File.Exists(ArchivoMetas));
    }

    [TestMethod]
    [DataRow("Bajar de peso", 1, true)]
    [DataRow("  BAJAR   DE PESO ", 1, true)]
    [DataRow("Bajar de peso", 2, false)]
    [DataRow("Ganar fuerza", 1, false)]
    public void RegistrarMeta_DescripcionEnProgreso_SoloSeRepiteParaOtroUsuarioOOtraMeta(
        string descripcion, int idUsuario, bool repetida)
    {
        // Arrange
        var controlador = CrearControlador();
        Registrar(controlador);

        // Act
        Exception? error = null;
        try
        {
            Registrar(controlador, idUsuario, descripcion);
        }
        catch (ArgumentException ex)
        {
            error = ex;
        }

        // Assert
        Assert.AreEqual(repetida, error != null);
        if (repetida)
            StringAssert.StartsWith(error!.Message, "El usuario ya tiene una meta en progreso con la descripción");
    }

    [TestMethod]
    public void RegistrarMeta_DescripcionDeMetaCumplidaOVencida_SePuedeRepetir()
    {
        // Arrange
        DatosFicticios.GuardarMetas(Carpeta,
            DatosFicticios.Meta(1, -20, 20, actual: 10m, diaActualizacion: -5, descripcion: "Cumplida"),
            DatosFicticios.Meta(2, -20, -1, descripcion: "Vencida"));
        var controlador = CrearControlador();

        // Act
        MetaPersonal cumplida = controlador.RegistrarMeta(1, "cumplida", "kg", 0m, 10m, DateTime.Today.AddDays(10));
        MetaPersonal vencida = controlador.RegistrarMeta(1, "VENCIDA", "kg", 0m, 10m, DateTime.Today.AddDays(10));

        // Assert
        Assert.AreEqual(3, cumplida.Id);
        Assert.AreEqual(4, vencida.Id);
    }

    [TestMethod]
    public void RegistrarMeta_FallaElGuardado_NoQuedaEnMemoriaNiConsumeElId()
    {
        // Arrange
        var controlador = CrearControlador();
        Registrar(controlador);
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoMetas, () => error = Assert.Throws<Exception>(
            () => Registrar(controlador, descripcion: "No guardada")));

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.AreEqual(1, controlador.ObtenerMetasPorUsuario(1).Count);
        Assert.AreEqual(2, Registrar(controlador, descripcion: "Otra").Id);
    }

    // ===================== Progreso =====================

    [TestMethod]
    [DataRow(0, 10, 5, 50, false)]
    [DataRow(0, 3, 1, 33.3, false)]
    [DataRow(0, 10, 12, 100, true)]
    [DataRow(80, 70, 75, 50, false)]
    [DataRow(80, 70, 70, 100, true)]
    [DataRow(80, 70, 85, 0, false)]
    public void ActualizarProgreso_CalculaElPorcentajeYElCumplimiento(
        int inicial, int objetivo, int valorNuevo, double porcentaje, bool cumplida)
    {
        // Arrange
        var controlador = CrearControlador();
        Registrar(controlador, inicial: inicial, objetivo: objetivo);

        // Act
        MetaPersonal meta = controlador.ActualizarProgreso(1, valorNuevo);

        // Assert
        Assert.AreEqual((decimal)porcentaje, meta.PorcentajeCumplimiento);
        Assert.AreEqual(cumplida ? EstadoMeta.Cumplida : EstadoMeta.EnProgreso, meta.Estado);
        Assert.AreEqual(cumplida, meta.FechaCumplimiento != null);
        Assert.IsNotNull(meta.FechaUltimaActualizacion);
        Assert.AreEqual(valorNuevo, (int)CrearControlador().ObtenerMetaPorId(1)!.ValorActual);
    }

    [TestMethod]
    public void ActualizarProgreso_MetaCumplida_NoAdmiteMasCambios()
    {
        // Arrange
        var controlador = CrearControlador();
        Registrar(controlador);
        controlador.ActualizarProgreso(1, 70m);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.ActualizarProgreso(1, 65m));

        // Assert
        Assert.AreEqual("La meta ya fue cumplida y no admite más actualizaciones.", error.Message);
        Assert.AreEqual(70m, controlador.ObtenerMetaPorId(1)!.ValorActual);
    }

    [TestMethod]
    public void ActualizarProgreso_MetaVencida_LanzaExcepcion()
    {
        // Arrange
        DatosFicticios.GuardarMetas(Carpeta, DatosFicticios.Meta(1, -20, -1));
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.ActualizarProgreso(1, 5m));

        // Assert
        Assert.AreEqual("La fecha límite de la meta ya venció.", error.Message);
        Assert.AreEqual(EstadoMeta.Vencida, controlador.ObtenerMetaPorId(1)!.Estado);
    }

    [TestMethod]
    [DataRow(0, "La meta seleccionada no es válida.")]
    [DataRow(99, "La meta seleccionada no existe.")]
    public void ActualizarProgreso_MetaInvalidaOInexistente_LanzaExcepcion(int idMeta, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.ActualizarProgreso(idMeta, 5m));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
    }

    [TestMethod]
    [DataRow(-1, "El valor actual debe estar entre 0 y 1000000.")]
    [DataRow(75.555, "El valor actual admite como máximo 2 decimales.")]
    public void ActualizarProgreso_ValorInvalido_ConservaElValorAnterior(double valor, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();
        Registrar(controlador);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.ActualizarProgreso(1, (decimal)valor));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.AreEqual(80m, controlador.ObtenerMetaPorId(1)!.ValorActual);
    }

    [TestMethod]
    public void ActualizarProgreso_FallaElGuardado_ConservaElValorAnterior()
    {
        // Arrange
        var controlador = CrearControlador();
        Registrar(controlador);
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoMetas, () => error = Assert.Throws<Exception>(
            () => controlador.ActualizarProgreso(1, 70m)));

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.AreEqual(EstadoMeta.EnProgreso, controlador.ObtenerMetaPorId(1)!.Estado);
    }

    // ===================== Consultas y respaldo =====================

    [TestMethod]
    [DataRow(null, "2|3|1")]
    [DataRow((int)EstadoMeta.EnProgreso, "3")]
    [DataRow((int)EstadoMeta.Cumplida, "1")]
    [DataRow((int)EstadoMeta.Vencida, "2")]
    public void ObtenerMetasPorUsuario_FiltraPorEstadoYOrdenaPorFechaLimite(int? estado, string esperadas)
    {
        // Arrange: la meta 4 pertenece a otro usuario.
        DatosFicticios.GuardarMetas(Carpeta,
            DatosFicticios.Meta(1, -20, 20, actual: 10m, diaActualizacion: -5),
            DatosFicticios.Meta(2, -20, -1),
            DatosFicticios.Meta(3, -5, 10),
            DatosFicticios.Meta(4, -5, 5, idUsuario: 2));
        var controlador = CrearControlador();

        // Act
        List<MetaPersonal> metas = controlador.ObtenerMetasPorUsuario(1, (EstadoMeta?)estado);

        // Assert: se ordenan por fecha límite (vencida, en progreso y cumplida).
        Assert.AreEqual(esperadas, string.Join('|', metas.Select(m => m.Id)));
    }

    [TestMethod]
    [DataRow(0, null, "El usuario seleccionado no es válido.")]
    [DataRow(1, 9, "El estado seleccionado no es válido.")]
    public void ObtenerMetasPorUsuario_FiltroInvalido_LanzaExcepcion(int idUsuario, int? estado, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => controlador.ObtenerMetasPorUsuario(idUsuario, (EstadoMeta?)estado));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
    }

    [TestMethod]
    public void Constructor_ArchivoPrincipalDanado_RecuperaElRespaldoYBloqueaLosCambios()
    {
        // Arrange: el respaldo conserva la primera meta.
        var original = CrearControlador();
        Registrar(original);
        Registrar(original, descripcion: "Segunda");
        File.WriteAllText(ArchivoMetas, "[ dañado");

        // Act
        var recuperado = CrearControlador();

        // Assert
        Assert.IsTrue(recuperado.DatosRecuperadosDelRespaldo);
        Assert.AreEqual(1, recuperado.ObtenerMetasPorUsuario(1).Count);
        Assert.ThrowsExactly<InvalidOperationException>(() => recuperado.ActualizarProgreso(1, 75m));
        Assert.AreEqual(80m, recuperado.ObtenerMetaPorId(1)!.ValorActual);
    }
}
