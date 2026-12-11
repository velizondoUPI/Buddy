using System.Globalization;
using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Tests.Infraestructura;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="PagoMensualidad"/> y <see cref="PagoMensualidadController"/>: validaciones del pago,
/// períodos, facturas, duplicados, situación de los socios, persistencia y respaldos.
/// </summary>
[TestClass]
public sealed class PagoMensualidadControllerTests : PruebaConDatosTemporales
{
    private const decimal Monto = PagoMensualidadController.MontoSugerido;

    private static readonly DateTime Hoy = DateTime.Today;

    private string ArchivoPagos => Path.Combine(Carpeta, "pagos_mensualidades.json");

    // Los usuarios se guardan en otra carpeta, porque varias pruebas crean más de un controlador.
    private Func<int, Usuario?> buscarUsuario = _ => null;

    [TestInitialize]
    public void RegistrarSocios() =>
        buscarUsuario = DatosFicticios.BusquedaDeUsuarios(DatosFicticios.UsuariosRegistrados(Subcarpeta("usuarios")));

    private PagoMensualidadController CrearControlador() => new(new PagoMensualidadRepository(Carpeta), buscarUsuario);

    // Registra un pago con el período que corresponde, como lo hace la página después de mostrarlo.
    private static PagoMensualidad Registrar(
        PagoMensualidadController controlador, DateTime? fechaPago = null, int idUsuario = 1, decimal monto = Monto)
    {
        DateTime fecha = fechaPago ?? Hoy;
        return controlador.RegistrarPago(idUsuario, monto, fecha, controlador.CalcularPeriodo(idUsuario, fecha).Inicio);
    }

    private static PagoMensualidad PagoModelo(
        int id = 1, int idUsuario = 1, string nombre = "Persona Ficticia", decimal monto = Monto,
        int pago = 1, int inicio = 1, int vencimiento = 30, int registro = 1) =>
        new(id, idUsuario, nombre, monto, DatosFicticios.Fecha(2026, 6, pago), DatosFicticios.Fecha(2026, 6, inicio),
            DatosFicticios.Fecha(2026, 6, vencimiento), DatosFicticios.Fecha(2026, 6, registro, 9, 0));

    // ===================== Modelo =====================

    [TestMethod]
    public void Pago_DatosValidos_ConservaLosDatosYGeneraElNumeroDeFactura()
    {
        // Act
        PagoMensualidad pago = PagoModelo(id: 123, nombre: "  Persona Ficticia  ", monto: 15_500.50m);

        // Assert
        Assert.AreEqual("FAC-000123", pago.NumeroFactura);
        Assert.AreEqual("Persona Ficticia", pago.NombreSocio);
        Assert.AreEqual(15_500.50m, pago.Monto);
    }

    [TestMethod]
    [DataRow("usuario", "pertenecer a un socio")]
    [DataRow("nombre", "nombre del socio es obligatorio")]
    [DataRow("monto cero", "mayor que cero")]
    [DataRow("monto negativo", "mayor que cero")]
    [DataRow("monto excesivo", "no puede superar")]
    [DataRow("tres decimales", "más de dos decimales")]
    [DataRow("pago futuro", "no puede ser futura")]
    [DataRow("inicio", "no puede iniciar antes")]
    [DataRow("vencimiento", "no puede ser anterior al inicio")]
    public void Pago_DatosInvalidos_LanzaArgumentException(string caso, string mensaje)
    {
        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => caso switch
        {
            "usuario" => PagoModelo(idUsuario: 0),
            "nombre" => PagoModelo(nombre: " "),
            "monto cero" => PagoModelo(monto: 0m),
            "monto negativo" => PagoModelo(monto: -1m),
            "monto excesivo" => PagoModelo(monto: PagoMensualidad.MontoMaximo + 1),
            "tres decimales" => PagoModelo(monto: 100.001m),
            "pago futuro" => PagoModelo(pago: 2, inicio: 2),
            "inicio" => PagoModelo(pago: 5, inicio: 4, registro: 5),
            _ => PagoModelo(inicio: 10, vencimiento: 9)
        });

        // Assert
        StringAssert.Contains(error.Message, mensaje);
    }

    [TestMethod]
    public void Pago_IdentificadorOFechaVacios_LanzaExcepcion()
    {
        // Act y Assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => PagoModelo(id: 0));
        Assert.ThrowsExactly<ArgumentException>(() => new PagoMensualidad(1, 1, "Persona", Monto, default, Hoy, Hoy, Hoy));
    }

    // ===================== Constructor y carga =====================

    [TestMethod]
    public void Constructor_DependenciasNulas_LanzaArgumentNullException()
    {
        // Act y Assert
        Assert.AreEqual("repositorio", Assert.ThrowsExactly<ArgumentNullException>(
            () => new PagoMensualidadController(null!, buscarUsuario)).ParamName);
        Assert.AreEqual("buscarUsuario", Assert.ThrowsExactly<ArgumentNullException>(
            () => new PagoMensualidadController(new PagoMensualidadRepository(Carpeta), null!)).ParamName);
    }

    [TestMethod]
    public void Constructor_ArchivoInconsistente_LanzaInvalidOperationException()
    {
        // Arrange y Act: facturas con el mismo número.
        DatosFicticios.GuardarPagos(Carpeta, PagoModelo(1), PagoModelo(1, idUsuario: 2));
        var facturas = Assert.ThrowsExactly<InvalidOperationException>(() => CrearControlador());

        // Arrange y Act: el segundo período inicia el mismo día en que vence el primero.
        DatosFicticios.GuardarPagos(Carpeta, PagoModelo(1, vencimiento: 15), PagoModelo(2, inicio: 15));
        var periodos = Assert.ThrowsExactly<InvalidOperationException>(() => CrearControlador());

        // Assert
        StringAssert.Contains(facturas.Message, "números de factura repetidos");
        StringAssert.Contains(periodos.Message, "períodos superpuestos");
    }

    [TestMethod]
    public void Constructor_PeriodosConsecutivosODeOtroSocio_SeAceptan()
    {
        // Arrange
        DatosFicticios.GuardarPagos(Carpeta,
            PagoModelo(1, vencimiento: 15), PagoModelo(2, inicio: 16), PagoModelo(3, idUsuario: 2));

        // Act y Assert
        Assert.HasCount(3, CrearControlador().ObtenerPagos());
    }

    // ===================== Períodos =====================

    [TestMethod]
    [DataRow("2026-06-10", "2026-07-09")]
    [DataRow("2026-01-31", "2026-02-27")]
    [DataRow("2024-01-30", "2024-02-28")]
    [DataRow("2026-02-01", "2026-02-28")]
    [DataRow("2025-12-15", "2026-01-14")]
    public void CalcularPeriodo_PrimerPago_CubreUnMesConVencimientoInclusivo(string pago, string vencimiento)
    {
        // Act
        PeriodoMensualidad periodo = CrearControlador().CalcularPeriodo(1, DateTime.Parse(pago, CultureInfo.InvariantCulture).AddHours(15));

        // Assert
        Assert.AreEqual(DateTime.Parse(pago, CultureInfo.InvariantCulture), periodo.Inicio);
        Assert.AreEqual(DateTime.Parse(vencimiento, CultureInfo.InvariantCulture), periodo.Vencimiento);
    }

    [TestMethod]
    [DataRow("2026-01-20", "2026-02-10", "2026-03-09", DisplayName = "Anticipado")]
    [DataRow("2026-02-09", "2026-02-10", "2026-03-09", DisplayName = "El día del vencimiento")]
    [DataRow("2026-02-10", "2026-02-10", "2026-03-09", DisplayName = "Un día después, sin interrupción")]
    [DataRow("2026-02-25", "2026-02-25", "2026-03-24", DisplayName = "Atrasado")]
    public void CalcularPeriodo_PagoPosterior_DependeDelVencimientoVigente(string pago, string inicio, string vencimiento)
    {
        // Arrange: el primer pago cubre del 10/01/2026 al 09/02/2026.
        var controlador = CrearControlador();
        PagoMensualidad primero = Registrar(controlador, DatosFicticios.Fecha(2026, 1, 10));

        // Act
        PagoMensualidad segundo = Registrar(controlador, DateTime.Parse(pago, CultureInfo.InvariantCulture));

        // Assert
        Assert.AreEqual(DatosFicticios.Fecha(2026, 2, 9), primero.FechaVencimiento);
        Assert.AreEqual(DateTime.Parse(inicio, CultureInfo.InvariantCulture), segundo.FechaInicio);
        Assert.AreEqual(DateTime.Parse(vencimiento, CultureInfo.InvariantCulture), segundo.FechaVencimiento);
    }

    [TestMethod]
    public void RegistrarPago_VariosAnticipados_ExtiendenLaCoberturaSinHuecosNiSolapamientos()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        for (int i = 0; i < 4; i++)
            Registrar(controlador, DatosFicticios.Fecha(2026, 1, 31));

        // Assert
        List<PagoMensualidad> pagos = controlador.ObtenerPagos(1).OrderBy(p => p.Id).ToList();
        for (int i = 1; i < pagos.Count; i++)
            Assert.AreEqual(pagos[i - 1].FechaVencimiento.AddDays(1), pagos[i].FechaInicio);
        Assert.HasCount(4, CrearControlador().ObtenerPagos(1));
    }

    [TestMethod]
    public void CalcularPeriodo_DatosInvalidos_LanzaArgumentException()
    {
        // Arrange
        var controlador = CrearControlador();
        Registrar(controlador, Hoy.AddDays(-10));

        // Act y Assert
        StringAssert.Contains(Assert.ThrowsExactly<ArgumentException>(
            () => controlador.CalcularPeriodo(1, Hoy.AddDays(1))).Message, "futura");
        StringAssert.Contains(Assert.ThrowsExactly<ArgumentException>(
            () => controlador.CalcularPeriodo(1, Hoy.AddDays(-11))).Message, "anterior al último pago");
        StringAssert.Contains(Assert.ThrowsExactly<ArgumentException>(
            () => controlador.CalcularPeriodo(1, default)).Message, "obligatoria");
        StringAssert.Contains(Assert.ThrowsExactly<ArgumentException>(
            () => controlador.CalcularPeriodo(0, Hoy)).Message, "socio seleccionado no es válido");
    }

    // ===================== Registro =====================

    [TestMethod]
    public void RegistrarPago_GuardaElPagoYLaFacturaConNumeracionConsecutiva()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        PagoMensualidad primero = Registrar(controlador, monto: 18_500.50m);
        PagoMensualidad segundo = Registrar(CrearControlador(), idUsuario: 2);

        // Assert
        Assert.AreEqual("FAC-000001", primero.NumeroFactura);
        Assert.AreEqual("FAC-000002", segundo.NumeroFactura);
        PagoMensualidad recuperado = CrearControlador().ObtenerPago(1);
        Assert.AreEqual(18_500.50m, recuperado.Monto);
        Assert.AreEqual(Hoy, recuperado.FechaPago);
        Assert.AreEqual(primero.FechaVencimiento, recuperado.FechaVencimiento);
        Assert.AreEqual(primero.FechaRegistro, recuperado.FechaRegistro);
    }

    [TestMethod]
    public void RegistrarPago_MismoPeriodoDosVeces_RechazaElSegundoSinGuardar()
    {
        // Arrange: un doble clic envía dos veces el mismo período.
        var controlador = CrearControlador();
        controlador.RegistrarPago(1, Monto, Hoy, Hoy);
        string huella = Huella(ArchivoPagos);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.RegistrarPago(1, Monto, Hoy, Hoy));

        // Assert
        StringAssert.Contains(error.Message, "ya fue pagado");
        Assert.HasCount(1, controlador.ObtenerPagos(1));
        Assert.AreEqual(huella, Huella(ArchivoPagos));
    }

    [TestMethod]
    public void RegistrarPago_DatosInvalidos_NoGuardaNada()
    {
        // Arrange
        var controlador = CrearControlador();
        DateTime antesDeNacer = DatosFicticios.Nacimiento.AddDays(-1);

        // Act y Assert
        StringAssert.Contains(Assert.ThrowsExactly<ArgumentException>(
            () => controlador.RegistrarPago(null, Monto, Hoy, Hoy)).Message, "Debe seleccionar un socio");
        StringAssert.Contains(Assert.ThrowsExactly<ArgumentException>(
            () => controlador.RegistrarPago(99, Monto, Hoy, Hoy)).Message, "no existe");
        StringAssert.Contains(Assert.ThrowsExactly<ArgumentException>(
            () => controlador.RegistrarPago(1, 0m, Hoy, Hoy)).Message, "mayor que cero");
        StringAssert.Contains(Assert.ThrowsExactly<ArgumentException>(
            () => controlador.RegistrarPago(1, Monto, antesDeNacer, antesDeNacer)).Message, "nacimiento");
        Assert.IsFalse(File.Exists(ArchivoPagos));
    }

    [TestMethod]
    public void RegistrarPago_FallaElGuardado_NoQuedaEnMemoriaNiConsumeElNumeroDeFactura()
    {
        // Arrange
        var controlador = CrearControlador();
        Registrar(controlador);

        // Act
        ConArchivoDeSoloLectura(ArchivoPagos,
            () => Assert.ThrowsExactly<UnauthorizedAccessException>(() => Registrar(controlador, idUsuario: 2)));

        // Assert
        Assert.HasCount(0, controlador.ObtenerPagos(2));
        Assert.AreEqual("FAC-000002", Registrar(controlador, idUsuario: 2).NumeroFactura);
    }

    [TestMethod]
    public void Factura_ConservaElNombreAunqueCambieElPerfilDelSocio()
    {
        // Arrange
        var usuarios = DatosFicticios.UsuariosRegistrados(Subcarpeta("otros"));
        buscarUsuario = DatosFicticios.BusquedaDeUsuarios(usuarios);
        Registrar(CrearControlador());

        // Act
        DatosFicticios.ActualizarUsuario(usuarios, 1, nombre: "Nombre Nuevo");

        // Assert
        Assert.AreEqual("Nombre Nuevo", buscarUsuario(1)!.Nombre);
        Assert.AreEqual("Persona Ficticia", CrearControlador().ObtenerPago(1).NombreSocio);
    }

    // ===================== Consultas =====================

    [TestMethod]
    public void ObtenerPagos_FiltraPorSocioYOrdenaDelMasReciente()
    {
        // Arrange
        var controlador = CrearControlador();
        Registrar(controlador);
        Registrar(controlador, idUsuario: 2);
        Registrar(controlador);

        // Act y Assert
        CollectionAssert.AreEqual(new[] { 3, 1 }, controlador.ObtenerPagos(1).Select(p => p.Id).ToArray());
        Assert.HasCount(3, controlador.ObtenerPagos());
        Assert.AreEqual(3, controlador.ObtenerUltimoPago(1)!.Id);
        Assert.IsNull(controlador.ObtenerUltimoPago(3));
        Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerPagos(0));
    }

    [TestMethod]
    public void ObtenerPago_FacturaDeOtroSocio_SeTrataComoInexistente()
    {
        // Arrange
        var controlador = CrearControlador();
        Registrar(controlador);

        // Act
        var ajena = Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerPago(1, idUsuario: 2));
        var inexistente = Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerPago(99));

        // Assert: el mensaje es el mismo, para no revelar que la factura existe.
        Assert.AreEqual(inexistente.Message, ajena.Message);
        Assert.AreEqual(1, controlador.ObtenerPago(1, idUsuario: 1).Id);
        Assert.AreEqual(1, controlador.ObtenerPago(1).Id);
        Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerPago(1, idUsuario: 0));
    }

    [TestMethod]
    [DataRow(8, EstadoMensualidad.AlDia)]
    [DataRow(7, EstadoMensualidad.PorVencer)]
    [DataRow(5, EstadoMensualidad.PorVencer)]
    [DataRow(1, EstadoMensualidad.PorVencer)]
    [DataRow(0, EstadoMensualidad.PorVencer)]
    [DataRow(-1, EstadoMensualidad.Atrasado)]
    [DataRow(-40, EstadoMensualidad.Atrasado)]
    public void ObtenerSituacion_DependeDeLosDiasRestantes(int dias, EstadoMensualidad esperado)
    {
        // Arrange
        DatosFicticios.GuardarPagos(Carpeta, DatosFicticios.Pago(1, dias));

        // Act: la hora del día no cambia el resultado.
        SituacionMensualidad situacion = CrearControlador().ObtenerSituacion(1, Hoy.AddHours(23));

        // Assert
        Assert.AreEqual(esperado, situacion.Estado);
        Assert.AreEqual(dias, situacion.DiasRestantes);
        Assert.AreEqual(1, situacion.UltimoPago!.Id);
    }

    [TestMethod]
    public void ObtenerSituacion_SinPagosORenovada_UsaLaCoberturaMasReciente()
    {
        // Arrange: el primer período vence en 2 días, pero ya se pagó el siguiente.
        DatosFicticios.GuardarPagos(Carpeta, DatosFicticios.Pago(1, venceEnDias: 2));
        var controlador = CrearControlador();
        PagoMensualidad renovacion = Registrar(controlador);

        // Act y Assert
        Assert.AreEqual(Hoy.AddDays(3), renovacion.FechaInicio);
        Assert.AreEqual(EstadoMensualidad.AlDia, controlador.ObtenerSituacion(1, Hoy).Estado);
        Assert.AreEqual(new SituacionMensualidad(EstadoMensualidad.SinPagos, null, null), controlador.ObtenerSituacion(2, Hoy));
    }

    // ===================== Respaldo =====================

    [TestMethod]
    public void DatosRecuperadosDelRespaldo_PermitenConsultarPeroNoRegistrar()
    {
        // Arrange: el segundo guardado crea el respaldo con el primer pago.
        var original = CrearControlador();
        Registrar(original);
        Registrar(original);
        File.WriteAllText(ArchivoPagos, "[ dañado");

        // Act
        var recuperado = CrearControlador();
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => Registrar(recuperado, idUsuario: 2));

        // Assert
        Assert.IsTrue(recuperado.DatosRecuperadosDelRespaldo);
        StringAssert.Contains(error.Message, "copia de respaldo");
        Assert.HasCount(1, recuperado.ObtenerPagos());
        Assert.AreEqual("[ dañado", File.ReadAllText(ArchivoPagos));
    }
}
