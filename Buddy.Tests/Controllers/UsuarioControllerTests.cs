using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Tests.Infraestructura;
using Moq;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="UsuarioController"/>: registro, consulta, actualización, validaciones,
/// duplicados, cuentas externas (con Moq), persistencia y manejo de errores.
/// Cada prueba usa un repositorio en su propia carpeta temporal y datos ficticios.
/// </summary>
[TestClass]
public sealed class UsuarioControllerTests : PruebaConDatosTemporales
{
    private const string MensajeNombreUsuarioDuplicado = "El nombre de usuario ya está registrado.";
    private const string MensajeCorreoDuplicado = "El correo electrónico ya está registrado.";

    private const string MensajePeso = "El peso debe ser mayor que 0 y menor o igual a 700 kilogramos.";
    private const string MensajeAltura = "La altura debe estar entre 1,00 y 2,50 metros. Por ejemplo: 1,75.";

    private string ArchivoUsuarios => Path.Combine(Carpeta, "usuarios.json");

    private UsuarioController CrearControlador() => new(new UsuarioRepository(Carpeta));

    // ===================== Constructor y carga =====================

    [TestMethod]
    public void Constructor_RepositorioNulo_LanzaArgumentNullException()
    {
        // Act
        var error = Assert.ThrowsExactly<ArgumentNullException>(() => new UsuarioController(null!));

        // Assert
        Assert.AreEqual("repositorio", error.ParamName);
    }

    [TestMethod]
    public void Constructor_CarpetaNueva_NoTieneUsuariosNiCreaArchivos()
    {
        // Act
        var controlador = CrearControlador();

        // Assert
        Assert.AreEqual(0, controlador.ObtenerUsuarios().Count);
        Assert.AreEqual(0, Directory.GetFiles(Carpeta).Length);
    }

    [TestMethod]
    public void Constructor_UsuariosGuardados_LosCargaYContinuaLaNumeracion()
    {
        // Arrange
        var original = CrearControlador();
        DatosFicticios.RegistrarUsuario(original);
        DatosFicticios.ActualizarUsuario(original, 1, nombre: "Nombre Guardado");

        // Act
        var reiniciado = CrearControlador();
        Usuario nuevo = DatosFicticios.RegistrarUsuario(reiniciado, "ficticio.dos", "dos@ejemplo.com");

        // Assert
        Assert.AreEqual("Nombre Guardado", reiniciado.ObtenerUsuarios()[0].Nombre);
        Assert.AreEqual(2, nuevo.Id);
    }

    [TestMethod]
    public void Constructor_ArchivoPrincipalDanado_RecuperaElRespaldoYBloqueaLosCambios()
    {
        // Arrange: el segundo guardado deja en el respaldo la lista con el primer usuario.
        var original = CrearControlador();
        DatosFicticios.RegistrarUsuario(original);
        DatosFicticios.RegistrarUsuario(original, "ficticio.dos", "dos@ejemplo.com");
        File.WriteAllText(ArchivoUsuarios, "[ dañado");
        string huellaAntes = Huella(ArchivoUsuarios);

        // Act
        var repositorio = new UsuarioRepository(Carpeta);
        var recuperado = new UsuarioController(repositorio);

        // Assert
        Assert.IsTrue(repositorio.DatosRecuperadosDelRespaldo);
        Assert.AreEqual("ficticia.uno", recuperado.ObtenerUsuarios().Single().NombreUsuario);
        var errorRegistro = Assert.ThrowsExactly<InvalidOperationException>(
            () => DatosFicticios.RegistrarUsuario(recuperado, "ficticio.tres", "tres@ejemplo.com"));
        StringAssert.Contains(errorRegistro.Message, "copia de respaldo");
        Assert.ThrowsExactly<InvalidOperationException>(
            () => DatosFicticios.ActualizarUsuario(recuperado, 1, nombre: "No Guardado"));
        Assert.AreEqual("Persona Ficticia", recuperado.ObtenerUsuarios().Single().Nombre);
        Assert.AreEqual(huellaAntes, Huella(ArchivoUsuarios));
    }

    [TestMethod]
    public void Constructor_ArchivoYRespaldoDanados_LanzaInvalidOperationException()
    {
        // Arrange
        Directory.CreateDirectory(Carpeta);
        File.WriteAllText(ArchivoUsuarios, "[ dañado");
        File.WriteAllText(ArchivoUsuarios + ".bak", "");

        // Act y Assert
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => CrearControlador());
        StringAssert.Contains(error.Message, "No se pudieron recuperar los usuarios");
    }

    // ===================== Registro =====================

    [TestMethod]
    public void RegistrarUsuario_DatosValidos_AsignaIdYEliminaEspaciosSobrantes()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        Usuario usuario = DatosFicticios.RegistrarUsuario(
            controlador, "  ficticia.uno  ", "  uno@ejemplo.com  ", "  Persona Uno  ", pesoKg: 62.5m, alturaMetros: 1.70m);

        // Assert
        Assert.AreEqual(1, usuario.Id);
        Assert.AreEqual("Persona Uno", usuario.Nombre);
        Assert.AreEqual("ficticia.uno", usuario.NombreUsuario);
        Assert.AreEqual("uno@ejemplo.com", usuario.CorreoElectronico);
        Assert.AreEqual(DatosFicticios.Nacimiento, usuario.FechaNacimiento);
        Assert.AreEqual(62.5m, usuario.PesoKg);
        Assert.AreEqual(1.70m, usuario.AlturaMetros);
    }

    [TestMethod]
    public void RegistrarUsuario_VariosUsuarios_AsignaIdsConsecutivosYLosGuardaEnLaCarpetaIndicada()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        DatosFicticios.RegistrarUsuario(controlador, "ficticia.uno", "uno@ejemplo.com");
        DatosFicticios.RegistrarUsuario(controlador, "ficticio.dos", "dos@ejemplo.com");
        DatosFicticios.RegistrarUsuario(controlador, "ficticia.tres", "tres@ejemplo.com");

        // Assert
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, controlador.ObtenerUsuarios().Select(u => u.Id).ToArray());
        CollectionAssert.AreEquivalent(new[] { "usuarios.json", "usuarios.json.bak" },
            Directory.GetFiles(Carpeta).Select(Path.GetFileName).ToArray());
        CollectionAssert.AreEqual(new[] { "ficticia.uno", "ficticio.dos", "ficticia.tres" },
            new UsuarioRepository(Carpeta).CargarUsuarios().Select(u => u.NombreUsuario).ToArray());
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void RegistrarUsuario_CorreoVacio_LanzaExcepcion(string correo)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarUsuario(controlador, correo: correo));

        // Assert
        Assert.AreEqual("Debe ingresar un correo electrónico.", error.Message);
    }

    [TestMethod]
    [DataRow("sin-arroba")]
    [DataRow("a@b@ejemplo.com")]
    [DataRow("@ejemplo.com")]
    [DataRow("persona@")]
    [DataRow("Persona <persona@ejemplo.com>")]
    public void RegistrarUsuario_CorreoConFormatoInvalido_LanzaExcepcion(string correo)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarUsuario(controlador, correo: correo));

        // Assert
        Assert.AreEqual("Debe ingresar un correo electrónico válido.", error.Message);
        Assert.AreEqual(0, controlador.ObtenerUsuarios().Count);
    }

    [TestMethod]
    [DataRow("ficticia.uno")]
    [DataRow("FICTICIA.UNO")]
    [DataRow("  Ficticia.Uno  ")]
    public void RegistrarUsuario_NombreUsuarioDuplicado_LanzaExcepcion(string nombreUsuario)
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarUsuario(controlador, nombreUsuario, "otro@ejemplo.com"));

        // Assert
        Assert.AreEqual(MensajeNombreUsuarioDuplicado, error.Message);
    }

    [TestMethod]
    [DataRow("uno@ejemplo.com")]
    [DataRow("UNO@EJEMPLO.COM")]
    [DataRow("  Uno@Ejemplo.com  ")]
    public void RegistrarUsuario_CorreoDuplicado_LanzaExcepcion(string correo)
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarUsuario(controlador, "otro", correo));

        // Assert
        Assert.AreEqual(MensajeCorreoDuplicado, error.Message);
    }

    [TestMethod]
    public void RegistrarUsuario_DatosRechazados_NoModificaLaMemoriaNiElArchivo()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);
        string huellaAntes = Huella(ArchivoUsuarios);

        // Act
        Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarUsuario(controlador, "ficticia.uno", "otro@ejemplo.com"));

        // Assert
        Assert.AreEqual(1, controlador.ObtenerUsuarios().Count);
        Assert.AreEqual(huellaAntes, Huella(ArchivoUsuarios));
        Assert.AreEqual(2, DatosFicticios.RegistrarUsuario(controlador, "ficticio.dos", "dos@ejemplo.com").Id);
    }

    [TestMethod]
    [DataRow(" ", "ficticia.uno", "El nombre es obligatorio.")]
    [DataRow("Persona Ficticia", " ", "El nombre de usuario es obligatorio.")]
    public void RegistrarUsuario_DatoPersonalVacio_LanzaExcepcion(string nombre, string nombreUsuario, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarUsuario(controlador, nombreUsuario, nombre: nombre));

        // Assert
        Assert.IsTrue(error.Message.StartsWith(mensaje, StringComparison.Ordinal), error.Message);
        Assert.AreEqual(0, controlador.ObtenerUsuarios().Count);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    public void RegistrarUsuario_FechaDeNacimientoNoAnteriorAHoy_LanzaExcepcion(int diasDesdeHoy)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.RegistrarUsuario(
            controlador, fechaNacimiento: DateTime.Today.AddDays(diasDesdeHoy)));

        // Assert
        Assert.IsTrue(error.Message.StartsWith("La fecha de nacimiento debe ser anterior a hoy.", StringComparison.Ordinal),
            error.Message);
    }

    [TestMethod]
    [DataRow(0.0, 1.65, MensajePeso)]
    [DataRow(-1.0, 1.65, MensajePeso)]
    [DataRow(700.01, 1.65, MensajePeso)]
    [DataRow(60.0, 0.0, MensajeAltura)]
    [DataRow(60.0, -1.65, MensajeAltura)]
    [DataRow(60.0, 0.99, MensajeAltura)]
    [DataRow(60.0, 2.51, MensajeAltura)]
    [DataRow(60.0, 175.0, MensajeAltura)]
    public void RegistrarUsuario_PesoOAlturaFueraDeLosLimites_LanzaExcepcion(
        double pesoKg, double alturaMetros, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.RegistrarUsuario(
            controlador, pesoKg: (decimal)pesoKg, alturaMetros: (decimal)alturaMetros));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.AreEqual(0, controlador.ObtenerUsuarios().Count);
    }

    [TestMethod]
    [DataRow(0.01, 1.00)]
    [DataRow(700.0, 2.50)]
    public void RegistrarYActualizarUsuario_PesoYAlturaEnLosLimites_SeAceptan(double pesoKg, double alturaMetros)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        Usuario registrado = DatosFicticios.RegistrarUsuario(
            controlador, pesoKg: (decimal)pesoKg, alturaMetros: (decimal)alturaMetros);
        DatosFicticios.ActualizarUsuario(controlador, 1, pesoKg: (decimal)pesoKg, alturaMetros: (decimal)alturaMetros);

        // Assert
        Assert.AreEqual((decimal)alturaMetros, registrado.AlturaMetros);
        Assert.AreEqual((decimal)pesoKg, controlador.ObtenerUsuarios().Single().PesoKg);
    }

    [TestMethod]
    public void UsuarioGuardadoConAlturaFueraDeLosLimites_SeCargaYPuedeCorregirse()
    {
        // Arrange: un dato histórico de 175 metros, anterior a la validación.
        new UsuarioRepository(Carpeta).GuardarUsuarios(
        [
            new Usuario(1, "Persona Ficticia", "ficticia.uno", DatosFicticios.Nacimiento, 60m, 175m, "uno@ejemplo.com"),
            new Usuario(2, "Otra Persona", "ficticio.dos", DatosFicticios.Nacimiento, 70m, 1.70m, "dos@ejemplo.com")
        ]);

        // Act
        var controlador = CrearControlador();
        decimal alturaCargada = controlador.ObtenerUsuarios()[0].AlturaMetros;
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.ActualizarUsuario(controlador, 1, alturaMetros: 175m));
        DatosFicticios.ActualizarUsuario(controlador, 1, alturaMetros: 1.75m);

        // Assert
        Assert.AreEqual(175m, alturaCargada);
        Assert.AreEqual(MensajeAltura, error.Message);
        CollectionAssert.AreEqual(new[] { 1.75m, 1.70m },
            CrearControlador().ObtenerUsuarios().Select(u => u.AlturaMetros).ToArray());
    }

    [TestMethod]
    public void RegistrarUsuario_FallaElGuardado_NoQuedaEnMemoriaNiConsumeElId()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);
        string huellaAntes = Huella(ArchivoUsuarios);
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoUsuarios, () => error = Assert.Throws<Exception>(
            () => DatosFicticios.RegistrarUsuario(controlador, "ficticio.dos", "dos@ejemplo.com")));

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.AreEqual(1, controlador.ObtenerUsuarios().Count);
        Assert.AreEqual(huellaAntes, Huella(ArchivoUsuarios));
        Assert.AreEqual(2, DatosFicticios.RegistrarUsuario(controlador, "ficticio.dos", "dos@ejemplo.com").Id);
    }

    // ===================== Cuentas externas (Moq) =====================

    [TestMethod]
    public void ConfigurarCuentasExternas_Nulo_LanzaArgumentNullException()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act y Assert
        Assert.ThrowsExactly<ArgumentNullException>(() => controlador.ConfigurarCuentasExternas(null!));
    }

    [TestMethod]
    public void RegistrarUsuario_SinCoincidenciasExternas_ConsultaNombreYCorreoYRegistra()
    {
        // Arrange
        var cuentas = new Mock<ICuentasRegistradas>();
        var controlador = CrearControlador();
        controlador.ConfigurarCuentasExternas(cuentas.Object);

        // Act
        Usuario usuario = DatosFicticios.RegistrarUsuario(controlador);

        // Assert
        Assert.AreEqual(1, usuario.Id);
        cuentas.Verify(c => c.ExisteNombreUsuario("ficticia.uno"), Times.Once);
        cuentas.Verify(c => c.ExisteCorreo("uno@ejemplo.com"), Times.Once);
        cuentas.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void RegistrarUsuario_NombreRegistradoEnCuentaExterna_LanzaExcepcionSinConsultarElCorreo()
    {
        // Arrange
        var cuentas = new Mock<ICuentasRegistradas>();
        cuentas.Setup(c => c.ExisteNombreUsuario("entrenador.ficticio")).Returns(true);
        var controlador = CrearControlador();
        controlador.ConfigurarCuentasExternas(cuentas.Object);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarUsuario(controlador, "entrenador.ficticio"));

        // Assert
        Assert.AreEqual(MensajeNombreUsuarioDuplicado, error.Message);
        cuentas.Verify(c => c.ExisteNombreUsuario("entrenador.ficticio"), Times.Once);
        cuentas.Verify(c => c.ExisteCorreo(It.IsAny<string>()), Times.Never);
        Assert.IsFalse(File.Exists(ArchivoUsuarios));
    }

    [TestMethod]
    public void RegistrarUsuario_CorreoRegistradoEnCuentaExterna_LanzaExcepcionYNoGuarda()
    {
        // Arrange
        var cuentas = new Mock<ICuentasRegistradas>();
        cuentas.Setup(c => c.ExisteCorreo("entrenador@ejemplo.com")).Returns(true);
        var controlador = CrearControlador();
        controlador.ConfigurarCuentasExternas(cuentas.Object);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarUsuario(controlador, correo: "  entrenador@ejemplo.com  "));

        // Assert: el correo llega a la cuenta externa sin espacios.
        Assert.AreEqual(MensajeCorreoDuplicado, error.Message);
        cuentas.Verify(c => c.ExisteNombreUsuario("ficticia.uno"), Times.Once);
        cuentas.Verify(c => c.ExisteCorreo("entrenador@ejemplo.com"), Times.Once);
        Assert.AreEqual(0, controlador.ObtenerUsuarios().Count);
        Assert.IsFalse(File.Exists(ArchivoUsuarios));
    }

    [TestMethod]
    public void RegistrarUsuario_DuplicadoLocal_NoConsultaLasCuentasExternas()
    {
        // Arrange
        var cuentas = new Mock<ICuentasRegistradas>();
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);
        controlador.ConfigurarCuentasExternas(cuentas.Object);

        // Act
        Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarUsuario(controlador, "ficticia.uno", "otro@ejemplo.com"));

        // Assert
        cuentas.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void ActualizarUsuario_CorreoRegistradoEnCuentaExterna_LanzaExcepcionYConservaLosDatos()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);
        var cuentas = new Mock<ICuentasRegistradas>();
        cuentas.Setup(c => c.ExisteCorreo("entrenador@ejemplo.com")).Returns(true);
        controlador.ConfigurarCuentasExternas(cuentas.Object);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.ActualizarUsuario(controlador, 1, correo: "entrenador@ejemplo.com"));

        // Assert
        Assert.AreEqual(MensajeCorreoDuplicado, error.Message);
        cuentas.Verify(c => c.ExisteCorreo("entrenador@ejemplo.com"), Times.Once);
        Assert.AreEqual("uno@ejemplo.com", controlador.ObtenerUsuarios().Single().CorreoElectronico);
    }

    // ===================== Consultas =====================

    [TestMethod]
    [DataRow("ficticia.uno", true)]
    [DataRow("  FICTICIA.UNO  ", true)]
    [DataRow("otro", false)]
    [DataRow("", false)]
    [DataRow("   ", false)]
    public void ExisteNombreUsuario_DevuelveSiEstaRegistrado(string nombreUsuario, bool esperado)
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);

        // Act
        bool existe = controlador.ExisteNombreUsuario(nombreUsuario);

        // Assert
        Assert.AreEqual(esperado, existe);
    }

    [TestMethod]
    [DataRow("uno@ejemplo.com", true)]
    [DataRow("  UNO@EJEMPLO.COM  ", true)]
    [DataRow("otro@ejemplo.com", false)]
    [DataRow("", false)]
    [DataRow("   ", false)]
    public void ExisteCorreo_DevuelveSiEstaRegistrado(string correo, bool esperado)
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);

        // Act
        bool existe = controlador.ExisteCorreo(correo);

        // Assert
        Assert.AreEqual(esperado, existe);
    }

    [TestMethod]
    public void ExisteCorreo_UsuarioGuardadoSinCorreo_LoIgnora()
    {
        // Arrange: un JSON anterior puede contener usuarios sin correo.
        Directory.CreateDirectory(Carpeta);
        File.WriteAllText(ArchivoUsuarios,
            """[ { "Id": 1, "Nombre": "Sin Correo", "NombreUsuario": "sin.correo", "FechaNacimiento": "1990-01-01T00:00:00", "PesoKg": 70, "AlturaMetros": 1.7 } ]""");
        var controlador = CrearControlador();

        // Act
        bool existe = controlador.ExisteCorreo("uno@ejemplo.com");
        Usuario nuevo = DatosFicticios.RegistrarUsuario(controlador);

        // Assert
        Assert.IsFalse(existe);
        Assert.IsNull(controlador.ObtenerUsuarios()[0].CorreoElectronico);
        Assert.AreEqual(2, nuevo.Id);
    }

    [TestMethod]
    public void ObtenerUsuarios_DevuelveUnaListaNueva()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);

        // Act
        List<Usuario> usuarios = controlador.ObtenerUsuarios();
        usuarios.Clear();

        // Assert
        Assert.AreEqual(1, controlador.ObtenerUsuarios().Count);
    }

    // ===================== Actualización =====================

    [TestMethod]
    public void ActualizarUsuario_DatosValidos_ActualizaSoloAlUsuarioIndicadoYLoGuarda()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);
        DatosFicticios.RegistrarUsuario(controlador, "ficticio.dos", "dos@ejemplo.com");

        // Act
        DatosFicticios.ActualizarUsuario(controlador, 1, "  nuevo.usuario  ", "  nuevo@ejemplo.com  ", "  Nombre Nuevo  ",
            pesoKg: 62.5m, alturaMetros: 1.66m);

        // Assert
        Usuario actualizado = controlador.ObtenerUsuarios()[0];
        Assert.AreEqual(1, actualizado.Id);
        Assert.AreEqual("Nombre Nuevo", actualizado.Nombre);
        Assert.AreEqual("nuevo.usuario", actualizado.NombreUsuario);
        Assert.AreEqual("nuevo@ejemplo.com", actualizado.CorreoElectronico);
        Assert.AreEqual(62.5m, actualizado.PesoKg);
        Assert.AreEqual(1.66m, actualizado.AlturaMetros);
        Assert.AreEqual("ficticio.dos", controlador.ObtenerUsuarios()[1].NombreUsuario);
        Assert.AreEqual("Nombre Nuevo", new UsuarioRepository(Carpeta).CargarUsuarios()[0].Nombre);
    }

    [TestMethod]
    public void ActualizarUsuario_ConservaSuPropioNombreYCorreo_SePermite()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);

        // Act: cambiar solo mayúsculas no es un duplicado consigo mismo.
        DatosFicticios.ActualizarUsuario(controlador, 1, "FICTICIA.UNO", "UNO@EJEMPLO.COM", "Otro Nombre");

        // Assert
        Usuario usuario = controlador.ObtenerUsuarios().Single();
        Assert.AreEqual("FICTICIA.UNO", usuario.NombreUsuario);
        Assert.AreEqual("Otro Nombre", usuario.Nombre);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(99)]
    public void ActualizarUsuario_UsuarioInexistente_LanzaExcepcion(int id)
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.ActualizarUsuario(controlador, id));

        // Assert
        Assert.AreEqual("El usuario no existe.", error.Message);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void ActualizarUsuario_CorreoVacio_LanzaExcepcion(string correo)
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.ActualizarUsuario(controlador, 1, correo: correo));

        // Assert
        Assert.AreEqual("El correo es obligatorio.", error.Message);
    }

    [TestMethod]
    [DataRow("sin-arroba")]
    [DataRow("a@b@ejemplo.com")]
    [DataRow("Persona <persona@ejemplo.com>")]
    public void ActualizarUsuario_CorreoConFormatoInvalido_LanzaExcepcion(string correo)
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.ActualizarUsuario(controlador, 1, correo: correo));

        // Assert
        Assert.AreEqual("El correo electrónico no es válido.", error.Message);
        Assert.AreEqual("uno@ejemplo.com", controlador.ObtenerUsuarios().Single().CorreoElectronico);
    }

    [TestMethod]
    [DataRow("ficticio.dos")]
    [DataRow("  FICTICIO.DOS  ")]
    public void ActualizarUsuario_NombreUsuarioDeOtroUsuario_LanzaExcepcion(string nombreUsuario)
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);
        DatosFicticios.RegistrarUsuario(controlador, "ficticio.dos", "dos@ejemplo.com");
        string huellaAntes = Huella(ArchivoUsuarios);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.ActualizarUsuario(controlador, 1, nombreUsuario));

        // Assert
        Assert.AreEqual(MensajeNombreUsuarioDuplicado, error.Message);
        Assert.AreEqual("ficticia.uno", controlador.ObtenerUsuarios()[0].NombreUsuario);
        Assert.AreEqual(huellaAntes, Huella(ArchivoUsuarios));
    }

    [TestMethod]
    [DataRow("dos@ejemplo.com")]
    [DataRow("  DOS@EJEMPLO.COM  ")]
    public void ActualizarUsuario_CorreoDeOtroUsuario_LanzaExcepcion(string correo)
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);
        DatosFicticios.RegistrarUsuario(controlador, "ficticio.dos", "dos@ejemplo.com");

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.ActualizarUsuario(controlador, 1, correo: correo));

        // Assert
        Assert.AreEqual(MensajeCorreoDuplicado, error.Message);
        Assert.AreEqual("uno@ejemplo.com", controlador.ObtenerUsuarios()[0].CorreoElectronico);
    }

    [TestMethod]
    [DataRow(0.0, 1.65, MensajePeso)]
    [DataRow(700.01, 1.65, MensajePeso)]
    [DataRow(60.0, 0.99, MensajeAltura)]
    [DataRow(60.0, 175.0, MensajeAltura)]
    public void ActualizarUsuario_PesoOAlturaFueraDeLosLimites_LanzaExcepcionYConservaLosDatos(
        double pesoKg, double alturaMetros, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.ActualizarUsuario(
            controlador, 1, pesoKg: (decimal)pesoKg, alturaMetros: (decimal)alturaMetros));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.AreEqual(60m, controlador.ObtenerUsuarios().Single().PesoKg);
        Assert.AreEqual(1.65m, controlador.ObtenerUsuarios().Single().AlturaMetros);
    }

    [TestMethod]
    public void ActualizarUsuario_FallaElGuardado_ConservaLosDatosAnteriores()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarUsuario(controlador);
        string huellaAntes = Huella(ArchivoUsuarios);
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoUsuarios, () => error = Assert.Throws<Exception>(
            () => DatosFicticios.ActualizarUsuario(controlador, 1, nombre: "No Guardado")));

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.AreEqual("Persona Ficticia", controlador.ObtenerUsuarios().Single().Nombre);
        Assert.AreEqual(huellaAntes, Huella(ArchivoUsuarios));
    }
}
