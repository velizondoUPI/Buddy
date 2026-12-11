using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Tests.Infraestructura;
using Moq;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="EntrenadorController"/>: registro, consulta, actualización, cambio de contraseña,
/// validaciones, duplicados, cuentas de usuarios (con Moq), persistencia y manejo de errores.
/// Las pruebas que no tratan sobre el registro preparan los entrenadores directamente en el repositorio,
/// porque cada hash de contraseña requiere 600 000 iteraciones.
/// </summary>
[TestClass]
public sealed class EntrenadorControllerTests : PruebaConDatosTemporales
{
    private const string MensajeNombreUsuarioDuplicado = "El nombre de usuario ya está registrado.";
    private const string MensajeCorreoDuplicado = "El correo electrónico ya está registrado.";

    private Mock<ICuentasRegistradas> cuentasUsuarios = null!;

    private string ArchivoEntrenadores => Path.Combine(Carpeta, "entrenadores.json");

    [TestInitialize]
    public void CrearCuentasUsuarios() => cuentasUsuarios = new Mock<ICuentasRegistradas>();

    private EntrenadorController CrearControlador() =>
        new(new EntrenadorRepository(Carpeta), cuentasUsuarios.Object);

    // Guarda dos entrenadores ficticios: entrenador.1 y entrenador.2.
    private EntrenadorController CrearControladorConDosEntrenadores()
    {
        DatosFicticios.GuardarEntrenadores(
            Carpeta, DatosFicticios.EntrenadorFicticio(1), DatosFicticios.EntrenadorFicticio(2));
        return CrearControlador();
    }

    // ===================== Constructor y carga =====================

    [TestMethod]
    public void Constructor_DependenciasNulas_LanzaArgumentNullException()
    {
        // Arrange
        var repositorio = new EntrenadorRepository(Carpeta);

        // Act
        var sinRepositorio = Assert.ThrowsExactly<ArgumentNullException>(
            () => new EntrenadorController(null!, cuentasUsuarios.Object));
        var sinCuentas = Assert.ThrowsExactly<ArgumentNullException>(
            () => new EntrenadorController(repositorio, null!));

        // Assert
        Assert.AreEqual("repositorio", sinRepositorio.ParamName);
        Assert.AreEqual("cuentasUsuarios", sinCuentas.ParamName);
    }

    [TestMethod]
    public void Constructor_EntrenadoresGuardados_LosCargaYContinuaLaNumeracion()
    {
        // Arrange
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(4));

        // Act
        var controlador = CrearControlador();
        Entrenador nuevo = DatosFicticios.RegistrarEntrenador(controlador);

        // Assert
        Assert.AreEqual(5, nuevo.Id);
        CollectionAssert.AreEqual(new[] { 4, 5 }, CrearControlador().ObtenerEntrenadores().Select(e => e.Id).ToArray());
    }

    [TestMethod]
    public void Constructor_ArchivoPrincipalDanado_RecuperaElRespaldoYBloqueaLosCambios()
    {
        // Arrange: el segundo guardado deja en el respaldo la lista con un entrenador.
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1));
        DatosFicticios.GuardarEntrenadores(
            Carpeta, DatosFicticios.EntrenadorFicticio(1), DatosFicticios.EntrenadorFicticio(2));
        File.WriteAllText(ArchivoEntrenadores, "[ dañado");

        // Act
        var controlador = CrearControlador();

        // Assert
        Assert.IsTrue(controlador.DatosRecuperadosDelRespaldo);
        Assert.AreEqual(1, controlador.ObtenerEntrenadores().Single().Id);
        Assert.ThrowsExactly<InvalidOperationException>(
            () => DatosFicticios.ActualizarEntrenador(controlador, 1, nombre: "No Guardado"));
        Assert.AreEqual("Entrenador", controlador.ObtenerEntrenadorPorId(1)!.Nombre);
    }

    [TestMethod]
    public void Constructor_ArchivoYRespaldoDanados_LanzaInvalidOperationException()
    {
        // Arrange
        File.WriteAllText(ArchivoEntrenadores, "[ dañado");
        File.WriteAllText(ArchivoEntrenadores + ".bak", "");

        // Act y Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => CrearControlador());
    }

    // ===================== Registro =====================

    [TestMethod]
    public void RegistrarEntrenador_DatosValidos_NormalizaLosDatosYProtegeLaContrasena()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        Entrenador entrenador = controlador.RegistrarEntrenador(
            "  1-1111-1111  ", "  Ana  ", "  Ficticia  ", "   ", DatosFicticios.Nacimiento,
            "  ana@ejemplo.com  ", "  ana.entrena  ", "+506 8888-1234",
            DatosFicticios.Contrasena, DatosFicticios.Contrasena,
            TipoEntrenador.InstructorClasesGrupales, EspecialidadEntrenador.Yoga, "   ", 0);

        // Assert
        Assert.AreEqual(1, entrenador.Id);
        Assert.AreEqual("1-1111-1111", entrenador.Identificacion);
        Assert.AreEqual("Ana Ficticia", entrenador.NombreCompleto);
        Assert.IsNull(entrenador.SegundoApellido);
        Assert.AreEqual("ana@ejemplo.com", entrenador.CorreoElectronico);
        Assert.AreEqual("ana.entrena", entrenador.NombreUsuario);
        Assert.AreEqual("88881234", entrenador.Telefono);
        Assert.IsNull(entrenador.Certificaciones);
        Assert.AreEqual(Entrenador.RolEntrenador, entrenador.Rol);
        Assert.AreEqual(EstadoCuenta.Activo, entrenador.Estado);
        Assert.IsTrue(ServicioContrasenas.VerificarContrasena(
            DatosFicticios.Contrasena, entrenador.ContrasenaHash, entrenador.ContrasenaSalt));
        Assert.IsFalse(File.ReadAllText(ArchivoEntrenadores).Contains(DatosFicticios.Contrasena),
            "La contraseña no debe guardarse en texto plano.");
    }

    [TestMethod]
    [DataRow("", "Debe ingresar la identificación.")]
    [DataRow("   ", "Debe ingresar la identificación.")]
    [DataRow("1 1111 1111", "La identificación solo puede contener letras, números y guiones")]
    [DataRow("1-1111-1111*", "La identificación solo puede contener letras, números y guiones")]
    [DataRow("123456789012345678901", "La identificación solo puede contener letras, números y guiones")]
    public void RegistrarEntrenador_IdentificacionInvalida_LanzaExcepcion(string identificacion, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarEntrenador(controlador, identificacion));

        // Assert
        StringAssert.StartsWith(error.Message, mensaje);
        cuentasUsuarios.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow("nombre", "Debe ingresar el nombre.")]
    [DataRow("primerApellido", "Debe ingresar el primer apellido.")]
    [DataRow("correo", "Debe ingresar un correo electrónico.")]
    [DataRow("nombreUsuario", "Debe ingresar un nombre de usuario.")]
    [DataRow("telefono", "Debe ingresar el número de teléfono.")]
    public void RegistrarEntrenador_DatoPersonalVacio_LanzaExcepcion(string campo, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.RegistrarEntrenador(
            controlador,
            nombre: campo == "nombre" ? " " : "Entrenador",
            primerApellido: campo == "primerApellido" ? " " : "Ficticio",
            correo: campo == "correo" ? " " : "entrenador.uno@ejemplo.com",
            nombreUsuario: campo == "nombreUsuario" ? " " : "entrenador.uno",
            telefono: campo == "telefono" ? " " : "8888-1234"));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.AreEqual(0, controlador.ObtenerEntrenadores().Count);
    }

    [TestMethod]
    [DataRow("sin-arroba")]
    [DataRow("a@b@ejemplo.com")]
    [DataRow("Ana <ana@ejemplo.com>")]
    public void RegistrarEntrenador_CorreoConFormatoInvalido_LanzaExcepcion(string correo)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarEntrenador(controlador, correo: correo));

        // Assert
        Assert.AreEqual("Debe ingresar un correo electrónico válido.", error.Message);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    public void RegistrarEntrenador_FechaDeNacimientoNoAnteriorAHoy_LanzaExcepcion(int diasDesdeHoy)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.RegistrarEntrenador(
            controlador, fechaNacimiento: DateTime.Today.AddDays(diasDesdeHoy)));

        // Assert
        Assert.AreEqual("La fecha de nacimiento debe ser anterior a hoy.", error.Message);
    }

    [TestMethod]
    [DataRow("8888 1234")]
    [DataRow("1234")]
    [DataRow("8888-12345")]
    [DataRow("+507 8888-1234")]
    public void RegistrarEntrenador_TelefonoInvalido_LanzaExcepcion(string telefono)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarEntrenador(controlador, telefono: telefono));

        // Assert
        StringAssert.StartsWith(error.Message, "El teléfono debe tener 8 dígitos");
    }

    [TestMethod]
    [DataRow("", "", "La contraseña debe tener al menos 8 caracteres.")]
    [DataRow("Corta12", "Corta12", "La contraseña debe tener al menos 8 caracteres.")]
    [DataRow("Ficticia123", "ficticia123", "La confirmación no coincide con la contraseña.")]
    public void RegistrarEntrenador_ContrasenaInvalida_LanzaExcepcion(
        string contrasena, string confirmacion, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.RegistrarEntrenador(
            controlador, contrasena: contrasena, confirmacion: confirmacion));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
    }

    [TestMethod]
    [DataRow(null, 0, 3, "Debe seleccionar el tipo de entrenador.")]
    [DataRow(99, 0, 3, "Debe seleccionar el tipo de entrenador.")]
    [DataRow(0, null, 3, "Debe seleccionar una especialidad.")]
    [DataRow(0, 99, 3, "Debe seleccionar una especialidad.")]
    [DataRow(0, 0, -1, "Los años de experiencia deben ser un número entero mayor o igual a cero.")]
    public void RegistrarEntrenador_DatoProfesionalInvalido_LanzaExcepcion(
        int? tipo, int? especialidad, int aniosExperiencia, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.RegistrarEntrenador(
            controlador,
            tipo: (TipoEntrenador?)tipo,
            especialidad: (EspecialidadEntrenador?)especialidad,
            aniosExperiencia: aniosExperiencia));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
    }

    [TestMethod]
    [DataRow("ID-1")]
    [DataRow("id1")]
    [DataRow("  I-D-1  ")]
    public void RegistrarEntrenador_IdentificacionDuplicada_LanzaExcepcionSinConsultarLasCuentas(string identificacion)
    {
        // Arrange: la identificación se compara sin guiones ni mayúsculas.
        var controlador = CrearControladorConDosEntrenadores();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarEntrenador(controlador, identificacion));

        // Assert
        Assert.AreEqual("La identificación ya está registrada.", error.Message);
        cuentasUsuarios.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow("entrenador.1", "nuevo@ejemplo.com", MensajeNombreUsuarioDuplicado)]
    [DataRow("  ENTRENADOR.1  ", "nuevo@ejemplo.com", MensajeNombreUsuarioDuplicado)]
    [DataRow("nuevo", "entrenador1@ejemplo.com", MensajeCorreoDuplicado)]
    [DataRow("nuevo", "  ENTRENADOR1@EJEMPLO.COM  ", MensajeCorreoDuplicado)]
    public void RegistrarEntrenador_CuentaDuplicadaEntreEntrenadores_LanzaExcepcion(
        string nombreUsuario, string correo, string mensaje)
    {
        // Arrange
        var controlador = CrearControladorConDosEntrenadores();
        string huellaAntes = Huella(ArchivoEntrenadores);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.RegistrarEntrenador(
            controlador, nombreUsuario: nombreUsuario, correo: correo));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.AreEqual(2, controlador.ObtenerEntrenadores().Count);
        Assert.AreEqual(huellaAntes, Huella(ArchivoEntrenadores));
    }

    [TestMethod]
    public void RegistrarEntrenador_FallaElGuardado_NoQuedaEnMemoriaNiConsumeElId()
    {
        // Arrange
        var controlador = CrearControladorConDosEntrenadores();
        string huellaAntes = Huella(ArchivoEntrenadores);
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoEntrenadores, () => error = Assert.Throws<Exception>(
            () => DatosFicticios.RegistrarEntrenador(controlador)));

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.AreEqual(2, controlador.ObtenerEntrenadores().Count);
        Assert.IsNull(controlador.ObtenerEntrenadorPorId(3));
        Assert.AreEqual(huellaAntes, Huella(ArchivoEntrenadores));
    }

    // ===================== Cuentas de usuarios (Moq) =====================

    [TestMethod]
    public void RegistrarEntrenador_SinCoincidenciasEnUsuarios_ConsultaNombreYCorreoNormalizados()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        DatosFicticios.RegistrarEntrenador(
            controlador, nombreUsuario: "  entrenador.uno  ", correo: "  entrenador.uno@ejemplo.com  ");

        // Assert: el controlador consulta los datos ya recortados, una sola vez cada uno.
        cuentasUsuarios.Verify(c => c.ExisteNombreUsuario("entrenador.uno"), Times.Once);
        cuentasUsuarios.Verify(c => c.ExisteCorreo("entrenador.uno@ejemplo.com"), Times.Once);
        cuentasUsuarios.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void RegistrarEntrenador_NombreRegistradoComoUsuario_LanzaExcepcionSinConsultarElCorreo()
    {
        // Arrange
        cuentasUsuarios.Setup(c => c.ExisteNombreUsuario("ficticia.uno")).Returns(true);
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarEntrenador(controlador, nombreUsuario: "ficticia.uno"));

        // Assert
        Assert.AreEqual(MensajeNombreUsuarioDuplicado, error.Message);
        cuentasUsuarios.Verify(c => c.ExisteNombreUsuario("ficticia.uno"), Times.Once);
        cuentasUsuarios.Verify(c => c.ExisteCorreo(It.IsAny<string>()), Times.Never);
        Assert.IsFalse(File.Exists(ArchivoEntrenadores));
    }

    [TestMethod]
    public void RegistrarEntrenador_CorreoRegistradoComoUsuario_LanzaExcepcion()
    {
        // Arrange
        cuentasUsuarios.Setup(c => c.ExisteCorreo("uno@ejemplo.com")).Returns(true);
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarEntrenador(controlador, correo: "uno@ejemplo.com"));

        // Assert
        Assert.AreEqual(MensajeCorreoDuplicado, error.Message);
        cuentasUsuarios.Verify(c => c.ExisteCorreo("uno@ejemplo.com"), Times.Once);
        Assert.AreEqual(0, controlador.ObtenerEntrenadores().Count);
    }

    [TestMethod]
    public void RegistrarEntrenador_DuplicadoEntreEntrenadores_NoConsultaLasCuentasDeUsuarios()
    {
        // Arrange
        var controlador = CrearControladorConDosEntrenadores();

        // Act
        Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarEntrenador(controlador, nombreUsuario: "entrenador.1"));

        // Assert: la comprobación local evita la consulta externa.
        cuentasUsuarios.Verify(c => c.ExisteNombreUsuario(It.IsAny<string>()), Times.Never);
        cuentasUsuarios.Verify(c => c.ExisteCorreo(It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public void UsuarioController_ConEntrenadorController_NoPermiteUsarLaCuentaDeUnEntrenador()
    {
        // Arrange: integración real de ICuentasRegistradas entre ambos controladores.
        var entrenadores = CrearControladorConDosEntrenadores();
        var usuarios = new UsuarioController(new UsuarioRepository(Carpeta));
        usuarios.ConfigurarCuentasExternas(entrenadores);

        // Act
        var nombre = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarUsuario(usuarios, nombreUsuario: "Entrenador.1"));
        var correo = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarUsuario(usuarios, correo: "entrenador2@ejemplo.com"));

        // Assert
        Assert.AreEqual(MensajeNombreUsuarioDuplicado, nombre.Message);
        Assert.AreEqual(MensajeCorreoDuplicado, correo.Message);
        Assert.AreEqual(0, usuarios.ObtenerUsuarios().Count);
    }

    // ===================== Consultas =====================

    [TestMethod]
    [DataRow("entrenador.1", true)]
    [DataRow("  ENTRENADOR.2  ", true)]
    [DataRow("entrenador.3", false)]
    [DataRow("", false)]
    [DataRow("   ", false)]
    public void ExisteNombreUsuario_DevuelveSiEstaRegistrado(string nombreUsuario, bool esperado)
    {
        // Arrange
        var controlador = CrearControladorConDosEntrenadores();

        // Act
        bool existe = controlador.ExisteNombreUsuario(nombreUsuario);

        // Assert
        Assert.AreEqual(esperado, existe);
    }

    [TestMethod]
    [DataRow("entrenador1@ejemplo.com", true)]
    [DataRow("  ENTRENADOR2@EJEMPLO.COM  ", true)]
    [DataRow("entrenador3@ejemplo.com", false)]
    [DataRow("", false)]
    [DataRow("   ", false)]
    public void ExisteCorreo_DevuelveSiEstaRegistrado(string correo, bool esperado)
    {
        // Arrange
        var controlador = CrearControladorConDosEntrenadores();

        // Act
        bool existe = controlador.ExisteCorreo(correo);

        // Assert
        Assert.AreEqual(esperado, existe);
    }

    [TestMethod]
    public void ObtenerEntrenadorPorId_DevuelveElEntrenadorONull()
    {
        // Arrange
        var controlador = CrearControladorConDosEntrenadores();

        // Act
        Entrenador? existente = controlador.ObtenerEntrenadorPorId(2);
        Entrenador? inexistente = controlador.ObtenerEntrenadorPorId(99);

        // Assert
        Assert.AreEqual("entrenador.2", existente?.NombreUsuario);
        Assert.IsNull(inexistente);
    }

    [TestMethod]
    public void ObtenerEntrenadores_DevuelveUnaListaNueva()
    {
        // Arrange
        var controlador = CrearControladorConDosEntrenadores();

        // Act
        controlador.ObtenerEntrenadores().Clear();

        // Assert
        Assert.AreEqual(2, controlador.ObtenerEntrenadores().Count);
    }

    [TestMethod]
    [DataRow("88881234", "88881234")]
    [DataRow("8888-1234", "88881234")]
    [DataRow("  +506 8888-1234  ", "88881234")]
    [DataRow("+50688881234", "88881234")]
    [DataRow("8888 1234", null)]
    [DataRow("+1 8888-1234", null)]
    [DataRow("", null)]
    public void NormalizarTelefono_DevuelveOchoDigitosONull(string telefono, string? esperado)
    {
        // Act
        string? normalizado = EntrenadorController.NormalizarTelefono(telefono);

        // Assert
        Assert.AreEqual(esperado, normalizado);
    }

    [TestMethod]
    [DataRow("1-1111-1111", "111111111")]
    [DataRow("  ab-12-c  ", "AB12C")]
    public void NormalizarIdentificacion_QuitaGuionesYEspaciosYConvierteAMayusculas(string identificacion, string esperado)
    {
        // Act
        string normalizada = EntrenadorController.NormalizarIdentificacion(identificacion);

        // Assert
        Assert.AreEqual(esperado, normalizada);
    }

    // ===================== Actualización =====================

    [TestMethod]
    public void ActualizarEntrenador_DatosValidos_ConservaIdentificacionCredencialesYEstado()
    {
        // Arrange
        var controlador = CrearControladorConDosEntrenadores();
        controlador.CambiarContrasena(1, DatosFicticios.Contrasena, "Nueva12345", "Nueva12345");
        Entrenador antes = controlador.ObtenerEntrenadorPorId(1)!;

        // Act
        Entrenador actualizado = DatosFicticios.ActualizarEntrenador(
            controlador, 1, "  nuevo.usuario  ", "  nuevo@ejemplo.com  ", "+506 7777-0000", "  Nuevo  ",
            TipoEntrenador.InstructorClasesGrupales, aniosExperiencia: 10);

        // Assert
        Assert.AreEqual("Nuevo", actualizado.Nombre);
        Assert.AreEqual("nuevo.usuario", actualizado.NombreUsuario);
        Assert.AreEqual("nuevo@ejemplo.com", actualizado.CorreoElectronico);
        Assert.AreEqual("77770000", actualizado.Telefono);
        Assert.AreEqual(TipoEntrenador.InstructorClasesGrupales, actualizado.Tipo);
        Assert.AreEqual(10, actualizado.AniosExperiencia);
        Assert.AreEqual(antes.Identificacion, actualizado.Identificacion);
        Assert.AreEqual(antes.ContrasenaHash, actualizado.ContrasenaHash);
        Assert.AreEqual(antes.ContrasenaSalt, actualizado.ContrasenaSalt);
        Assert.AreEqual(antes.Estado, actualizado.Estado);
        Assert.AreEqual(1, actualizado.VersionSesion);
        Assert.AreEqual(antes.FechaRegistro, actualizado.FechaRegistro);
        Assert.AreEqual("entrenador.2", controlador.ObtenerEntrenadorPorId(2)!.NombreUsuario);
        Assert.AreEqual("Nuevo", CrearControlador().ObtenerEntrenadorPorId(1)!.Nombre);
    }

    [TestMethod]
    public void ActualizarEntrenador_ConservaSuPropioNombreYCorreo_SePermite()
    {
        // Arrange
        var controlador = CrearControladorConDosEntrenadores();

        // Act
        Entrenador actualizado = DatosFicticios.ActualizarEntrenador(
            controlador, 1, "ENTRENADOR.1", "ENTRENADOR1@EJEMPLO.COM", nombre: "Otro Nombre");

        // Assert
        Assert.AreEqual("ENTRENADOR.1", actualizado.NombreUsuario);
        Assert.AreEqual("Otro Nombre", controlador.ObtenerEntrenadorPorId(1)!.Nombre);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(99)]
    public void ActualizarEntrenador_EntrenadorInexistente_LanzaExcepcion(int id)
    {
        // Arrange
        var controlador = CrearControladorConDosEntrenadores();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.ActualizarEntrenador(controlador, id));

        // Assert
        Assert.AreEqual("El entrenador no existe.", error.Message);
    }

    [TestMethod]
    [DataRow("entrenador.2", "entrenador1@ejemplo.com", MensajeNombreUsuarioDuplicado)]
    [DataRow("entrenador.1", "  Entrenador2@Ejemplo.com  ", MensajeCorreoDuplicado)]
    public void ActualizarEntrenador_CuentaDeOtroEntrenador_LanzaExcepcionYConservaLosDatos(
        string nombreUsuario, string correo, string mensaje)
    {
        // Arrange
        var controlador = CrearControladorConDosEntrenadores();
        string huellaAntes = Huella(ArchivoEntrenadores);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.ActualizarEntrenador(controlador, 1, nombreUsuario, correo));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.AreEqual("entrenador.1", controlador.ObtenerEntrenadorPorId(1)!.NombreUsuario);
        Assert.AreEqual(huellaAntes, Huella(ArchivoEntrenadores));
    }

    [TestMethod]
    public void ActualizarEntrenador_NombreRegistradoComoUsuario_LanzaExcepcion()
    {
        // Arrange
        cuentasUsuarios.Setup(c => c.ExisteNombreUsuario("ficticia.uno")).Returns(true);
        var controlador = CrearControladorConDosEntrenadores();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.ActualizarEntrenador(controlador, 1, nombreUsuario: "ficticia.uno"));

        // Assert
        Assert.AreEqual(MensajeNombreUsuarioDuplicado, error.Message);
        cuentasUsuarios.Verify(c => c.ExisteNombreUsuario("ficticia.uno"), Times.Once);
        Assert.AreEqual("entrenador.1", controlador.ObtenerEntrenadorPorId(1)!.NombreUsuario);
    }

    [TestMethod]
    public void ActualizarEntrenador_DatoInvalido_LanzaExcepcionSinConsultarLasCuentas()
    {
        // Arrange
        var controlador = CrearControladorConDosEntrenadores();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.ActualizarEntrenador(controlador, 1, aniosExperiencia: -1));

        // Assert
        StringAssert.StartsWith(error.Message, "Los años de experiencia");
        cuentasUsuarios.VerifyNoOtherCalls();
        Assert.AreEqual(3, controlador.ObtenerEntrenadorPorId(1)!.AniosExperiencia);
    }

    [TestMethod]
    public void ActualizarEntrenador_FallaElGuardado_ConservaLosDatosAnteriores()
    {
        // Arrange
        var controlador = CrearControladorConDosEntrenadores();
        string huellaAntes = Huella(ArchivoEntrenadores);
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoEntrenadores, () => error = Assert.Throws<Exception>(
            () => DatosFicticios.ActualizarEntrenador(controlador, 1, nombre: "No Guardado")));

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.AreEqual("Entrenador", controlador.ObtenerEntrenadorPorId(1)!.Nombre);
        Assert.AreEqual(huellaAntes, Huella(ArchivoEntrenadores));
    }

    // ===================== Cambio de contraseña =====================

    [TestMethod]
    [DataRow(99, DatosFicticios.Contrasena, "Nueva12345", "Nueva12345", "El entrenador no existe.")]
    [DataRow(1, "", "Nueva12345", "Nueva12345", "Debe ingresar la contraseña actual.")]
    [DataRow(1, "Incorrecta1", "Nueva12345", "Nueva12345", "La contraseña actual no es correcta.")]
    [DataRow(1, DatosFicticios.Contrasena, "Corta12", "Corta12", "La contraseña debe tener al menos 8 caracteres.")]
    [DataRow(1, DatosFicticios.Contrasena, "Nueva12345", "Otra12345", "La confirmación no coincide con la contraseña.")]
    [DataRow(1, DatosFicticios.Contrasena, DatosFicticios.Contrasena, DatosFicticios.Contrasena,
        "La contraseña nueva debe ser distinta de la contraseña actual.")]
    public void CambiarContrasena_DatosInvalidos_LanzaExcepcionYConservaLaContrasena(
        int id, string actual, string nueva, string confirmacion, string mensaje)
    {
        // Arrange
        var controlador = CrearControladorConDosEntrenadores();
        string hashAntes = controlador.ObtenerEntrenadorPorId(1)!.ContrasenaHash;

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => controlador.CambiarContrasena(id, actual, nueva, confirmacion));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.AreEqual(hashAntes, controlador.ObtenerEntrenadorPorId(1)!.ContrasenaHash);
    }

    [TestMethod]
    public void CambiarContrasena_DatosValidos_GuardaUnHashYUnaSalNuevos()
    {
        // Arrange
        var controlador = CrearControladorConDosEntrenadores();
        Entrenador antes = controlador.ObtenerEntrenadorPorId(1)!;

        // Act
        controlador.CambiarContrasena(1, DatosFicticios.Contrasena, "Nueva12345", "Nueva12345");

        // Assert
        Entrenador guardado = CrearControlador().ObtenerEntrenadorPorId(1)!;
        Assert.AreNotEqual(antes.ContrasenaSalt, guardado.ContrasenaSalt);
        Assert.IsTrue(ServicioContrasenas.VerificarContrasena("Nueva12345", guardado.ContrasenaHash, guardado.ContrasenaSalt));
        Assert.IsFalse(ServicioContrasenas.VerificarContrasena(
            DatosFicticios.Contrasena, guardado.ContrasenaHash, guardado.ContrasenaSalt));
        Assert.AreEqual(antes.NombreUsuario, guardado.NombreUsuario);
    }

    // ===================== Copias del modelo =====================

    [TestMethod]
    public void ConContrasenaYConEstado_SoloCambianEsosDatosYLaVersionDeSesion()
    {
        // Arrange: un entrenador con todos los datos opcionales.
        Entrenador original = new(7, "ID-7", "Ana", "Uno", "Dos", DatosFicticios.Fecha(1990, 1, 1), "ana@ejemplo.com", "ana.uno",
            "88881234", "hash", "sal", TipoEntrenador.InstructorClasesGrupales, EspecialidadEntrenador.Spinning,
            "Certificación", 4, Entrenador.RolEntrenador, EstadoCuenta.Activo, DatosFicticios.Fecha(2026, 1, 1));

        // Act
        Entrenador copia = original.ConContrasena("hash2", "sal2").ConEstado(EstadoCuenta.Inactivo);

        // Assert
        Assert.AreEqual("hash2|sal2|Inactivo", $"{copia.ContrasenaHash}|{copia.ContrasenaSalt}|{copia.Estado}");
        Assert.AreEqual(2, copia.VersionSesion);
        Assert.AreEqual(Serializar(original).Replace("\"VersionSesion\":0", "\"VersionSesion\":4"),
            Serializar(copia.ConContrasena("hash", "sal").ConEstado(EstadoCuenta.Activo)));
        Assert.AreEqual(EstadoCuenta.Activo, original.Estado);

        static string Serializar(Entrenador entrenador) => System.Text.Json.JsonSerializer.Serialize(entrenador);
    }
}
