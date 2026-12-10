using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Servicios;
using Buddy.Tests.Infraestructura;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="CuentaController"/>: administrador inicial, inicio de sesión de los tres roles,
/// contraseñas guardadas como hash, cuentas de socios vinculadas por ID, operaciones reservadas al
/// administrador, activación y desactivación, nombres de usuario únicos, persistencia y respaldos.
/// Se usa <see cref="ContextoBuddy"/> para probar las mismas conexiones que usa Buddy.Web.
/// </summary>
[TestClass]
public sealed class CuentaControllerTests : PruebaConDatosTemporales
{
    private const string Administrador = "admin.buddy";
    private const string ClaveAdministrador = "Administrador1";
    private const string ClaveSocio = "SocioBuddy1";

    private static readonly SesionIniciada SesionAdministrador = new(1, RolAcceso.Administrador, Administrador);
    private static readonly SesionIniciada SesionSocio = new(1, RolAcceso.Usuario, "Socio");

    private string ArchivoCuentas => Path.Combine(Carpeta, "cuentas_acceso.json");

    // Socios 1 ("ficticia.uno") y 2 ("ficticio.dos"); entrenador 1 activo y entrenador 2 inactivo.
    [TestInitialize]
    public void PrepararDatos()
    {
        DatosFicticios.UsuariosRegistrados(Carpeta);
        DatosFicticios.GuardarEntrenadores(Carpeta,
            DatosFicticios.EntrenadorFicticio(1),
            DatosFicticios.EntrenadorFicticio(2, estado: EstadoCuenta.Inactivo));
    }

    private ContextoBuddy CrearContexto() => new(Carpeta, () => true);

    // Contexto con el administrador creado y, si se indica, la cuenta del socio 1.
    private ContextoBuddy CrearContextoConCuentas(bool conSocio = true)
    {
        ContextoBuddy contexto = CrearContexto();
        contexto.Cuentas.CrearAdministradorInicial(Administrador, ClaveAdministrador, ClaveAdministrador);

        if (conSocio)
            contexto.Cuentas.CrearCuentaUsuario(SesionAdministrador, 1, ClaveSocio, ClaveSocio);

        return contexto;
    }

    // ===================== Administrador inicial =====================

    [TestMethod]
    public void CrearAdministradorInicial_DatosValidos_GuardaSoloElHashYNoPermiteOtro()
    {
        // Arrange
        ContextoBuddy contexto = CrearContexto();
        bool antes = contexto.Cuentas.HayAdministrador();

        // Act
        contexto.Cuentas.CrearAdministradorInicial($"  {Administrador}  ", ClaveAdministrador, ClaveAdministrador);
        var segundo = Assert.ThrowsExactly<InvalidOperationException>(
            () => contexto.Cuentas.CrearAdministradorInicial("otro.admin", ClaveAdministrador, ClaveAdministrador));

        // Assert
        string json = File.ReadAllText(ArchivoCuentas);
        Assert.IsFalse(antes);
        Assert.IsTrue(contexto.Cuentas.HayAdministrador());
        Assert.AreEqual("Ya existe una cuenta de administrador.", segundo.Message);
        StringAssert.Contains(json, $"\"{Administrador}\"");
        StringAssert.Contains(json, "ContrasenaHash");
        Assert.IsFalse(json.Contains(ClaveAdministrador), "La contraseña no debe guardarse en texto plano.");
    }

    [TestMethod]
    [DataRow("", ClaveAdministrador, ClaveAdministrador, "Debe ingresar el nombre de usuario.")]
    [DataRow("admin", "Corta1", "Corta1", "La contraseña debe tener al menos 8 caracteres.")]
    [DataRow("admin", ClaveAdministrador, "OtraClave1", "La confirmación no coincide con la contraseña.")]
    [DataRow("FICTICIA.UNO", ClaveAdministrador, ClaveAdministrador, "El nombre de usuario ya está registrado.")]
    [DataRow("entrenador.1", ClaveAdministrador, ClaveAdministrador, "El nombre de usuario ya está registrado.")]
    public void CrearAdministradorInicial_DatosInvalidos_NoLoCrea(
        string nombreUsuario, string contrasena, string confirmacion, string mensaje)
    {
        // Arrange
        ContextoBuddy contexto = CrearContexto();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => contexto.Cuentas.CrearAdministradorInicial(nombreUsuario, contrasena, confirmacion));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.IsFalse(contexto.Cuentas.HayAdministrador());
        Assert.IsFalse(File.Exists(ArchivoCuentas));
    }

    // ===================== Inicio de sesión =====================

    [TestMethod]
    public void IniciarSesion_CadaRol_IdentificaLaSesionPorRolEId()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConCuentas();

        // Act
        SesionIniciada? administrador = contexto.Cuentas.IniciarSesion("ADMIN.BUDDY", ClaveAdministrador);
        SesionIniciada? entrenador = contexto.Cuentas.IniciarSesion("entrenador.1", DatosFicticios.Contrasena);
        SesionIniciada? socio = contexto.Cuentas.IniciarSesion(" ficticia.uno ", ClaveSocio);

        // Assert
        Assert.AreEqual(new SesionIniciada(1, RolAcceso.Administrador, Administrador), administrador);
        Assert.AreEqual(new SesionIniciada(1, RolAcceso.Entrenador, "Entrenador Ficticio"), entrenador);
        Assert.AreEqual(1, socio?.IdPersona);
        Assert.AreEqual(RolAcceso.Usuario, socio?.Rol);
        Assert.IsFalse(string.IsNullOrWhiteSpace(socio?.Nombre));
    }

    [TestMethod]
    [DataRow(Administrador, "ClaveIncorrecta1")]
    [DataRow("desconocido", ClaveAdministrador)]
    [DataRow("", ClaveAdministrador)]
    [DataRow(Administrador, "")]
    [DataRow("entrenador.2", DatosFicticios.Contrasena)]
    [DataRow("ficticio.dos", ClaveSocio)]
    public void IniciarSesion_CredencialesInvalidasOCuentaInactiva_DevuelveNull(string nombreUsuario, string contrasena)
    {
        // Arrange: el entrenador 2 está inactivo y el socio 2 no tiene cuenta.
        ContextoBuddy contexto = CrearContextoConCuentas();

        // Act y Assert
        Assert.IsNull(contexto.Cuentas.IniciarSesion(nombreUsuario, contrasena));
    }

    [TestMethod]
    public void CuentaDeSocio_SeVinculaPorId_SigueFuncionandoSiCambiaSuNombreDeUsuario()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConCuentas();

        // Act
        DatosFicticios.ActualizarUsuario(contexto.Usuarios, 1, nombreUsuario: "socia.nueva", correo: "socia.nueva@ejemplo.com");

        // Assert
        Assert.AreEqual(1, contexto.Cuentas.IniciarSesion("socia.nueva", ClaveSocio)?.IdPersona);
        Assert.IsNull(contexto.Cuentas.IniciarSesion("ficticia.uno", ClaveSocio));
        Assert.IsFalse(File.ReadAllText(ArchivoCuentas).Contains("ficticia.uno"));
    }

    // ===================== Sesiones activas =====================

    [TestMethod]
    [DataRow(RolAcceso.Administrador, 1, true)]
    [DataRow(RolAcceso.Administrador, 99, false)]
    [DataRow(RolAcceso.Entrenador, 1, true)]
    [DataRow(RolAcceso.Entrenador, 2, false)]
    [DataRow(RolAcceso.Usuario, 1, true)]
    [DataRow(RolAcceso.Usuario, 2, false)]
    [DataRow(RolAcceso.Usuario, 99, false)]
    public void EstaActiva_CompruebaQueLaPersonaExistaYSuCuentaEsteActiva(RolAcceso rol, int idPersona, bool esperado)
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConCuentas();

        // Act y Assert
        Assert.AreEqual(esperado, contexto.Cuentas.EstaActiva(new SesionIniciada(idPersona, rol, "Sesión")));
    }

    // ===================== Cuentas de socios =====================

    [TestMethod]
    public void OperacionesDeAdministracion_SinUnAdministradorActivo_LanzanUnauthorizedAccessException()
    {
        // Arrange: un entrenador, un socio y un administrador que no existe.
        ContextoBuddy contexto = CrearContextoConCuentas();
        SesionIniciada[] sesiones =
        [
            new(1, RolAcceso.Entrenador, "Entrenador"),
            SesionSocio,
            new(99, RolAcceso.Administrador, "Eliminado")
        ];

        foreach (SesionIniciada sesion in sesiones)
        {
            Action[] operaciones =
            [
                () => contexto.Cuentas.CrearCuentaUsuario(sesion, 2, ClaveSocio, ClaveSocio),
                () => contexto.Cuentas.RestablecerContrasenaUsuario(sesion, 1, "NuevaClave1", "NuevaClave1"),
                () => contexto.Cuentas.DesactivarCuentaUsuario(sesion, 1),
                () => contexto.Cuentas.ActivarCuentaUsuario(sesion, 1)
            ];

            // Act y Assert
            foreach (Action operacion in operaciones)
                Assert.AreEqual(CuentaController.MensajeSinPermiso,
                    Assert.ThrowsExactly<UnauthorizedAccessException>(operacion).Message, sesion.ToString());
        }

        Assert.AreEqual(EstadoCuenta.Activo, contexto.Cuentas.ObtenerEstadoCuentaUsuario(1));
        Assert.IsNull(contexto.Cuentas.ObtenerEstadoCuentaUsuario(2));
    }

    [TestMethod]
    [DataRow(99, "El usuario seleccionado no existe.")]
    [DataRow(1, "El usuario ya tiene una cuenta de acceso.")]
    public void CrearCuentaUsuario_SocioInexistenteOConCuenta_LanzaArgumentException(int idUsuario, string mensaje)
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConCuentas();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => contexto.Cuentas.CrearCuentaUsuario(SesionAdministrador, idUsuario, ClaveSocio, ClaveSocio));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
    }

    [TestMethod]
    public void RestablecerContrasenaUsuario_ReemplazaLaContrasenaAnterior()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConCuentas();

        // Act
        contexto.Cuentas.RestablecerContrasenaUsuario(SesionAdministrador, 1, "NuevaClave1", "NuevaClave1");
        var sinCuenta = Assert.ThrowsExactly<ArgumentException>(
            () => contexto.Cuentas.RestablecerContrasenaUsuario(SesionAdministrador, 2, "NuevaClave1", "NuevaClave1"));

        // Assert
        Assert.IsNull(contexto.Cuentas.IniciarSesion("ficticia.uno", ClaveSocio));
        Assert.AreEqual(1, contexto.Cuentas.IniciarSesion("ficticia.uno", "NuevaClave1")?.IdPersona);
        Assert.AreEqual("El usuario no tiene una cuenta de acceso.", sinCuenta.Message);
    }

    [TestMethod]
    public void DesactivarYActivarCuentaUsuario_ControlaElAccesoYLasSesionesAbiertas()
    {
        // Arrange: el socio ya tenía una sesión iniciada.
        ContextoBuddy contexto = CrearContextoConCuentas();
        SesionIniciada sesionAbierta = contexto.Cuentas.IniciarSesion("ficticia.uno", ClaveSocio)!;

        // Act
        contexto.Cuentas.DesactivarCuentaUsuario(SesionAdministrador, 1);
        bool activaTrasDesactivar = contexto.Cuentas.EstaActiva(sesionAbierta);
        SesionIniciada? inicioTrasDesactivar = contexto.Cuentas.IniciarSesion("ficticia.uno", ClaveSocio);
        EstadoCuenta? estado = contexto.Cuentas.ObtenerEstadoCuentaUsuario(1);
        contexto.Cuentas.ActivarCuentaUsuario(SesionAdministrador, 1);

        // Assert
        Assert.IsFalse(activaTrasDesactivar);
        Assert.IsNull(inicioTrasDesactivar);
        Assert.AreEqual(EstadoCuenta.Inactivo, estado);
        Assert.IsTrue(contexto.Cuentas.EstaActiva(sesionAbierta));
        Assert.IsNotNull(contexto.Cuentas.IniciarSesion("ficticia.uno", ClaveSocio));
    }

    // ===================== Nombres de usuario únicos =====================

    [TestMethod]
    public void NombreDelAdministrador_NoSePuedeUsarEnRegistrosNiActualizaciones()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConCuentas(conSocio: false);

        // Act
        Exception[] errores =
        [
            Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.RegistrarUsuario(
                contexto.Usuarios, nombreUsuario: "Admin.Buddy", correo: "nuevo@ejemplo.com")),
            Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.ActualizarUsuario(
                contexto.Usuarios, 1, nombreUsuario: Administrador, correo: "nuevo@ejemplo.com")),
            Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.RegistrarEntrenador(
                contexto.Entrenadores, identificacion: "3-3333-3333", nombreUsuario: Administrador,
                correo: "nuevo.entrenador@ejemplo.com"))
        ];

        // Assert
        Assert.IsTrue(errores.All(e => e.Message == "El nombre de usuario ya está registrado."));
        Assert.HasCount(2, contexto.Usuarios.ObtenerUsuarios());
        Assert.HasCount(2, contexto.Entrenadores.ObtenerEntrenadores());
    }

    // ===================== Persistencia y respaldos =====================

    [TestMethod]
    public void Cuentas_SeConservanAlCrearOtroContexto()
    {
        // Arrange
        CrearContextoConCuentas();

        // Act
        ContextoBuddy recargado = CrearContexto();

        // Assert
        Assert.IsTrue(recargado.Cuentas.HayAdministrador());
        Assert.IsNotNull(recargado.Cuentas.IniciarSesion(Administrador, ClaveAdministrador));
        Assert.IsNotNull(recargado.Cuentas.IniciarSesion("ficticia.uno", ClaveSocio));
    }

    [TestMethod]
    public void Constructor_CuentasRepetidasEnElArchivo_LanzaInvalidOperationException()
    {
        // Arrange
        new CuentaAccesoRepository(Carpeta).GuardarCuentas(
        [
            new CuentaAcceso(1, RolAcceso.Usuario, null, 1, "hash", "sal", EstadoCuenta.Activo, DateTime.Today),
            new CuentaAcceso(2, RolAcceso.Usuario, null, 1, "hash", "sal", EstadoCuenta.Activo, DateTime.Today)
        ]);

        // Act
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => CrearContexto());

        // Assert
        Assert.AreEqual("El archivo de cuentas de acceso contiene cuentas repetidas.", error.Message);
    }

    [TestMethod]
    public void Constructor_ArchivoPrincipalDanado_PermiteIniciarSesionPeroNoModificar()
    {
        // Arrange: crear la cuenta del socio genera el respaldo con el administrador.
        CrearContextoConCuentas();
        File.WriteAllText(ArchivoCuentas, "[ dañado");

        // Act
        ContextoBuddy contexto = CrearContexto();

        // Assert
        Assert.IsTrue(contexto.Cuentas.DatosRecuperadosDelRespaldo);
        Assert.IsNotNull(contexto.Cuentas.IniciarSesion(Administrador, ClaveAdministrador));
        Assert.ThrowsExactly<InvalidOperationException>(
            () => contexto.Cuentas.CrearCuentaUsuario(SesionAdministrador, 2, ClaveSocio, ClaveSocio));
        CollectionAssert.Contains(contexto.ObtenerModulosRecuperados().ToList(), "Cuentas de acceso");
    }

    // ===================== Modelo =====================

    [TestMethod]
    [DataRow(RolAcceso.Administrador, null, null)]
    [DataRow(RolAcceso.Administrador, "admin", 1)]
    [DataRow(RolAcceso.Usuario, null, null)]
    [DataRow(RolAcceso.Usuario, "socio", 1)]
    [DataRow(RolAcceso.Entrenador, "entrenador", null)]
    public void CuentaAcceso_DatosQueNoCorrespondenAlRol_LanzaArgumentException(RolAcceso rol, string? nombreUsuario, int? idUsuario)
    {
        // Act y Assert
        Assert.ThrowsExactly<ArgumentException>(() => new CuentaAcceso(
            1, rol, nombreUsuario, idUsuario, "hash", "sal", EstadoCuenta.Activo, DateTime.Today));
    }
}
