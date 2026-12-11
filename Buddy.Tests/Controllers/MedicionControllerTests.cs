using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Tests.Infraestructura;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="MedicionController"/> y de <see cref="NotificadorMediciones"/>: registro de mediciones,
/// límites y decimales de cada medida, reglas de fecha, duplicados, historial y filtros, propiedad de los
/// registros, consistencia del archivo, persistencia, respaldos y notificaciones de mediciones.
/// </summary>
[TestClass]
public sealed class MedicionControllerTests : PruebaConDatosTemporales
{
    private UsuarioController usuarios = null!;

    private string ArchivoMediciones => Path.Combine(Carpeta, "mediciones_fisicas.json");
    private string ArchivoNotificaciones => Path.Combine(Carpeta, "notificaciones.json");

    [TestInitialize]
    public void PrepararUsuarios() => usuarios = DatosFicticios.UsuariosRegistrados(Carpeta);

    private MedicionController CrearControlador() =>
        new(new MedicionRepository(Carpeta), DatosFicticios.BusquedaDeUsuarios(usuarios));

    private (NotificadorMediciones Notificador, NotificacionController Notificaciones, MedicionController Mediciones) CrearNotificador()
    {
        MedicionController mediciones = CrearControlador();
        var notificaciones = new NotificacionController(new NotificacionRepository(Carpeta));
        return (new NotificadorMediciones(notificaciones, mediciones), notificaciones, mediciones);
    }

    // Guarda mediciones de los usuarios indicados, tomadas hace los días indicados.
    private void GuardarMediciones(params (int Id, int IdUsuario, int DiasAtras)[] datos) =>
        new MedicionRepository(Carpeta).GuardarMediciones(datos
            .Select(d => new MedicionFisica(d.Id, d.IdUsuario, DateTime.Today.AddDays(-d.DiasAtras).AddHours(8),
                DateTime.Today.AddDays(-d.DiasAtras).AddHours(9), 70m, 170m, null, null, null, null, null, null))
            .ToList());

    // ===================== Constructor y carga =====================

    [TestMethod]
    public void Constructor_DependenciasNulas_LanzaArgumentNullException()
    {
        // Act
        var sinRepositorio = Assert.ThrowsExactly<ArgumentNullException>(
            () => new MedicionController(null!, DatosFicticios.BusquedaDeUsuarios(usuarios)));
        var sinBusqueda = Assert.ThrowsExactly<ArgumentNullException>(
            () => new MedicionController(new MedicionRepository(Carpeta), null!));

        // Assert
        Assert.AreEqual("repositorio", sinRepositorio.ParamName);
        Assert.AreEqual("buscarUsuario", sinBusqueda.ParamName);
    }

    [TestMethod]
    [DataRow(1, 2, "El archivo de mediciones físicas contiene identificadores repetidos.")]
    [DataRow(2, 1, "El archivo de mediciones físicas contiene mediciones repetidas del usuario 1.")]
    public void Constructor_ArchivoInconsistente_LanzaInvalidOperationException(int idSegunda, int diasAtrasSegunda, string mensaje)
    {
        // Arrange
        GuardarMediciones((1, 1, 1), (idSegunda, 1, diasAtrasSegunda));

        // Act
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => CrearControlador());

        // Assert
        Assert.AreEqual(mensaje, error.Message);
    }

    // ===================== Registro =====================

    [TestMethod]
    public void RegistrarMedicion_DatosValidos_LaGuardaYCalculaElImc()
    {
        // Arrange
        var controlador = CrearControlador();
        DateTime antes = DateTime.Now;

        // Act
        MedicionFisica medicion = controlador.RegistrarMedicion(1, DatosFicticios.Medicion(cinturaCm: 80.5m, porcentajeGrasa: 18.25m));

        // Assert
        Assert.AreEqual(1, medicion.Id);
        Assert.AreEqual(DateTime.Today.AddDays(-1).AddHours(8), medicion.FechaMedicion);
        Assert.IsTrue(medicion.FechaRegistro >= antes);
        Assert.AreEqual(24.22m, medicion.Imc);
        Assert.AreEqual(80.5m, medicion.CinturaCm);
        Assert.IsNull(medicion.PechoCm);
        Assert.AreEqual(18.25m, CrearControlador().ObtenerMedicion(1, 1).PorcentajeGrasa);
    }

    [TestMethod]
    [DataRow(null, "Debe seleccionar un usuario.")]
    [DataRow(0, "El usuario seleccionado no es válido.")]
    [DataRow(99, "El usuario seleccionado no existe.")]
    public void RegistrarMedicion_UsuarioInvalido_LanzaExcepcion(int? idUsuario, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => controlador.RegistrarMedicion(idUsuario, DatosFicticios.Medicion()));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.IsFalse(File.Exists(ArchivoMediciones));
    }

    [TestMethod]
    public void RegistrarMedicion_DatosNulos_LanzaArgumentNullException()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act y Assert
        Assert.ThrowsExactly<ArgumentNullException>(() => controlador.RegistrarMedicion(1, null!));
    }

    [TestMethod]
    public void RegistrarMedicion_ReglasDeFecha_RechazaFuturasYAnterioresAlNacimiento()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosMedicion valida = DatosFicticios.Medicion();

        // Act
        var futura = Assert.ThrowsExactly<ArgumentException>(
            () => controlador.RegistrarMedicion(1, valida with { FechaMedicion = DateTime.Now.AddHours(1) }));
        var antesDeNacer = Assert.ThrowsExactly<ArgumentException>(
            () => controlador.RegistrarMedicion(1, valida with { FechaMedicion = DatosFicticios.Nacimiento.AddDays(-1) }));
        MedicionFisica alNacer = controlador.RegistrarMedicion(1, valida with { FechaMedicion = DatosFicticios.Nacimiento });

        // Assert
        Assert.AreEqual("La fecha de la medición no puede ser futura.", futura.Message);
        Assert.AreEqual("La fecha de la medición no puede ser anterior a la fecha de nacimiento del usuario.", antesDeNacer.Message);
        Assert.AreEqual(1, alNacer.Id);
    }

    [TestMethod]
    [DataRow("peso", 0, "El peso debe ser mayor que 0 y menor o igual a 700.")]
    [DataRow("peso", 700.01, "El peso debe ser mayor que 0 y menor o igual a 700.")]
    [DataRow("peso", 70.123, "El peso admite como máximo 2 decimales.")]
    [DataRow("estatura", 0, "La estatura debe estar entre 100 y 300 centímetros. Por ejemplo: 175.")]
    [DataRow("estatura", 1.75, "La estatura debe estar entre 100 y 300 centímetros. Por ejemplo: 175.")]
    [DataRow("estatura", 99.99, "La estatura debe estar entre 100 y 300 centímetros. Por ejemplo: 175.")]
    [DataRow("estatura", 300.5, "La estatura debe estar entre 100 y 300 centímetros. Por ejemplo: 175.")]
    [DataRow("cintura", 0, "La cintura debe ser mayor que 0 y menor o igual a 300.")]
    [DataRow("grasa", 0, "El porcentaje de grasa debe ser mayor que 0 y menor que 100.")]
    [DataRow("grasa", 100, "El porcentaje de grasa debe ser mayor que 0 y menor que 100.")]
    [DataRow("grasa", 20.555, "El porcentaje de grasa admite como máximo 2 decimales.")]
    public void RegistrarMedicion_MedidaInvalida_LanzaExcepcion(string medida, double valor, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();
        decimal v = (decimal)valor;

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.RegistrarMedicion(1, DatosFicticios.Medicion(
            pesoKg: medida == "peso" ? v : 70m,
            estaturaCm: medida == "estatura" ? v : 170m,
            cinturaCm: medida == "cintura" ? v : null,
            porcentajeGrasa: medida == "grasa" ? v : null)));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.IsFalse(controlador.HayMediciones());
    }

    [TestMethod]
    public void RegistrarMedicion_ValoresLimite_SeAceptan()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        MedicionFisica medicion = controlador.RegistrarMedicion(1,
            DatosFicticios.Medicion(pesoKg: 700m, estaturaCm: 300m, cinturaCm: 0.01m, porcentajeGrasa: 99.99m));

        MedicionFisica estaturaMinima = controlador.RegistrarMedicion(2, DatosFicticios.Medicion(estaturaCm: 100m));

        // Assert
        Assert.AreEqual(700m, medicion.PesoKg);
        Assert.AreEqual(99.99m, medicion.PorcentajeGrasa);
        Assert.AreEqual(100m, estaturaMinima.EstaturaCm);
    }

    [TestMethod]
    public void MedicionGuardadaConEstaturaMenorAlMinimo_SeConserva()
    {
        // Arrange: un dato histórico escrito en metros, anterior a la validación.
        DateTime fecha = DateTime.Today.AddDays(-5);
        new MedicionRepository(Carpeta).GuardarMediciones(
            [new MedicionFisica(1, 1, fecha, fecha, 70m, 1.75m, null, null, null, null, null, null)]);

        // Act
        var controlador = CrearControlador();
        MedicionFisica nueva = controlador.RegistrarMedicion(1, DatosFicticios.Medicion());

        // Assert
        Assert.IsFalse(controlador.DatosRecuperadosDelRespaldo);
        Assert.AreEqual(1.75m, controlador.ObtenerMedicion(1, 1).EstaturaCm);
        Assert.AreEqual(2, nueva.Id);
    }

    [TestMethod]
    public void RegistrarMedicion_MismaFechaYHora_SoloSeRechazaParaElMismoUsuario()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosMedicion datos = DatosFicticios.Medicion();
        controlador.RegistrarMedicion(1, datos);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.RegistrarMedicion(1, datos));
        MedicionFisica otroUsuario = controlador.RegistrarMedicion(2, datos);
        MedicionFisica otraHora = controlador.RegistrarMedicion(1, datos with { FechaMedicion = datos.FechaMedicion.AddMinutes(1) });

        // Assert
        Assert.AreEqual($"Ya existe una medición del usuario registrada el {datos.FechaMedicion:dd'/'MM'/'yyyy HH:mm}.", error.Message);
        Assert.AreEqual(2, otroUsuario.Id);
        Assert.AreEqual(3, otraHora.Id);
    }

    [TestMethod]
    public void RegistrarMedicion_FallaElGuardado_NoQuedaEnMemoriaNiConsumeElId()
    {
        // Arrange
        var controlador = CrearControlador();
        controlador.RegistrarMedicion(1, DatosFicticios.Medicion(diasAtras: 2));
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoMediciones, () => error = Assert.Throws<Exception>(
            () => controlador.RegistrarMedicion(1, DatosFicticios.Medicion())));

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.AreEqual(1, controlador.ObtenerMediciones(1).Count);
        Assert.AreEqual(2, controlador.RegistrarMedicion(1, DatosFicticios.Medicion()).Id);
    }

    // ===================== Consultas =====================

    [TestMethod]
    [DataRow(null, null, null, "3|2|4|1")]
    [DataRow(1, null, null, "3|2|1")]
    [DataRow(1, 5, null, "3|2")]
    [DataRow(1, null, 5, "2|1")]
    [DataRow(2, 1, 1, "")]
    public void ObtenerMediciones_FiltraYOrdenaDeLaMasReciente(int? idUsuario, int? desdeDiasAtras, int? hastaDiasAtras, string esperadas)
    {
        // Arrange
        GuardarMediciones((1, 1, 10), (2, 1, 5), (3, 1, 1), (4, 2, 7));
        var controlador = CrearControlador();

        // Act
        List<MedicionFisica> mediciones = controlador.ObtenerMediciones(
            idUsuario,
            desdeDiasAtras == null ? null : DateTime.Today.AddDays(-desdeDiasAtras.Value),
            hastaDiasAtras == null ? null : DateTime.Today.AddDays(-hastaDiasAtras.Value));

        // Assert
        Assert.AreEqual(esperadas, string.Join('|', mediciones.Select(m => m.Id)));
    }

    [TestMethod]
    public void ConsultasIndividuales_RespetanLaPropiedadDeLaMedicion()
    {
        // Arrange
        GuardarMediciones((1, 1, 10), (2, 1, 5), (3, 2, 7));
        var controlador = CrearControlador();

        // Act
        var deOtroUsuario = Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerMedicion(1, 3));
        var idInvalido = Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerMedicion(1, 0));

        // Assert
        Assert.AreEqual("La medición seleccionada no existe.", deOtroUsuario.Message);
        Assert.AreEqual("La medición seleccionada no es válida.", idInvalido.Message);
        Assert.AreEqual(2, controlador.ObtenerUltimaMedicion(1)?.Id);
        Assert.IsTrue(controlador.HayMediciones(2));
        Assert.IsFalse(CrearControladorSinMediciones().HayMediciones());
        Assert.ThrowsExactly<ArgumentException>(
            () => controlador.ObtenerMediciones(desde: DateTime.Today, hasta: DateTime.Today.AddDays(-1)));
        Assert.ThrowsExactly<ArgumentException>(() => controlador.HayMediciones(0));
    }

    private MedicionController CrearControladorSinMediciones() =>
        new(new MedicionRepository(Subcarpeta("sin-mediciones")), DatosFicticios.BusquedaDeUsuarios(usuarios));

    [TestMethod]
    public void Constructor_ArchivoPrincipalDanado_PermiteConsultarPeroNoRegistrar()
    {
        // Arrange: el respaldo conserva la primera medición.
        GuardarMediciones((1, 1, 10));
        GuardarMediciones((1, 1, 10), (2, 1, 5));
        File.WriteAllText(ArchivoMediciones, "[ dañado");

        // Act
        var controlador = CrearControlador();

        // Assert
        Assert.IsTrue(controlador.DatosRecuperadosDelRespaldo);
        Assert.AreEqual(1, controlador.ObtenerMediciones(1).Count);
        Assert.ThrowsExactly<InvalidOperationException>(() => controlador.RegistrarMedicion(1, DatosFicticios.Medicion()));
    }

    // ===================== Notificador de mediciones =====================

    [TestMethod]
    public void NotificadorMediciones_DependenciasNulas_LanzaArgumentNullException()
    {
        // Arrange
        var (_, notificaciones, mediciones) = CrearNotificador();

        // Act y Assert
        Assert.AreEqual("notificacionController", Assert.ThrowsExactly<ArgumentNullException>(
            () => new NotificadorMediciones(null!, mediciones)).ParamName);
        Assert.AreEqual("medicionController", Assert.ThrowsExactly<ArgumentNullException>(
            () => new NotificadorMediciones(notificaciones, null!)).ParamName);
    }

    [TestMethod]
    public void NotificadorMediciones_RegistrarMedicion_GeneraLaNotificacion()
    {
        // Arrange
        var (notificador, notificaciones, _) = CrearNotificador();
        DatosMedicion datos = DatosFicticios.Medicion(diasAtras: 3);

        // Act
        ResultadoMedicion resultado = notificador.RegistrarMedicion(1, datos);

        // Assert
        Assert.IsFalse(resultado.NotificacionPendiente);
        Notificacion notificacion = notificaciones.ObtenerNotificacionesUsuario(1).Single();
        Assert.AreEqual(TipoNotificacion.MedicionRegistrada, notificacion.Tipo);
        Assert.AreEqual(resultado.Medicion.Id, notificacion.IdOrigen);
        Assert.AreEqual(resultado.Medicion.FechaRegistro, notificacion.Fecha);
        Assert.AreEqual(
            $"Se registró una nueva medición física con fecha del {datos.FechaMedicion:dd'/'MM'/'yyyy}. " +
            "Puedes consultarla en tu historial de mediciones.", notificacion.Mensaje);
    }

    [TestMethod]
    public void NotificadorMediciones_MedicionInvalida_NoGeneraNotificacion()
    {
        // Arrange
        var (notificador, notificaciones, _) = CrearNotificador();

        // Act
        Assert.ThrowsExactly<ArgumentException>(() => notificador.RegistrarMedicion(1, DatosFicticios.Medicion(pesoKg: 0m)));

        // Assert
        Assert.IsFalse(notificaciones.TieneNotificaciones(1));
    }

    [TestMethod]
    public void NotificadorMediciones_NotificacionNoSePuedeGuardar_ConservaLaMedicionYLaSincronizaDespues()
    {
        // Arrange: el archivo de notificaciones existe y es de solo lectura.
        var (notificador, notificaciones, mediciones) = CrearNotificador();
        notificaciones.Registrar([new DatosNotificacion(2, TipoNotificacion.MetaCumplida, 1, "Título", "Mensaje", DateTime.Now)]);
        ResultadoMedicion? resultado = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoNotificaciones,
            () => resultado = notificador.RegistrarMedicion(1, DatosFicticios.Medicion()));
        List<Notificacion> sincronizadas = notificador.SincronizarNotificaciones(1);
        List<Notificacion> repetidas = notificador.SincronizarNotificaciones(1);

        // Assert
        Assert.IsTrue(resultado!.NotificacionPendiente);
        Assert.IsTrue(mediciones.HayMediciones(1));
        Assert.AreEqual(resultado.Medicion.Id, sincronizadas.Single().IdOrigen);
        Assert.AreEqual(0, repetidas.Count);
    }

    [TestMethod]
    public void NotificadorMediciones_NotificacionesRecuperadasDelRespaldo_DejaLaNotificacionPendiente()
    {
        // Arrange
        var original = new NotificacionController(new NotificacionRepository(Carpeta));
        original.Registrar([new DatosNotificacion(2, TipoNotificacion.MetaCumplida, 1, "Uno", "Mensaje", DateTime.Now)]);
        original.Registrar([new DatosNotificacion(2, TipoNotificacion.MetaCumplida, 2, "Dos", "Mensaje", DateTime.Now)]);
        File.WriteAllText(ArchivoNotificaciones, "[ dañado");
        var (notificador, _, _) = CrearNotificador();

        // Act
        ResultadoMedicion resultado = notificador.RegistrarMedicion(1, DatosFicticios.Medicion());

        // Assert
        Assert.IsTrue(resultado.NotificacionPendiente);
        Assert.AreEqual(1, resultado.Medicion.Id);
    }

    [TestMethod]
    public void NotificadorMediciones_Sincronizar_RechazaUsuarioInvalidoYMedicionesDeRespaldo()
    {
        // Arrange
        GuardarMediciones((1, 1, 10));
        GuardarMediciones((1, 1, 10), (2, 1, 5));
        File.WriteAllText(ArchivoMediciones, "[ dañado");
        var (notificador, notificaciones, _) = CrearNotificador();

        // Act
        var usuario = Assert.ThrowsExactly<ArgumentException>(() => notificador.SincronizarNotificaciones(0));
        var respaldo = Assert.ThrowsExactly<InvalidOperationException>(() => notificador.SincronizarNotificaciones(1));

        // Assert
        Assert.AreEqual("El usuario seleccionado no es válido.", usuario.Message);
        StringAssert.Contains(respaldo.Message, "copia de respaldo");
        Assert.IsFalse(notificaciones.TieneNotificaciones(1));
    }
}
