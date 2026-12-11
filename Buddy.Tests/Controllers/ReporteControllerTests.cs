using System.Globalization;
using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Servicios;
using Buddy.Tests.Infraestructura;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="ReporteController"/>: ingresos y límites del período, situación de los socios,
/// cantidades por estado, sumas, datos vacíos, permisos, respaldos y ausencia de cambios en los archivos.
/// Se usa <see cref="ContextoBuddy"/> para probar las mismas conexiones que usa Buddy.Web.
/// </summary>
[TestClass]
public sealed class ReporteControllerTests : PruebaConDatosTemporales
{
    private const string Clave = "ClaveFicticia1";

    private static readonly DateTime Hoy = DatosFicticios.Fecha(2026, 6, 15);
    private static readonly SesionIniciada Administrador = new(1, RolAcceso.Administrador, "admin.buddy");

    private static DateTime Fecha(string texto) => DateTime.Parse(texto, CultureInfo.InvariantCulture);

    private ContextoBuddy CrearContexto() => new(Carpeta, () => true);

    // Agrega al administrador sobre los datos que ya existan en la carpeta.
    private ContextoBuddy CrearContextoConAdministrador()
    {
        ContextoBuddy contexto = CrearContexto();
        contexto.Cuentas.CrearAdministradorInicial("admin.buddy", Clave, Clave);
        return contexto;
    }

    private static PagoMensualidad Pago(int id, int idUsuario, decimal monto, DateTime fecha, DateTime vencimiento) =>
        new(id, idUsuario, $"Socio {idUsuario}", monto, fecha, fecha, vencimiento, fecha);

    // Cinco socios: 1 al día, 2 por vencer (vence hoy), 3 atrasado (venció ayer), 4 y 5 sin pagos.
    private ContextoBuddy CrearContextoConPagos()
    {
        var usuarios = DatosFicticios.UsuariosRegistrados(Carpeta);
        for (int i = 3; i <= 5; i++)
            DatosFicticios.RegistrarUsuario(usuarios, $"ficticio.{i}", $"f{i}@ejemplo.com");

        new PagoMensualidadRepository(Carpeta).GuardarPagos(
        [
            Pago(1, 1, 10_000.10m, DatosFicticios.Fecha(2026, 4, 30), DatosFicticios.Fecha(2026, 5, 29)),
            Pago(2, 3, 20_000.20m, DatosFicticios.Fecha(2026, 5, 15), Hoy.AddDays(-1)),
            Pago(3, 2, 30_000.30m, DatosFicticios.Fecha(2026, 5, 16), Hoy),
            Pago(4, 1, 40_000.45m, DatosFicticios.Fecha(2026, 5, 31), Hoy.AddDays(PagoMensualidadController.DiasAvisoVencimiento + 1))
        ]);
        return CrearContextoConAdministrador();
    }

    // Datos en todos los estados: 4 socios, 3 entrenadores, 2 rutinas, 4 asignaciones y 3 clases.
    private ContextoBuddy CrearContextoOperativo()
    {
        var usuarios = DatosFicticios.UsuariosRegistrados(Carpeta);
        DatosFicticios.RegistrarUsuario(usuarios, "ficticio.3", "f3@ejemplo.com");
        DatosFicticios.RegistrarUsuario(usuarios, "ficticio.4", "f4@ejemplo.com");
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1), DatosFicticios.EntrenadorFicticio(2),
            DatosFicticios.EntrenadorFicticio(3, estado: EstadoCuenta.Inactivo));
        new AsignacionRutinaRepository(Carpeta).GuardarAsignaciones(
        [
            DatosFicticios.Asignacion(1, 1, Hoy.AddDays(1), Hoy.AddDays(30)),
            DatosFicticios.Asignacion(2, 1, Hoy, Hoy.AddDays(30), idUsuario: 2),
            DatosFicticios.Asignacion(3, 1, Hoy.AddDays(-30), Hoy, idUsuario: 3),
            DatosFicticios.Asignacion(4, 1, Hoy.AddDays(-30), Hoy.AddDays(-1), idUsuario: 4)
        ]);
        HorarioClase horario = new(DiaSemana.Lunes, new TimeOnly(8, 0), new TimeOnly(9, 0));
        new ClaseRepository(Carpeta).GuardarClases(
        [
            new ClaseGimnasio(1, "Yoga", "Demo.", [horario], 10, Hoy, EstadoClase.Activa),
            new ClaseGimnasio(2, "Spinning", "Demo.", [horario], 10, Hoy, EstadoClase.Activa),
            new ClaseGimnasio(3, "Zumba", "Demo.", [horario], 10, Hoy, EstadoClase.Inactiva)
        ]);

        ContextoBuddy contexto = CrearContextoConAdministrador();
        foreach (int socio in new[] { 1, 2 })
            contexto.Cuentas.CrearCuentaUsuario(Administrador, socio, Clave, Clave);
        contexto.Cuentas.DesactivarCuentaUsuario(Administrador, 2);
        foreach (string nombre in new[] { "Uno", "Dos", "Eliminada" })
            DatosFicticios.CrearRutina(contexto.Rutinas, nombre: nombre);
        contexto.Rutinas.EliminarRutina(3, 1);
        return contexto;
    }

    // ===================== Reporte financiero =====================

    [TestMethod]
    [DataRow("2026-05-01", "2026-05-31", "4,3,2", "90000.95")]
    [DataRow("2026-04-30", "2026-05-15", "2,1", "30000.30")]
    [DataRow("2026-05-16", "2026-05-16", "3", "30000.30")]
    [DataRow("2026-04-30", "2026-05-31", "4,3,2,1", "100001.05")]
    [DataRow("2026-05-17", "2026-05-30", "", "0")]
    public void ReporteFinanciero_IncluyeAmbasFechasYSumaConDecimales(string desde, string hasta, string ids, string total)
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConPagos();

        // Act: la hora de los filtros no influye.
        ReporteFinanciero reporte = contexto.Reportes.ObtenerReporteFinanciero(
            Administrador, Fecha(desde).AddHours(18), Fecha(hasta).AddHours(1), Hoy);

        // Assert
        Assert.AreEqual(ids, string.Join(',', reporte.Pagos.Select(p => p.Id)));
        Assert.AreEqual(decimal.Parse(total, CultureInfo.InvariantCulture), reporte.TotalIngresos);
        Assert.AreEqual(Fecha(desde), reporte.Desde);
        Assert.AreEqual(Fecha(hasta), reporte.Hasta);
    }

    [TestMethod]
    public void ReporteFinanciero_SituacionDeLosSocios_NoDependeDelPeriodoYSumaElTotal()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConPagos();

        // Act
        ReporteFinanciero conPagos = contexto.Reportes.ObtenerReporteFinanciero(Administrador, Hoy.AddMonths(-3), Hoy, Hoy);
        ReporteFinanciero sinPagos = contexto.Reportes.ObtenerReporteFinanciero(Administrador, Hoy.AddYears(-5), Hoy.AddYears(-4), Hoy);

        // Assert
        foreach (ReporteFinanciero r in new[] { conPagos, sinPagos })
        {
            Assert.AreEqual("1|1|1|2", $"{r.SociosAlDia}|{r.SociosPorVencer}|{r.SociosAtrasados}|{r.SociosSinPagos}");
            Assert.AreEqual(5, r.TotalSocios);
            Assert.AreEqual(r.TotalSocios, r.SociosAlDia + r.SociosPorVencer + r.SociosAtrasados + r.SociosSinPagos);
        }

        Assert.IsEmpty(sinPagos.Pagos);
    }

    [TestMethod]
    [DataRow(null, "2026-05-31", "Debe indicar la fecha inicial y la fecha final del período.")]
    [DataRow("2026-05-01", null, "Debe indicar la fecha inicial y la fecha final del período.")]
    [DataRow("2026-05-02", "2026-05-01", "La fecha inicial no puede ser posterior a la fecha final.")]
    public void ReporteFinanciero_PeriodoInvalido_LanzaArgumentException(string? desde, string? hasta, string mensaje)
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConAdministrador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => contexto.Reportes.ObtenerReporteFinanciero(
            Administrador, desde == null ? null : Fecha(desde), hasta == null ? null : Fecha(hasta), Hoy));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
    }

    // ===================== Reporte operativo =====================

    [TestMethod]
    public void ReporteOperativo_CuentaCadaEstadoYLasSumasCoincidenConLosTotales()
    {
        // Act
        ReporteOperativo r = CrearContextoOperativo().Reportes.ObtenerReporteOperativo(Administrador, Hoy);

        // Assert
        Assert.AreEqual("4:1|1|2", $"{r.TotalSocios}:{r.SociosConCuentaActiva}|{r.SociosConCuentaInactiva}|{r.SociosSinCuenta}");
        Assert.AreEqual("3:2|1", $"{r.TotalEntrenadores}:{r.EntrenadoresActivos}|{r.EntrenadoresInactivos}");
        Assert.AreEqual(2, r.RutinasActivas);
        Assert.AreEqual("4:1|2|1",
            $"{r.TotalAsignaciones}:{r.AsignacionesProgramadas}|{r.AsignacionesActivas}|{r.AsignacionesFinalizadas}");
        Assert.AreEqual("3:2|1", $"{r.TotalClases}:{r.ClasesActivas}|{r.ClasesInactivas}");
        Assert.AreEqual(r.TotalSocios, r.SociosConCuentaActiva + r.SociosConCuentaInactiva + r.SociosSinCuenta);
        Assert.AreEqual(r.TotalEntrenadores, r.EntrenadoresActivos + r.EntrenadoresInactivos);
        Assert.AreEqual(r.TotalAsignaciones, r.AsignacionesProgramadas + r.AsignacionesActivas + r.AsignacionesFinalizadas);
        Assert.AreEqual(r.TotalClases, r.ClasesActivas + r.ClasesInactivas);
        Assert.IsEmpty(r.DatosDeRespaldo);
    }

    // ===================== Aspectos comunes =====================

    [TestMethod]
    public void Reportes_SinDatos_DevuelvenCeros()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConAdministrador();

        // Act
        ReporteFinanciero financiero = contexto.Reportes.ObtenerReporteFinanciero(Administrador, Hoy, Hoy, Hoy);
        ReporteOperativo operativo = contexto.Reportes.ObtenerReporteOperativo(Administrador, Hoy);

        // Assert
        Assert.IsEmpty(financiero.Pagos);
        Assert.AreEqual(0m, financiero.TotalIngresos);
        Assert.AreEqual(0, financiero.TotalSocios + financiero.SociosSinPagos);
        Assert.AreEqual(0, operativo.TotalSocios + operativo.TotalEntrenadores + operativo.RutinasActivas +
            operativo.TotalAsignaciones + operativo.TotalClases);
    }

    [TestMethod]
    public void Reportes_SinUnAdministradorActivo_LanzanUnauthorizedAccessException()
    {
        // Arrange: el socio y el entrenador 1 tienen la cuenta activa; el administrador 99 no existe.
        ReporteController reportes = CrearContextoOperativo().Reportes;
        SesionIniciada[] sesiones =
        [
            new(1, RolAcceso.Usuario, "Socio"),
            new(1, RolAcceso.Entrenador, "Entrenador"),
            new(99, RolAcceso.Administrador, "Inexistente")
        ];

        // Act y Assert
        foreach (SesionIniciada sesion in sesiones)
        {
            Assert.AreEqual(CuentaController.MensajeSinPermiso, Assert.ThrowsExactly<UnauthorizedAccessException>(
                () => reportes.ObtenerReporteFinanciero(sesion, Hoy, Hoy, Hoy)).Message);
            Assert.AreEqual(CuentaController.MensajeSinPermiso, Assert.ThrowsExactly<UnauthorizedAccessException>(
                () => reportes.ObtenerReporteOperativo(sesion, Hoy)).Message);
        }

        Assert.ThrowsExactly<ArgumentNullException>(() => reportes.ObtenerReporteOperativo(null!, Hoy));
    }

    [TestMethod]
    public void Reportes_AdministradorInactivo_LanzanUnauthorizedAccessException()
    {
        // Arrange
        new CuentaAccesoRepository(Carpeta).GuardarCuentas(
            [new CuentaAcceso(1, RolAcceso.Administrador, "admin.buddy", null, "hash", "sal", EstadoCuenta.Inactivo, Hoy)]);
        ContextoBuddy contexto = CrearContexto();

        // Act y Assert
        Assert.ThrowsExactly<UnauthorizedAccessException>(
            () => contexto.Reportes.ObtenerReporteFinanciero(Administrador, Hoy, Hoy, Hoy));
        Assert.ThrowsExactly<UnauthorizedAccessException>(
            () => contexto.Reportes.ObtenerReporteOperativo(Administrador, Hoy));
    }

    [TestMethod]
    public void Reportes_NoCreanNiModificanArchivosNiNotificaciones()
    {
        // Arrange: hay un socio atrasado, que en Control de mensualidades generaría un aviso.
        ContextoBuddy contexto = CrearContextoConPagos();
        string antes = Huellas();

        // Act
        contexto.Reportes.ObtenerReporteFinanciero(Administrador, Hoy.AddYears(-1), Hoy, Hoy);
        contexto.Reportes.ObtenerReporteOperativo(Administrador, Hoy);

        // Assert
        Assert.AreEqual(antes, Huellas());
        Assert.IsEmpty(contexto.Notificaciones.ObtenerNotificacionesFinancieras());

        string Huellas() => string.Join('|', Directory.GetFiles(Carpeta).Order().Select(a => $"{Path.GetFileName(a)}:{Huella(a)}"));
    }

    [TestMethod]
    public void Reportes_DatosDelRespaldo_SeCalculanEIndicanSuOrigen()
    {
        // Arrange: se dañan dos archivos principales que tienen una copia válida en el respaldo.
        CrearContextoConPagos();
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1));
        foreach (string archivo in new[] { "pagos_mensualidades.json", "entrenadores.json" })
        {
            string ruta = Path.Combine(Carpeta, archivo);
            File.Copy(ruta, ruta + ".bak");
            File.WriteAllText(ruta, "[ dañado");
        }
        ContextoBuddy contexto = CrearContexto();

        // Act
        ReporteFinanciero financiero = contexto.Reportes.ObtenerReporteFinanciero(Administrador, Hoy.AddYears(-1), Hoy, Hoy);
        ReporteOperativo operativo = contexto.Reportes.ObtenerReporteOperativo(Administrador, Hoy);

        // Assert
        Assert.AreEqual(100_001.05m, financiero.TotalIngresos);
        Assert.AreEqual("Mensualidades", string.Join(',', financiero.DatosDeRespaldo));
        Assert.AreEqual(1, operativo.EntrenadoresActivos);
        Assert.AreEqual("Entrenadores", string.Join(',', operativo.DatosDeRespaldo));
    }
}
