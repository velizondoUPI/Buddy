using System.Globalization;
using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Servicios;
using Buddy.Tests.Infraestructura;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="ResumenInicioController"/>: cálculo de los cuatro indicadores de cada rol,
/// aislamiento entre personas, registros que no se cuentan, datos vacíos, permisos, respaldos y
/// ausencia de cambios en los archivos. Se usa <see cref="ContextoBuddy"/> para probar las mismas
/// conexiones que usa Buddy.Web.
/// </summary>
[TestClass]
public sealed class ResumenInicioControllerTests : PruebaConDatosTemporales
{
    private const string Clave = "ClaveFicticia1";

    private static readonly DateTime Hoy = DatosFicticios.Fecha(2026, 6, 15);
    private static readonly SesionIniciada Administrador = new(1, RolAcceso.Administrador, "admin.buddy");
    private static readonly SesionIniciada Entrenador1 = new(1, RolAcceso.Entrenador, "Entrenador 1");
    private static readonly SesionIniciada Entrenador2 = new(2, RolAcceso.Entrenador, "Entrenador 2");
    private static readonly SesionIniciada Socio1 = new(1, RolAcceso.Usuario, "Socio 1");
    private static readonly SesionIniciada Socio2 = new(2, RolAcceso.Usuario, "Socio 2");

    private ContextoBuddy CrearContexto() => new(Carpeta, () => true);

    private ContextoBuddy CrearContextoConAdministrador()
    {
        ContextoBuddy contexto = CrearContexto();
        contexto.Cuentas.CrearAdministradorInicial("admin.buddy", Clave, Clave);
        return contexto;
    }

    private static AsignacionRutina Asignacion(int id, int socio, int entrenador, int rutina, int desde, int hasta) =>
        new(id, socio, entrenador, rutina, Hoy.AddDays(desde), Hoy.AddDays(hasta), 2, null, DatosFicticios.Fecha(2026, 1, 1));

    private static PagoMensualidad Pago(int id, int socio, decimal monto, DateTime fechaPago, DateTime inicio, DateTime vencimiento) =>
        new(id, socio, $"Socio {socio}", monto, fechaPago, inicio, vencimiento, fechaPago);

    private static ClaseGimnasio Clase(int id, string nombre, EstadoClase estado, int? instructor) =>
        new(id, nombre, "Clase ficticia.", [new HorarioClase(DiaSemana.Lunes, new TimeOnly(8, 0), new TimeOnly(9, 0))],
            10, Hoy, estado, instructor, instructor == null ? null : Hoy);

    private static InsigniaUsuario InsigniaDe(int id, int socio, int insignia, int meta) =>
        new(id, socio, insignia, meta, DateTime.Today.AddDays(-1));

    /// <summary>
    /// Gimnasio ficticio con datos de dos entrenadores y cuatro socios:
    /// <list type="bullet">
    /// <item>Socios: 1 y 2 con cuenta activa, 3 con la cuenta inactiva y 4 sin cuenta.</item>
    /// <item>Entrenadores: 1 y 2 activos y 3 inactivo.</item>
    /// <item>Rutinas: 1 "A", 2 "B" y 3 "Eliminada" del entrenador 1; 4 "C" del entrenador 2.</item>
    /// <item>Mensualidades: socio 1 al día, socio 2 por vencer, socio 3 atrasado y socio 4 sin pagos.</item>
    /// </list>
    /// </summary>
    private ContextoBuddy CrearGimnasio()
    {
        var usuarios = DatosFicticios.UsuariosRegistrados(Carpeta);
        DatosFicticios.RegistrarUsuario(usuarios, "ficticio.3", "f3@ejemplo.com");
        DatosFicticios.RegistrarUsuario(usuarios, "ficticio.4", "f4@ejemplo.com");
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1), DatosFicticios.EntrenadorFicticio(2),
            DatosFicticios.EntrenadorFicticio(3, estado: EstadoCuenta.Inactivo));

        DatosFicticios.GuardarAsignaciones(Carpeta,
            Asignacion(1, socio: 1, entrenador: 1, rutina: 1, -10, 20),   // Activa
            Asignacion(2, socio: 1, entrenador: 1, rutina: 2, -10, 20),   // Activa: mismo socio, otra rutina
            Asignacion(3, socio: 2, entrenador: 1, rutina: 1, -60, -1),   // Finalizada: historial
            Asignacion(4, socio: 3, entrenador: 1, rutina: 2, 1, 30),     // Programada: aún no comienza
            Asignacion(5, socio: 2, entrenador: 2, rutina: 4, 0, 30),     // Activa desde hoy
            Asignacion(6, socio: 1, entrenador: 2, rutina: 1, -3, 0));    // Activa hasta hoy: rutina 1 repetida del socio 1

        new ClaseRepository(Carpeta).GuardarClases(
        [
            Clase(1, "Yoga", EstadoClase.Activa, instructor: 1),
            Clase(2, "Spinning", EstadoClase.Activa, instructor: 1),
            Clase(3, "Zumba", EstadoClase.Inactiva, instructor: 1),
            Clase(4, "Pilates", EstadoClase.Activa, instructor: 2),
            Clase(5, "Boxeo", EstadoClase.Activa, instructor: null)
        ]);

        DatosFicticios.GuardarPagos(Carpeta,
            Pago(1, 1, 10_000m, DatosFicticios.Fecha(2026, 5, 31), DatosFicticios.Fecha(2026, 5, 31), Hoy.AddDays(20)),
            Pago(2, 2, 20_000.50m, DatosFicticios.Fecha(2026, 6, 1), DatosFicticios.Fecha(2026, 6, 1), Hoy.AddDays(3)),
            Pago(3, 3, 30_000m, DatosFicticios.Fecha(2026, 5, 10), DatosFicticios.Fecha(2026, 5, 10), Hoy.AddDays(-1)),
            Pago(4, 1, 15_000.25m, Hoy, Hoy.AddDays(21), Hoy.AddDays(50)),
            Pago(5, 3, 25_000m, DatosFicticios.Fecha(2025, 6, 10), DatosFicticios.Fecha(2025, 6, 10), DatosFicticios.Fecha(2025, 7, 9)));

        DatosFicticios.GuardarMetas(Carpeta,
            DatosFicticios.Meta(1, -20, 10, idUsuario: 1, actual: 10m, diaActualizacion: -5),   // Cumplida
            DatosFicticios.Meta(2, -20, 10, idUsuario: 1, actual: 12m, diaActualizacion: -2),   // Cumplida
            DatosFicticios.Meta(3, -20, -1, idUsuario: 1),                                      // Vencida
            DatosFicticios.Meta(4, -5, 10, idUsuario: 1, actual: 4m, diaActualizacion: -1),     // En progreso
            DatosFicticios.Meta(5, -20, 10, idUsuario: 2, actual: 10m, diaActualizacion: -3));  // Cumplida

        new InsigniaUsuarioRepository(Carpeta).GuardarInsignias(
        [
            InsigniaDe(1, 1, CatalogoInsignias.PrimerLogro, 1),
            InsigniaDe(2, 1, CatalogoInsignias.ObjetivoSuperado, 2),
            InsigniaDe(3, 1, CatalogoInsignias.ObjetivoPendiente, 3),   // Incumplimiento: no se cuenta
            InsigniaDe(4, 2, CatalogoInsignias.PrimerLogro, 5)
        ]);

        ContextoBuddy contexto = CrearContextoConAdministrador();
        foreach (int socio in new[] { 1, 2, 3 })
            contexto.Cuentas.CrearCuentaUsuario(Administrador, socio, Clave, Clave);
        contexto.Cuentas.DesactivarCuentaUsuario(Administrador, 3);

        DatosFicticios.CrearRutina(contexto.Rutinas, idEntrenador: 1, nombre: "A");
        DatosFicticios.CrearRutina(contexto.Rutinas, idEntrenador: 1, nombre: "B");
        DatosFicticios.CrearRutina(contexto.Rutinas, idEntrenador: 1, nombre: "Eliminada");
        DatosFicticios.CrearRutina(contexto.Rutinas, idEntrenador: 2, nombre: "C");
        contexto.Rutinas.EliminarRutina(3, 1);
        return contexto;
    }

    // ===================== Administrador =====================

    [TestMethod]
    public void Administrador_CalculaLosCuatroIndicadoresDelGimnasio()
    {
        // Act
        ResumenAdministrador r = CrearGimnasio().ResumenInicio.ObtenerResumenAdministrador(Administrador, Hoy);

        // Assert: socios 1 y 2 con cuenta activa; pendientes: socio 3 atrasado y socio 4 sin pagos
        // (el socio 2, por vencer, no cuenta); ingresos: pagos 2 y 4, con fecha de pago en junio de 2026.
        Assert.AreEqual(2, r.SociosActivos);
        Assert.AreEqual(2, r.EntrenadoresActivos);
        Assert.AreEqual(2, r.MensualidadesPendientes);
        Assert.AreEqual(35_000.75m, r.IngresosDelMes);
        Assert.IsEmpty(r.DatosDeRespaldo);
    }

    [TestMethod]
    [DataRow("2026-06-15", "35000.75")]   // Pagos 2 y 4: del 1 al 15 de junio
    [DataRow("2026-06-01", "20000.50")]   // Solo el pago del primer día; el de hoy (15) aún no ocurre
    [DataRow("2026-05-31", "40000")]      // Pagos 1 y 3 de mayo
    [DataRow("2025-06-30", "25000")]      // El mismo mes de otro año no se mezcla
    [DataRow("2026-07-20", "0")]          // Mes sin pagos
    public void Administrador_IngresosDelMes_SumaLosPagosDelPrimerDiaDelMesHastaHoy(string hoy, string ingresos)
    {
        // Arrange
        ContextoBuddy contexto = CrearGimnasio();
        DateTime dia = DateTime.Parse(hoy, CultureInfo.InvariantCulture);

        // Act
        ResumenAdministrador r = contexto.ResumenInicio.ObtenerResumenAdministrador(Administrador, dia.AddHours(18));

        // Assert: coincide con el reporte financiero del mismo período.
        Assert.AreEqual(decimal.Parse(ingresos, CultureInfo.InvariantCulture), r.IngresosDelMes);
        Assert.AreEqual(contexto.Reportes.ObtenerReporteFinanciero(
            Administrador, new DateTime(dia.Year, dia.Month, 1, 0, 0, 0, DateTimeKind.Unspecified), dia, dia).TotalIngresos,
            r.IngresosDelMes);
    }

    // ===================== Entrenador =====================

    [TestMethod]
    public void Entrenador_SoloCuentaSusPropiosDatos()
    {
        // Arrange
        ContextoBuddy contexto = CrearGimnasio();

        // Act
        ResumenEntrenador uno = contexto.ResumenInicio.ObtenerResumenEntrenador(Entrenador1, Hoy);
        ResumenEntrenador dos = contexto.ResumenInicio.ObtenerResumenEntrenador(Entrenador2, Hoy);

        // Assert: entrenador 1 → socio 1, rutinas A y B, asignaciones 1 y 2, clases Yoga y Spinning.
        Assert.AreEqual("1|2|2|2", $"{uno.SociosAsignados}|{uno.RutinasCreadasActivas}|{uno.AsignacionesActivas}|{uno.ClasesProgramadas}");
        // Entrenador 2 → socios 1 y 2, rutina C, asignaciones 5 y 6, clase Pilates.
        Assert.AreEqual("2|1|2|1", $"{dos.SociosAsignados}|{dos.RutinasCreadasActivas}|{dos.AsignacionesActivas}|{dos.ClasesProgramadas}");
        Assert.IsEmpty(uno.DatosDeRespaldo);
    }

    [TestMethod]
    public void Entrenador_SociosAsignados_CuentaUnaVezACadaSocioConAsignacionesActivas()
    {
        // Arrange
        ContextoBuddy contexto = CrearGimnasio();

        // Act
        ResumenEntrenador r = contexto.ResumenInicio.ObtenerResumenEntrenador(Entrenador1, Hoy);

        // Assert: el socio 1 tiene dos asignaciones activas y se cuenta una vez. El socio 2 solo tiene
        // una asignación finalizada y el socio 3 una programada: no se cuentan, aunque el entrenador
        // conserve el acceso a sus datos por el historial.
        Assert.AreEqual(1, r.SociosAsignados);
        Assert.IsTrue(contexto.ControlAcceso.PuedeAccederAUsuario(Entrenador1, 2));
        Assert.IsTrue(contexto.ControlAcceso.PuedeAccederAUsuario(Entrenador1, 3));
    }

    [TestMethod]
    public void Entrenador_AsignacionesActivas_DependenDelDiaDeLaConsulta()
    {
        // Arrange
        ContextoBuddy contexto = CrearGimnasio();

        // Act: el día 16 comienza la asignación 4 (socio 3) y ya terminó la 6.
        ResumenEntrenador uno = contexto.ResumenInicio.ObtenerResumenEntrenador(Entrenador1, Hoy.AddDays(1));
        ResumenEntrenador dos = contexto.ResumenInicio.ObtenerResumenEntrenador(Entrenador2, Hoy.AddDays(1));

        // Assert
        Assert.AreEqual("2|3", $"{uno.SociosAsignados}|{uno.AsignacionesActivas}");
        Assert.AreEqual("1|1", $"{dos.SociosAsignados}|{dos.AsignacionesActivas}");
    }

    // ===================== Socio =====================

    [TestMethod]
    public void Socio_SoloCuentaSusPropiosDatos()
    {
        // Arrange
        ContextoBuddy contexto = CrearGimnasio();

        // Act
        ResumenSocio uno = contexto.ResumenInicio.ObtenerResumenSocio(Socio1, Hoy);
        ResumenSocio dos = contexto.ResumenInicio.ObtenerResumenSocio(Socio2, Hoy);

        // Assert: socio 1 → rutinas 1 y 2 (la rutina 1 tiene dos asignaciones activas y se cuenta una vez),
        // metas 1 y 2, insignias de logro 1 y 4 del catálogo (no la de incumplimiento) y mensualidad al día.
        Assert.AreEqual("2|2|2|AlDia", $"{uno.RutinasActivas}|{uno.MetasAlcanzadas}|{uno.InsigniasObtenidas}|{uno.EstadoMensualidad}");
        // Socio 2 → rutina 4 (la asignación finalizada no cuenta), meta 5, una insignia y mensualidad por vencer.
        Assert.AreEqual("1|1|1|PorVencer", $"{dos.RutinasActivas}|{dos.MetasAlcanzadas}|{dos.InsigniasObtenidas}|{dos.EstadoMensualidad}");
        Assert.IsEmpty(uno.DatosDeRespaldo);
    }

    // ===================== Sin registros =====================

    [TestMethod]
    public void SinRegistros_LosTresResumenesDevuelvenCeros()
    {
        // Arrange: un socio con cuenta y un entrenador, sin ningún otro dato.
        DatosFicticios.UsuariosRegistrados(Carpeta);
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1));
        ContextoBuddy contexto = CrearContextoConAdministrador();
        contexto.Cuentas.CrearCuentaUsuario(Administrador, 1, Clave, Clave);

        // Act
        ResumenAdministrador administrador = contexto.ResumenInicio.ObtenerResumenAdministrador(Administrador, Hoy);
        ResumenEntrenador entrenador = contexto.ResumenInicio.ObtenerResumenEntrenador(Entrenador1, Hoy);
        ResumenSocio socio = contexto.ResumenInicio.ObtenerResumenSocio(Socio1, Hoy);

        // Assert: los dos socios registrados están sin pagos, por eso son mensualidades pendientes.
        Assert.AreEqual("1|1|2|0", $"{administrador.SociosActivos}|{administrador.EntrenadoresActivos}|" +
                                   $"{administrador.MensualidadesPendientes}|{administrador.IngresosDelMes}");
        Assert.AreEqual("0|0|0|0", $"{entrenador.SociosAsignados}|{entrenador.RutinasCreadasActivas}|" +
                                   $"{entrenador.AsignacionesActivas}|{entrenador.ClasesProgramadas}");
        Assert.AreEqual("0|0|0|SinPagos", $"{socio.RutinasActivas}|{socio.MetasAlcanzadas}|" +
                                          $"{socio.InsigniasObtenidas}|{socio.EstadoMensualidad}");
    }

    [TestMethod]
    public void SinSociosNiEntrenadores_ElResumenDelAdministradorDevuelveCeros()
    {
        // Act
        ResumenAdministrador r = CrearContextoConAdministrador().ResumenInicio.ObtenerResumenAdministrador(Administrador, Hoy);

        // Assert
        Assert.AreEqual(0, r.SociosActivos + r.EntrenadoresActivos + r.MensualidadesPendientes);
        Assert.AreEqual(0m, r.IngresosDelMes);
        Assert.IsEmpty(r.DatosDeRespaldo);
    }

    // ===================== Permisos =====================

    [TestMethod]
    public void CadaResumen_SoloLoObtieneUnaSesionActivaDelRolCorrespondiente()
    {
        // Arrange: el entrenador 3 y el socio 3 están inactivos; el socio 4 no tiene cuenta.
        ResumenInicioController resumen = CrearGimnasio().ResumenInicio;
        SesionIniciada[] noAdministradores = [Entrenador1, Socio1, new(99, RolAcceso.Administrador, "Inexistente")];
        SesionIniciada[] noEntrenadores = [Administrador, Socio1, new(3, RolAcceso.Entrenador, "Inactivo"),
                                           new(99, RolAcceso.Entrenador, "Inexistente")];
        SesionIniciada[] noSocios = [Administrador, Entrenador1, new(3, RolAcceso.Usuario, "Inactivo"),
                                     new(4, RolAcceso.Usuario, "Sin cuenta"), new(99, RolAcceso.Usuario, "Inexistente")];

        // Act y Assert
        foreach (SesionIniciada sesion in noAdministradores)
            Assert.AreEqual(CuentaController.MensajeSinPermiso, Assert.ThrowsExactly<UnauthorizedAccessException>(
                () => resumen.ObtenerResumenAdministrador(sesion, Hoy)).Message, sesion.Nombre);
        foreach (SesionIniciada sesion in noEntrenadores)
            Assert.AreEqual(CuentaController.MensajeSinPermiso, Assert.ThrowsExactly<UnauthorizedAccessException>(
                () => resumen.ObtenerResumenEntrenador(sesion, Hoy)).Message, sesion.Nombre);
        foreach (SesionIniciada sesion in noSocios)
            Assert.AreEqual(CuentaController.MensajeSinPermiso, Assert.ThrowsExactly<UnauthorizedAccessException>(
                () => resumen.ObtenerResumenSocio(sesion, Hoy)).Message, sesion.Nombre);

        Assert.ThrowsExactly<ArgumentNullException>(() => resumen.ObtenerResumenAdministrador(null!, Hoy));
        Assert.ThrowsExactly<ArgumentNullException>(() => resumen.ObtenerResumenEntrenador(null!, Hoy));
        Assert.ThrowsExactly<ArgumentNullException>(() => resumen.ObtenerResumenSocio(null!, Hoy));
    }

    [TestMethod]
    public void CuentaDesactivadaDespuesDeIniciarSesion_PierdeElAccesoAlResumen()
    {
        // Arrange
        ContextoBuddy contexto = CrearGimnasio();
        contexto.ResumenInicio.ObtenerResumenSocio(Socio2, Hoy);

        // Act
        contexto.Cuentas.DesactivarCuentaUsuario(Administrador, 2);

        // Assert
        Assert.ThrowsExactly<UnauthorizedAccessException>(() => contexto.ResumenInicio.ObtenerResumenSocio(Socio2, Hoy));
    }

    [TestMethod]
    public void Constructor_ControladorNulo_LanzaArgumentNullException()
    {
        // Arrange
        ContextoBuddy c = CrearContexto();

        // Act y Assert: cada dependencia es obligatoria.
        Assert.ThrowsExactly<ArgumentNullException>(() => new ResumenInicioController(
            null!, c.Reportes, c.Rutinas, c.Asignaciones, c.Clases, c.Metas, c.Insignias, c.Pagos));
        Assert.ThrowsExactly<ArgumentNullException>(() => new ResumenInicioController(
            c.Cuentas, null!, c.Rutinas, c.Asignaciones, c.Clases, c.Metas, c.Insignias, c.Pagos));
        Assert.ThrowsExactly<ArgumentNullException>(() => new ResumenInicioController(
            c.Cuentas, c.Reportes, null!, c.Asignaciones, c.Clases, c.Metas, c.Insignias, c.Pagos));
        Assert.ThrowsExactly<ArgumentNullException>(() => new ResumenInicioController(
            c.Cuentas, c.Reportes, c.Rutinas, null!, c.Clases, c.Metas, c.Insignias, c.Pagos));
        Assert.ThrowsExactly<ArgumentNullException>(() => new ResumenInicioController(
            c.Cuentas, c.Reportes, c.Rutinas, c.Asignaciones, null!, c.Metas, c.Insignias, c.Pagos));
        Assert.ThrowsExactly<ArgumentNullException>(() => new ResumenInicioController(
            c.Cuentas, c.Reportes, c.Rutinas, c.Asignaciones, c.Clases, null!, c.Insignias, c.Pagos));
        Assert.ThrowsExactly<ArgumentNullException>(() => new ResumenInicioController(
            c.Cuentas, c.Reportes, c.Rutinas, c.Asignaciones, c.Clases, c.Metas, null!, c.Pagos));
        Assert.ThrowsExactly<ArgumentNullException>(() => new ResumenInicioController(
            c.Cuentas, c.Reportes, c.Rutinas, c.Asignaciones, c.Clases, c.Metas, c.Insignias, null!));
    }

    // ===================== Solo lectura y respaldos =====================

    [TestMethod]
    public void Resumenes_NoCreanNiModificanArchivosNiOtorganInsignias()
    {
        // Arrange: el socio 1 tiene metas cumplidas y una vencida que, al evaluarse, darían insignias nuevas,
        // y el socio 3 está atrasado, lo que en Control de mensualidades generaría un aviso.
        ContextoBuddy contexto = CrearGimnasio();
        string antes = Huellas();

        // Act
        contexto.ResumenInicio.ObtenerResumenAdministrador(Administrador, Hoy);
        contexto.ResumenInicio.ObtenerResumenEntrenador(Entrenador1, Hoy);
        contexto.ResumenInicio.ObtenerResumenSocio(Socio1, Hoy);

        // Assert
        Assert.AreEqual(antes, Huellas());
        Assert.HasCount(3, contexto.Insignias.ObtenerInsigniasUsuario(1));
        Assert.IsEmpty(contexto.Notificaciones.ObtenerNotificacionesFinancieras());

        string Huellas() => string.Join('|', Directory.GetFiles(Carpeta).Order().Select(a => $"{Path.GetFileName(a)}:{Huella(a)}"));
    }

    [TestMethod]
    public void DatosDelRespaldo_SeCalculanEIndicanSuOrigenSegunElRol()
    {
        // Arrange: se dañan dos archivos principales que tienen una copia válida en el respaldo.
        CrearGimnasio();
        foreach (string archivo in new[] { "asignaciones_rutinas.json", "pagos_mensualidades.json" })
        {
            string ruta = Path.Combine(Carpeta, archivo);
            File.Copy(ruta, ruta + ".bak", overwrite: true);
            File.WriteAllText(ruta, "[ dañado");
        }
        ContextoBuddy contexto = CrearContexto();

        // Act
        ResumenAdministrador administrador = contexto.ResumenInicio.ObtenerResumenAdministrador(Administrador, Hoy);
        ResumenEntrenador entrenador = contexto.ResumenInicio.ObtenerResumenEntrenador(Entrenador1, Hoy);
        ResumenSocio socio = contexto.ResumenInicio.ObtenerResumenSocio(Socio1, Hoy);

        // Assert: los valores se calculan con el respaldo y cada rol ve solo los datos que usa.
        Assert.AreEqual(35_000.75m, administrador.IngresosDelMes);
        Assert.AreEqual("Asignaciones de rutinas,Mensualidades", string.Join(',', administrador.DatosDeRespaldo));
        Assert.AreEqual(2, entrenador.AsignacionesActivas);
        Assert.AreEqual("Asignaciones de rutinas", string.Join(',', entrenador.DatosDeRespaldo));
        Assert.AreEqual(2, socio.RutinasActivas);
        Assert.AreEqual(EstadoMensualidad.AlDia, socio.EstadoMensualidad);
        Assert.AreEqual("Asignaciones de rutinas,Mensualidades", string.Join(',', socio.DatosDeRespaldo));
    }
}
