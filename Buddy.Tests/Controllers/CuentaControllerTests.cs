using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Servicios;
using Buddy.Tests.Infraestructura;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="CuentaController"/>: administrador inicial, inicio de sesión de los tres roles,
/// contraseñas guardadas como hash, cuentas de socios vinculadas por ID, mantenimiento de las cuentas de
/// socios y entrenadores reservado al administrador, activación y desactivación, conservación de los datos,
/// invalidación de las sesiones anteriores, protección del administrador, nombres de usuario únicos,
/// persistencia y respaldos.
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
                () => contexto.Cuentas.ActivarCuentaUsuario(sesion, 1),
                () => contexto.Cuentas.RestablecerContrasenaEntrenador(sesion, 1, "NuevaClave1", "NuevaClave1"),
                () => contexto.Cuentas.DesactivarCuentaEntrenador(sesion, 1),
                () => contexto.Cuentas.ActivarCuentaEntrenador(sesion, 2)
            ];

            // Act y Assert
            foreach (Action operacion in operaciones)
                Assert.AreEqual(CuentaController.MensajeSinPermiso,
                    Assert.ThrowsExactly<UnauthorizedAccessException>(operacion).Message, sesion.ToString());
        }

        Assert.AreEqual(EstadoCuenta.Activo, contexto.Cuentas.ObtenerEstadoCuentaUsuario(1));
        Assert.IsNull(contexto.Cuentas.ObtenerEstadoCuentaUsuario(2));
        Assert.AreEqual(EstadoCuenta.Activo, contexto.Entrenadores.ObtenerEntrenadorPorId(1)!.Estado);
        Assert.AreEqual(EstadoCuenta.Inactivo, contexto.Entrenadores.ObtenerEntrenadorPorId(2)!.Estado);
        Assert.IsNotNull(contexto.Cuentas.IniciarSesion("entrenador.1", DatosFicticios.Contrasena));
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
        Assert.IsFalse(contexto.Cuentas.EstaActiva(sesionAbierta));
        Assert.IsTrue(contexto.Cuentas.EstaActiva(contexto.Cuentas.IniciarSesion("ficticia.uno", ClaveSocio)!));
    }

    // ===================== Cuentas de entrenadores =====================

    [TestMethod]
    public void RestablecerContrasenaEntrenador_ReemplazaLaAnteriorConUnHashNuevoYPersiste()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConCuentas(conSocio: false);
        Entrenador antes = contexto.Entrenadores.ObtenerEntrenadorPorId(1)!;

        // Act
        contexto.Cuentas.RestablecerContrasenaEntrenador(SesionAdministrador, 1, "NuevaClave1", "NuevaClave1");

        // Assert
        ContextoBuddy recargado = CrearContexto();
        Entrenador guardado = recargado.Entrenadores.ObtenerEntrenadorPorId(1)!;
        Assert.IsNull(recargado.Cuentas.IniciarSesion("entrenador.1", DatosFicticios.Contrasena));
        Assert.AreEqual(1, recargado.Cuentas.IniciarSesion("entrenador.1", "NuevaClave1")?.IdPersona);
        Assert.AreNotEqual(antes.ContrasenaHash, guardado.ContrasenaHash);
        Assert.AreNotEqual(antes.ContrasenaSalt, guardado.ContrasenaSalt);
        Assert.IsFalse(File.ReadAllText(Path.Combine(Carpeta, "entrenadores.json")).Contains("NuevaClave1"));
    }

    [TestMethod]
    [DataRow(99, "NuevaClave1", "NuevaClave1", "El entrenador no existe.")]
    [DataRow(1, "", "", "La contraseña debe tener al menos 8 caracteres.")]
    [DataRow(1, "Corta12", "Corta12", "La contraseña debe tener al menos 8 caracteres.")]
    [DataRow(1, "NuevaClave1", "nuevaclave1", "La confirmación no coincide con la contraseña.")]
    public void RestablecerContrasenaEntrenador_DatosInvalidos_ConservaLaAnterior(
        int id, string contrasena, string confirmacion, string mensaje)
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConCuentas(conSocio: false);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => contexto.Cuentas.RestablecerContrasenaEntrenador(SesionAdministrador, id, contrasena, confirmacion));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.IsNotNull(contexto.Cuentas.IniciarSesion("entrenador.1", DatosFicticios.Contrasena));
    }

    [TestMethod]
    public void RestablecerContrasenaEntrenador_CuentaInactiva_NoLaReactiva()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConCuentas(conSocio: false);

        // Act
        contexto.Cuentas.RestablecerContrasenaEntrenador(SesionAdministrador, 2, "NuevaClave1", "NuevaClave1");

        // Assert
        Assert.AreEqual(EstadoCuenta.Inactivo, contexto.Entrenadores.ObtenerEntrenadorPorId(2)!.Estado);
        Assert.IsNull(contexto.Cuentas.IniciarSesion("entrenador.2", "NuevaClave1"));
    }

    [TestMethod]
    public void DesactivarYActivarCuentaEntrenador_ControlaElAccesoLasSesionesAbiertasYPersiste()
    {
        // Arrange: el entrenador ya tenía una sesión iniciada.
        ContextoBuddy contexto = CrearContextoConCuentas(conSocio: false);
        SesionIniciada sesionAbierta = contexto.Cuentas.IniciarSesion("entrenador.1", DatosFicticios.Contrasena)!;

        // Act
        contexto.Cuentas.DesactivarCuentaEntrenador(SesionAdministrador, 1);
        ContextoBuddy desactivado = CrearContexto();
        contexto.Cuentas.ActivarCuentaEntrenador(SesionAdministrador, 1);
        ContextoBuddy reactivado = CrearContexto();

        // Assert: la sesión anterior no recupera el acceso al reactivar la cuenta ni al reiniciar.
        Assert.IsFalse(desactivado.Cuentas.EstaActiva(sesionAbierta));
        Assert.IsNull(desactivado.Cuentas.IniciarSesion("entrenador.1", DatosFicticios.Contrasena));
        Assert.IsFalse(reactivado.Cuentas.EstaActiva(sesionAbierta));
        Assert.IsTrue(reactivado.Cuentas.EstaActiva(
            reactivado.Cuentas.IniciarSesion("entrenador.1", DatosFicticios.Contrasena)!));
    }

    [TestMethod]
    public void CambiarEstadoCuentaEntrenador_InexistenteOConElMismoEstado_NoGuardaCambios()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConCuentas(conSocio: false);
        string archivo = Path.Combine(Carpeta, "entrenadores.json");
        string huella = Huella(archivo);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => contexto.Cuentas.DesactivarCuentaEntrenador(SesionAdministrador, 99));
        contexto.Cuentas.ActivarCuentaEntrenador(SesionAdministrador, 1);
        contexto.Cuentas.DesactivarCuentaEntrenador(SesionAdministrador, 2);

        // Assert
        Assert.AreEqual("El entrenador no existe.", error.Message);
        Assert.AreEqual(huella, Huella(archivo));
        Assert.IsFalse(File.Exists(archivo + ".bak"));
    }

    [TestMethod]
    public void MantenimientoDeEntrenadores_FallaElGuardado_NadaCambia()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConCuentas(conSocio: false);

        // Act
        ConArchivoDeSoloLectura(Path.Combine(Carpeta, "entrenadores.json"), () =>
        {
            Assert.ThrowsExactly<UnauthorizedAccessException>(
                () => contexto.Cuentas.DesactivarCuentaEntrenador(SesionAdministrador, 1));
            Assert.ThrowsExactly<UnauthorizedAccessException>(
                () => contexto.Cuentas.RestablecerContrasenaEntrenador(SesionAdministrador, 1, "NuevaClave1", "NuevaClave1"));
        });

        // Assert
        Assert.AreEqual(EstadoCuenta.Activo, contexto.Entrenadores.ObtenerEntrenadorPorId(1)!.Estado);
        Assert.IsNotNull(contexto.Cuentas.IniciarSesion("entrenador.1", DatosFicticios.Contrasena));
    }

    [TestMethod]
    public void MantenimientoDeEntrenadores_DatosDelRespaldo_SeRechaza()
    {
        // Arrange: el cambio de estado crea el respaldo, que conserva al entrenador activo.
        string archivo = Path.Combine(Carpeta, "entrenadores.json");
        CrearContextoConCuentas(conSocio: false).Cuentas.DesactivarCuentaEntrenador(SesionAdministrador, 1);
        File.WriteAllText(archivo, "[ dañado");

        // Act
        ContextoBuddy recuperado = CrearContexto();

        // Assert
        Assert.IsTrue(recuperado.Entrenadores.DatosRecuperadosDelRespaldo);
        Assert.ThrowsExactly<InvalidOperationException>(
            () => recuperado.Cuentas.DesactivarCuentaEntrenador(SesionAdministrador, 1));
        Assert.ThrowsExactly<InvalidOperationException>(
            () => recuperado.Cuentas.RestablecerContrasenaEntrenador(SesionAdministrador, 1, "NuevaClave1", "NuevaClave1"));
        Assert.AreEqual("[ dañado", File.ReadAllText(archivo));
    }

    // ===================== Versión de sesión =====================

    [TestMethod]
    public void RestablecerContrasenas_InvalidanSoloLasSesionesDeEsaCuenta()
    {
        // Arrange: todos tienen una sesión abierta.
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1), DatosFicticios.EntrenadorFicticio(2));
        ContextoBuddy contexto = CrearContextoConCuentas();
        contexto.Cuentas.CrearCuentaUsuario(SesionAdministrador, 2, ClaveSocio, ClaveSocio);
        SesionIniciada socio = contexto.Cuentas.IniciarSesion("ficticia.uno", ClaveSocio)!;
        SesionIniciada otroSocio = contexto.Cuentas.IniciarSesion("ficticio.dos", ClaveSocio)!;
        SesionIniciada entrenador = contexto.Cuentas.IniciarSesion("entrenador.1", DatosFicticios.Contrasena)!;
        SesionIniciada otroEntrenador = contexto.Cuentas.IniciarSesion("entrenador.2", DatosFicticios.Contrasena)!;

        // Act
        contexto.Cuentas.RestablecerContrasenaUsuario(SesionAdministrador, 1, "NuevaClave1", "NuevaClave1");
        bool entrenadorSigueActivo = contexto.Cuentas.EstaActiva(entrenador);
        contexto.Cuentas.RestablecerContrasenaEntrenador(SesionAdministrador, 1, "NuevaClave1", "NuevaClave1");

        // Assert: el resultado es el mismo después de reiniciar la aplicación.
        Assert.IsTrue(entrenadorSigueActivo);
        foreach (ContextoBuddy actual in new[] { contexto, CrearContexto() })
        {
            Assert.IsFalse(actual.Cuentas.EstaActiva(socio));
            Assert.IsFalse(actual.Cuentas.EstaActiva(entrenador));
            Assert.IsTrue(actual.Cuentas.EstaActiva(otroSocio));
            Assert.IsTrue(actual.Cuentas.EstaActiva(otroEntrenador));
            Assert.IsTrue(actual.Cuentas.EstaActiva(SesionAdministrador));
            Assert.IsTrue(actual.Cuentas.EstaActiva(actual.Cuentas.IniciarSesion("ficticia.uno", "NuevaClave1")!));
            Assert.IsTrue(actual.Cuentas.EstaActiva(actual.Cuentas.IniciarSesion("entrenador.1", "NuevaClave1")!));
        }
    }

    [TestMethod]
    public void CuentasGuardadasSinVersionDeSesion_SeCarganConLaVersionCeroYFuncionan()
    {
        // Arrange: archivos con el formato anterior, sin la propiedad VersionSesion.
        CrearContextoConCuentas();
        foreach (string archivo in new[] { ArchivoCuentas, Path.Combine(Carpeta, "entrenadores.json") })
        {
            string anterior = System.Text.RegularExpressions.Regex.Replace(
                File.ReadAllText(archivo), @",\s*""VersionSesion"": 0", string.Empty);
            Assert.IsFalse(anterior.Contains("VersionSesion"));
            File.WriteAllText(archivo, anterior);
        }

        // Act
        ContextoBuddy contexto = CrearContexto();
        SesionIniciada socio = contexto.Cuentas.IniciarSesion("ficticia.uno", ClaveSocio)!;
        SesionIniciada entrenador = contexto.Cuentas.IniciarSesion("entrenador.1", DatosFicticios.Contrasena)!;
        contexto.Cuentas.DesactivarCuentaUsuario(SesionAdministrador, 1);

        // Assert
        Assert.IsFalse(contexto.Cuentas.DatosRecuperadosDelRespaldo);
        Assert.IsFalse(contexto.Entrenadores.DatosRecuperadosDelRespaldo);
        Assert.AreEqual("0|0", $"{socio.Version}|{entrenador.Version}");
        Assert.IsTrue(contexto.Cuentas.EstaActiva(entrenador));
        Assert.IsFalse(contexto.Cuentas.EstaActiva(socio));
        StringAssert.Contains(File.ReadAllText(ArchivoCuentas), "\"VersionSesion\": 1");
    }

    [TestMethod]
    public void CuentaAccesoYEntrenador_VersionDeSesionNegativa_LanzaArgumentException()
    {
        // Act
        var cuenta = Assert.ThrowsExactly<ArgumentException>(() => new CuentaAcceso(
            1, RolAcceso.Usuario, null, 1, "hash", "sal", EstadoCuenta.Activo, DateTime.Today, -1));
        var entrenador = Assert.ThrowsExactly<ArgumentException>(() => new Entrenador(
            1, "ID-1", "Ana", "Uno", null, DatosFicticios.Nacimiento, "ana@ejemplo.com", "ana.uno", "88881234", "hash", "sal",
            TipoEntrenador.EntrenadorPersonal, EspecialidadEntrenador.EntrenamientoFuerza, null, 1,
            Entrenador.RolEntrenador, EstadoCuenta.Activo, DateTime.Today, -1));

        // Assert
        Assert.AreEqual("versionSesion|versionSesion", $"{cuenta.ParamName}|{entrenador.ParamName}");
    }

    // ===================== Protección del administrador y conservación de datos =====================

    [TestMethod]
    public void MantenimientoDeCuentas_MismoIdQueElAdministrador_NoAfectaSuCuenta()
    {
        // Arrange: el administrador, el socio y el entrenador tienen el ID 1.
        ContextoBuddy contexto = CrearContextoConCuentas();

        // Act
        contexto.Cuentas.RestablecerContrasenaUsuario(SesionAdministrador, 1, "NuevaClave1", "NuevaClave1");
        contexto.Cuentas.RestablecerContrasenaEntrenador(SesionAdministrador, 1, "NuevaClave1", "NuevaClave1");
        contexto.Cuentas.DesactivarCuentaUsuario(SesionAdministrador, 1);
        contexto.Cuentas.DesactivarCuentaEntrenador(SesionAdministrador, 1);

        // Assert
        Assert.IsTrue(contexto.Cuentas.EstaActiva(SesionAdministrador));
        Assert.AreEqual(SesionAdministrador, contexto.Cuentas.IniciarSesion(Administrador, ClaveAdministrador));
        Assert.IsNull(contexto.Cuentas.IniciarSesion(Administrador, "NuevaClave1"));
    }

    [TestMethod]
    public void DesactivarCuentas_ConservaTodosLosDatosYRegistrarUnPagoNoLasReactiva()
    {
        // Arrange: el entrenador 1 tiene una rutina asignada y el instructor 3, una clase.
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1),
            DatosFicticios.EntrenadorFicticio(3, TipoEntrenador.InstructorClasesGrupales));
        ContextoBuddy contexto = CrearContextoConCuentas();
        DateTime hoy = DateTime.Today;
        DatosFicticios.CrearRutina(contexto.Rutinas);
        contexto.NotificadorRutinas.AsignarRutina(1, 1, 1, hoy, hoy.AddDays(30), 1, null);
        contexto.RegistrosPeso.RegistrarPesoEntrenamiento(1, new DatosPesoEntrenamiento(1, 1, hoy.AddMinutes(1), 40m, 3, 10));
        DatosFicticios.RegistrarClase(contexto.Clases);
        contexto.Clases.AsignarInstructor(1, 3);
        contexto.NotificadorPagos.RegistrarPago(1, 20_000m, hoy, hoy);
        string[] datos = Directory.GetFiles(Carpeta)
            .Where(a => !Path.GetFileName(a).StartsWith("cuentas_acceso") && !Path.GetFileName(a).StartsWith("entrenadores"))
            .ToArray();
        string antes = Huellas();

        // Act
        contexto.Cuentas.DesactivarCuentaUsuario(SesionAdministrador, 1);
        contexto.Cuentas.DesactivarCuentaEntrenador(SesionAdministrador, 1);
        contexto.Cuentas.DesactivarCuentaEntrenador(SesionAdministrador, 3);
        string despues = Huellas();
        contexto.NotificadorPagos.RegistrarPago(1, 20_000m, hoy, contexto.Pagos.CalcularPeriodo(1, hoy).Inicio);

        // Assert
        Assert.IsGreaterThanOrEqualTo(6, datos.Length);
        Assert.AreEqual(antes, despues);
        Assert.HasCount(2, contexto.Pagos.ObtenerPagos(1));
        Assert.AreEqual(EstadoCuenta.Inactivo, contexto.Cuentas.ObtenerEstadoCuentaUsuario(1));
        Assert.AreEqual(3, contexto.Clases.ObtenerInstructorAsignado(1).Instructor?.Id);
        Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.CrearRutina(contexto.Rutinas, nombre: "Otra"));

        string Huellas() => string.Join('|', datos.Select(a => $"{Path.GetFileName(a)}:{Huella(a)}"));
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
