using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Servicios;
using Buddy.Tests.Infraestructura;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="NotificadorPagos"/>: avisos de pagos y vencimientos, límites de los siete días,
/// períodos renovados, duplicados, notificaciones pendientes, respaldos y registros simultáneos.
/// </summary>
[TestClass]
public sealed class NotificadorPagosTests : PruebaConDatosTemporales
{
    private const decimal Monto = PagoMensualidadController.MontoSugerido;

    private static readonly DateTime Hoy = DateTime.Today;

    private string ArchivoNotificaciones => Path.Combine(Carpeta, "notificaciones.json");

    private string ArchivoPagos => Path.Combine(Carpeta, "pagos_mensualidades.json");

    private (NotificadorPagos Notificador, NotificacionController Notificaciones, PagoMensualidadController Pagos) CrearNotificador()
    {
        var usuarios = File.Exists(Path.Combine(Carpeta, "usuarios.json"))
            ? new UsuarioController(new UsuarioRepository(Carpeta))
            : DatosFicticios.UsuariosRegistrados(Carpeta);
        var notificaciones = new NotificacionController(new NotificacionRepository(Carpeta));
        var pagos = new PagoMensualidadController(
            new PagoMensualidadRepository(Carpeta), DatosFicticios.BusquedaDeUsuarios(usuarios));
        return (new NotificadorPagos(notificaciones, pagos), notificaciones, pagos);
    }

    private static DatosNotificacion OtraNotificacion(int idOrigen = 1) =>
        new(2, TipoNotificacion.MetaCumplida, idOrigen, "Título", "Mensaje", DateTime.Now);

    private static TipoNotificacion[] Tipos(NotificacionController notificaciones, int idUsuario = 1) =>
        notificaciones.ObtenerNotificacionesUsuario(idUsuario).Select(n => n.Tipo).Order().ToArray();

    [TestMethod]
    public void Constructor_DependenciasNulas_LanzaArgumentNullException()
    {
        // Arrange
        var (_, notificaciones, pagos) = CrearNotificador();

        // Act y Assert
        Assert.AreEqual("notificacionController", Assert.ThrowsExactly<ArgumentNullException>(
            () => new NotificadorPagos(null!, pagos)).ParamName);
        Assert.AreEqual("pagoController", Assert.ThrowsExactly<ArgumentNullException>(
            () => new NotificadorPagos(notificaciones, null!)).ParamName);
    }

    // ===================== Registro =====================

    [TestMethod]
    public void RegistrarPago_GeneraLaNotificacionConLaFacturaYElPeriodo()
    {
        // Arrange
        var (notificador, notificaciones, _) = CrearNotificador();

        // Act
        ResultadoPago resultado = notificador.RegistrarPago(1, Monto, Hoy, Hoy);

        // Assert
        Assert.IsFalse(resultado.NotificacionPendiente);
        Notificacion notificacion = notificaciones.ObtenerNotificacionesUsuario(1).Single();
        Assert.AreEqual(TipoNotificacion.PagoRegistrado, notificacion.Tipo);
        Assert.AreEqual(resultado.Pago.Id, notificacion.IdOrigen);
        Assert.AreEqual(resultado.Pago.FechaRegistro, notificacion.Fecha);
        Assert.AreEqual(
            "Se registró el pago de la mensualidad con la factura FAC-000001. " +
            $"Cubre del {Hoy:dd'/'MM'/'yyyy} al {resultado.Pago.FechaVencimiento:dd'/'MM'/'yyyy}.", notificacion.Mensaje);
    }

    [TestMethod]
    public void RegistrarPago_DatosInvalidos_NoGeneraNotificacion()
    {
        // Arrange
        var (notificador, notificaciones, pagos) = CrearNotificador();

        // Act
        Assert.ThrowsExactly<ArgumentException>(() => notificador.RegistrarPago(1, 0m, Hoy, Hoy));

        // Assert
        Assert.IsEmpty(pagos.ObtenerPagos());
        Assert.IsFalse(notificaciones.TieneNotificaciones(1));
    }

    [TestMethod]
    public void RegistrarPago_NotificacionNoSePuedeGuardar_ConservaElPagoYLaRecuperaSinDuplicar()
    {
        // Arrange: el archivo de notificaciones existe y es de solo lectura.
        var (notificador, notificaciones, _) = CrearNotificador();
        notificaciones.Registrar([OtraNotificacion()]);
        ResultadoPago? resultado = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoNotificaciones, () => resultado = notificador.RegistrarPago(1, Monto, Hoy, Hoy));
        var (nuevo, _, pagos) = CrearNotificador();
        List<Notificacion> recuperadas = nuevo.SincronizarNotificaciones(1);
        List<Notificacion> repetidas = nuevo.SincronizarNotificaciones(1);

        // Assert
        Assert.IsTrue(resultado!.NotificacionPendiente);
        Assert.AreEqual("FAC-000001", pagos.ObtenerPagos(1).Single().NumeroFactura);
        Assert.AreEqual(TipoNotificacion.PagoRegistrado, recuperadas.Single().Tipo);
        Assert.IsEmpty(repetidas);
    }

    [TestMethod]
    public void RegistrarPago_NotificacionesDeRespaldo_ConservaElPagoYNoEscribeNotificaciones()
    {
        // Arrange
        var (_, original, _) = CrearNotificador();
        original.Registrar([OtraNotificacion(1)]);
        original.Registrar([OtraNotificacion(2)]);
        File.WriteAllText(ArchivoNotificaciones, "[ dañado");
        var (notificador, _, pagos) = CrearNotificador();

        // Act
        ResultadoPago resultado = notificador.RegistrarPago(1, Monto, Hoy, Hoy);

        // Assert
        Assert.IsTrue(resultado.NotificacionPendiente);
        Assert.HasCount(1, pagos.ObtenerPagos(1));
        Assert.AreEqual("[ dañado", File.ReadAllText(ArchivoNotificaciones));
    }

    // ===================== Vencimientos =====================

    [TestMethod]
    [DataRow(8, null)]
    [DataRow(7, TipoNotificacion.MensualidadPorVencer)]
    [DataRow(5, TipoNotificacion.MensualidadPorVencer)]
    [DataRow(3, TipoNotificacion.MensualidadPorVencer)]
    [DataRow(0, TipoNotificacion.MensualidadPorVencer)]
    [DataRow(-1, TipoNotificacion.MensualidadVencida)]
    public void Sincronizar_GeneraElAvisoSegunLosDiasRestantes(int dias, TipoNotificacion? aviso)
    {
        // Arrange
        DatosFicticios.GuardarPagos(Carpeta, DatosFicticios.Pago(1, dias));
        var (notificador, notificaciones, _) = CrearNotificador();

        // Act
        notificador.SincronizarNotificaciones(1);
        List<Notificacion> repetidas = notificador.SincronizarNotificaciones(1);

        // Assert
        TipoNotificacion[] esperados = aviso == null
            ? [TipoNotificacion.PagoRegistrado]
            : [TipoNotificacion.PagoRegistrado, aviso.Value];
        CollectionAssert.AreEqual(esperados, Tipos(notificaciones));
        Assert.IsEmpty(repetidas);
    }

    [TestMethod]
    public void Sincronizar_TrasReiniciar_NoRepiteElAvisoNiCambiaSuLectura()
    {
        // Arrange: el aviso ya se generó y el socio lo leyó.
        DatosFicticios.GuardarPagos(Carpeta, DatosFicticios.Pago(1, 7));
        var (notificador, notificaciones, _) = CrearNotificador();
        notificador.SincronizarNotificaciones();
        int idAviso = notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.MensualidadPorVencer).Single().Id;
        notificaciones.MarcarComoLeida(1, idAviso);
        string huella = Huella(ArchivoNotificaciones);

        // Act
        var (reiniciado, recargadas, _) = CrearNotificador();
        List<Notificacion> generadas = reiniciado.SincronizarNotificaciones();

        // Assert
        Assert.IsEmpty(generadas);
        Assert.IsTrue(recargadas.ObtenerNotificacion(1, idAviso).Leida);
        Assert.AreEqual(huella, Huella(ArchivoNotificaciones));
    }

    [TestMethod]
    public void Sincronizar_PeriodoRenovado_NoGeneraAvisosDelPeriodoAnterior()
    {
        // Arrange: el socio 1 renovó antes del vencimiento y el socio 2 pagó después de estar atrasado.
        DatosFicticios.GuardarPagos(Carpeta,
            DatosFicticios.Pago(1, venceEnDias: 2), DatosFicticios.Pago(2, venceEnDias: 32),
            DatosFicticios.Pago(3, venceEnDias: -20, idUsuario: 2), DatosFicticios.Pago(4, venceEnDias: 20, idUsuario: 2));
        var (notificador, notificaciones, _) = CrearNotificador();

        // Act
        notificador.SincronizarNotificaciones();

        // Assert
        TipoNotificacion[] soloPagos = [TipoNotificacion.PagoRegistrado, TipoNotificacion.PagoRegistrado];
        CollectionAssert.AreEqual(soloPagos, Tipos(notificaciones, 1));
        CollectionAssert.AreEqual(soloPagos, Tipos(notificaciones, 2));
    }

    [TestMethod]
    public void Sincronizar_SinIndicarSocio_IncluyeATodosLosSociosConPagos()
    {
        // Arrange
        DatosFicticios.GuardarPagos(Carpeta,
            DatosFicticios.Pago(1, venceEnDias: 4), DatosFicticios.Pago(2, venceEnDias: -3, idUsuario: 2));
        var (notificador, notificaciones, _) = CrearNotificador();

        // Act
        List<Notificacion> generadas = notificador.SincronizarNotificaciones();

        // Assert
        Assert.HasCount(4, generadas);
        Assert.HasCount(4, notificaciones.ObtenerNotificacionesFinancieras());
        Assert.AreEqual(1, notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.MensualidadPorVencer).Count);
        Assert.AreEqual(1, notificaciones.ObtenerNotificacionesUsuario(2, TipoNotificacion.MensualidadVencida).Count);
    }

    [TestMethod]
    public void Sincronizar_SinPagos_NoGeneraNiEscribe()
    {
        // Arrange
        var (notificador, _, _) = CrearNotificador();

        // Act y Assert
        Assert.IsEmpty(notificador.SincronizarNotificaciones());
        Assert.IsEmpty(notificador.SincronizarNotificaciones(1));
        Assert.IsFalse(File.Exists(ArchivoNotificaciones));
    }

    [TestMethod]
    public void Sincronizar_RechazaSocioInvalidoYPagosDeRespaldo()
    {
        // Arrange
        DatosFicticios.GuardarPagos(Carpeta, DatosFicticios.Pago(1, 10));
        DatosFicticios.GuardarPagos(Carpeta, DatosFicticios.Pago(1, 10));
        File.WriteAllText(ArchivoPagos, "[ dañado");
        var (notificador, notificaciones, _) = CrearNotificador();

        // Act
        var socio = Assert.ThrowsExactly<ArgumentException>(() => notificador.SincronizarNotificaciones(0));
        var respaldo = Assert.ThrowsExactly<InvalidOperationException>(() => notificador.SincronizarNotificaciones(1));

        // Assert
        Assert.AreEqual("El socio seleccionado no es válido.", socio.Message);
        StringAssert.Contains(respaldo.Message, "copia de respaldo");
        Assert.IsFalse(notificaciones.TieneNotificaciones(1));
    }

    // ===================== Concurrencia =====================

    [TestMethod]
    public async Task Sincronizar_RevisionesSimultaneas_GeneranUnSoloAvisoPorSocio()
    {
        // Arrange: equivale a la revisión automática mientras varias personas abren páginas.
        DatosFicticios.UsuariosRegistrados(Carpeta);
        DatosFicticios.GuardarPagos(Carpeta,
            DatosFicticios.Pago(1, venceEnDias: 7), DatosFicticios.Pago(2, venceEnDias: 6, idUsuario: 2));
        using var acceso = new AccesoBuddy(Carpeta);

        // Act
        await Task.WhenAll(Enumerable.Range(0, 10).Select(i => Task.Run(() => acceso.EjecutarAsync(
            c => { c.NotificadorPagos.SincronizarNotificaciones(i % 2 == 0 ? null : 1); }))));
        int[] avisos = await acceso.EjecutarAsync(c => new[] { 1, 2 }.Select(id =>
            c.Notificaciones.ObtenerNotificacionesUsuario(id, TipoNotificacion.MensualidadPorVencer).Count).ToArray());

        // Assert
        CollectionAssert.AreEqual(new[] { 1, 1 }, avisos);
    }

    [TestMethod]
    public async Task RegistrarPago_OperacionesSimultaneasDelMismoPeriodo_SoloGuardaUna()
    {
        // Arrange
        DatosFicticios.UsuariosRegistrados(Carpeta);
        using var acceso = new AccesoBuddy(Carpeta);
        async Task<bool> IntentarAsync()
        {
            try
            {
                await acceso.EjecutarAsync(c => c.NotificadorPagos.RegistrarPago(1, Monto, Hoy, Hoy));
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        // Act
        bool[] resultados = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Task.Run(IntentarAsync)));

        // Assert
        Assert.AreEqual(1, resultados.Count(r => r));
        var (_, notificaciones, pagos) = CrearNotificador();
        Assert.HasCount(1, pagos.ObtenerPagos());
        Assert.HasCount(1, notificaciones.ObtenerNotificacionesFinancieras());
    }
}
