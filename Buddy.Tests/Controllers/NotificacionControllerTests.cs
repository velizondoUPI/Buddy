using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Tests.Infraestructura;
using Moq;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="NotificacionController"/> y de <see cref="NotificadorRutinas"/>: registro por lotes,
/// prevención de eventos duplicados, filtros, propiedad de las notificaciones, lectura, persistencia,
/// respaldos y notificaciones generadas al asignar rutinas.
/// </summary>
[TestClass]
public sealed class NotificacionControllerTests : PruebaConDatosTemporales
{
    private string ArchivoNotificaciones => Path.Combine(Carpeta, "notificaciones.json");

    private NotificacionController CrearControlador() => new(new NotificacionRepository(Carpeta));

    private static DatosNotificacion Datos(
        int idOrigen = 1,
        int idUsuario = 1,
        TipoNotificacion tipo = TipoNotificacion.RutinaAsignada,
        int diasAtras = 0,
        string titulo = "Título ficticio",
        string mensaje = "Mensaje ficticio.") =>
        new(idUsuario, tipo, idOrigen, titulo, mensaje, DateTime.Today.AddDays(-diasAtras).AddHours(9));

    // Notificaciones 1 a 3 del usuario 1 (la 2 leída) y 4 del usuario 2.
    private NotificacionController CrearControladorConNotificaciones()
    {
        var controlador = CrearControlador();
        controlador.Registrar(
        [
            Datos(1, tipo: TipoNotificacion.RutinaAsignada, diasAtras: 10),
            Datos(1, tipo: TipoNotificacion.MetaCumplida, diasAtras: 5),
            Datos(1, tipo: TipoNotificacion.InsigniaLogro, diasAtras: 1),
            Datos(1, idUsuario: 2, tipo: TipoNotificacion.MedicionRegistrada, diasAtras: 1)
        ]);
        controlador.MarcarComoLeida(1, 2);
        return controlador;
    }

    private static string Ids(IEnumerable<Notificacion> notificaciones) =>
        string.Join('|', notificaciones.Select(n => n.Id));

    // ===================== Constructor y carga =====================

    [TestMethod]
    public void Constructor_RepositorioNulo_LanzaArgumentNullException()
    {
        // Act
        var error = Assert.ThrowsExactly<ArgumentNullException>(() => new NotificacionController(null!));

        // Assert
        Assert.AreEqual("repositorio", error.ParamName);
    }

    [TestMethod]
    [DataRow(true, "El archivo de notificaciones contiene identificadores repetidos.")]
    [DataRow(false, "El archivo de notificaciones contiene un mismo evento notificado más de una vez.")]
    public void Constructor_ArchivoConDuplicados_LanzaInvalidOperationException(bool mismoId, string mensaje)
    {
        // Arrange
        new NotificacionRepository(Carpeta).GuardarNotificaciones(
        [
            new Notificacion(1, 1, TipoNotificacion.MetaCumplida, 5, "Título", "Mensaje", DateTime.Today, null),
            new Notificacion(mismoId ? 1 : 2, 1, TipoNotificacion.MetaCumplida, mismoId ? 6 : 5, "Título", "Mensaje", DateTime.Today, null)
        ]);

        // Act
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => CrearControlador());

        // Assert
        Assert.AreEqual(mensaje, error.Message);
    }

    // ===================== Registro =====================

    [TestMethod]
    public void Registrar_LoteValido_AsignaIdsConsecutivosYLasGuardaSinLeer()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        List<Notificacion> nuevas = controlador.Registrar(
            [Datos(1, titulo: "  Nueva rutina  ", mensaje: "  Revisa tu rutina.  "), Datos(2)]);

        // Assert
        Assert.AreEqual("1|2", Ids(nuevas));
        Assert.AreEqual("Nueva rutina", nuevas[0].Titulo);
        Assert.AreEqual("Revisa tu rutina.", nuevas[0].Mensaje);
        Assert.IsFalse(nuevas[0].Leida);
        Assert.AreEqual(2, CrearControlador().ContarNoLeidas(1));
    }

    [TestMethod]
    public void Registrar_EventoYaNotificado_SoloRegistraLosNuevos()
    {
        // Arrange
        var controlador = CrearControlador();
        controlador.Registrar([Datos(1)]);

        // Act: el mismo evento con otro texto no se repite; otro usuario u otro tipo sí son eventos distintos.
        List<Notificacion> nuevas = controlador.Registrar(
        [
            Datos(1, titulo: "Otro título"),
            Datos(1, idUsuario: 2),
            Datos(1, tipo: TipoNotificacion.MetaCumplida)
        ]);

        // Assert
        Assert.AreEqual("2|3", Ids(nuevas));
        Assert.AreEqual(1, controlador.ObtenerNotificacionesUsuario(1, TipoNotificacion.RutinaAsignada).Count);
    }

    [TestMethod]
    public void Registrar_SoloEventosExistentesOLoteVacio_NoGuarda()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        List<Notificacion> vacio = controlador.Registrar([]);
        bool archivoTrasLoteVacio = File.Exists(ArchivoNotificaciones);
        controlador.Registrar([Datos(1)]);
        string huellaAntes = Huella(ArchivoNotificaciones);
        List<Notificacion> repetido = controlador.Registrar([Datos(1)]);

        // Assert
        Assert.AreEqual(0, vacio.Count);
        Assert.IsFalse(archivoTrasLoteVacio);
        Assert.AreEqual(0, repetido.Count);
        Assert.AreEqual(huellaAntes, Huella(ArchivoNotificaciones));
    }

    [TestMethod]
    public void Registrar_LoteNuloConVaciosOConRepetidos_LanzaExcepcion()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        Assert.ThrowsExactly<ArgumentNullException>(() => controlador.Registrar(null!));
        var conVacios = Assert.ThrowsExactly<ArgumentException>(() => controlador.Registrar([Datos(1), null!]));
        var repetidos = Assert.ThrowsExactly<ArgumentException>(
            () => controlador.Registrar([Datos(1), Datos(1, titulo: "Otro")]));

        // Assert
        Assert.AreEqual("El lote contiene notificaciones vacías.", conVacios.Message);
        Assert.AreEqual("El lote contiene eventos repetidos.", repetidos.Message);
        Assert.IsFalse(File.Exists(ArchivoNotificaciones));
    }

    [TestMethod]
    [DataRow("titulo", "El título de la notificación es obligatorio.")]
    [DataRow("tituloLargo", "El título de la notificación no puede superar 100 caracteres.")]
    [DataRow("mensaje", "El mensaje de la notificación es obligatorio.")]
    [DataRow("mensajeLargo", "El mensaje de la notificación no puede superar 500 caracteres.")]
    [DataRow("usuario", "La notificación debe pertenecer a un usuario.")]
    [DataRow("origen", "La notificación debe indicar el evento que la originó.")]
    [DataRow("tipo", "El tipo de la notificación no es válido.")]
    public void Registrar_DatoInvalido_RechazaTodoElLote(string caso, string mensaje)
    {
        // Arrange: el primer elemento es válido; el lote se valida completo antes de guardar.
        var controlador = CrearControlador();
        DatosNotificacion invalido = Datos(
            idOrigen: caso == "origen" ? 0 : 2,
            idUsuario: caso == "usuario" ? 0 : 1,
            tipo: caso == "tipo" ? (TipoNotificacion)9 : TipoNotificacion.RutinaAsignada,
            titulo: caso switch { "titulo" => " ", "tituloLargo" => new string('t', 101), _ => "Título" },
            mensaje: caso switch { "mensaje" => "", "mensajeLargo" => new string('m', 501), _ => "Mensaje" });

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.Registrar([Datos(1), invalido]));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.IsFalse(controlador.TieneNotificaciones(1));
    }

    [TestMethod]
    public void Registrar_EventoExistenteConDatosInvalidos_TambienSeValida()
    {
        // Arrange
        var controlador = CrearControlador();
        controlador.Registrar([Datos(1)]);

        // Act y Assert
        Assert.ThrowsExactly<ArgumentException>(() => controlador.Registrar([Datos(1, titulo: "")]));
    }

    [TestMethod]
    public void Registrar_FallaElGuardado_NoQuedaEnMemoriaNiConsumeIds()
    {
        // Arrange
        var controlador = CrearControlador();
        controlador.Registrar([Datos(1)]);
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoNotificaciones, () => error = Assert.Throws<Exception>(
            () => controlador.Registrar([Datos(2)])));
        List<Notificacion> reintento = controlador.Registrar([Datos(2)]);

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.AreEqual(2, reintento.Single().Id);
    }

    // ===================== Consultas =====================

    [TestMethod]
    [DataRow(null, null, null, null, "3|2|1")]
    [DataRow((int)TipoNotificacion.MetaCumplida, null, null, null, "2")]
    [DataRow(null, false, null, null, "3|1")]
    [DataRow(null, true, null, null, "2")]
    [DataRow(null, null, 5, null, "3|2")]
    [DataRow(null, null, null, 5, "2|1")]
    [DataRow(null, null, 5, 5, "2")]
    [DataRow((int)TipoNotificacion.RutinaAsignada, null, 5, null, "")]
    public void ObtenerNotificacionesUsuario_CombinaFiltrosYOrdenaDeLaMasReciente(
        int? tipo, bool? leida, int? desdeDiasAtras, int? hastaDiasAtras, string esperadas)
    {
        // Arrange
        var controlador = CrearControladorConNotificaciones();

        // Act
        List<Notificacion> resultado = controlador.ObtenerNotificacionesUsuario(
            1, (TipoNotificacion?)tipo, leida,
            desdeDiasAtras == null ? null : DateTime.Today.AddDays(-desdeDiasAtras.Value),
            hastaDiasAtras == null ? null : DateTime.Today.AddDays(-hastaDiasAtras.Value));

        // Assert
        Assert.AreEqual(esperadas, Ids(resultado));
    }

    [TestMethod]
    public void ObtenerNotificacionesUsuario_FechasExtremas_NoDesbordan()
    {
        // Arrange
        var controlador = CrearControladorConNotificaciones();

        // Act
        List<Notificacion> todas = controlador.ObtenerNotificacionesUsuario(1, desde: DateTime.MinValue, hasta: DateTime.MaxValue);

        // Assert
        Assert.AreEqual(3, todas.Count);
    }

    [TestMethod]
    [DataRow(0, null, 0, 0, "El usuario seleccionado no es válido.")]
    [DataRow(1, 9, 0, 0, "El tipo seleccionado no es válido.")]
    [DataRow(1, null, 1, 2, "La fecha inicial no puede ser posterior a la fecha final.")]
    public void ObtenerNotificacionesUsuario_FiltroInvalido_LanzaExcepcion(
        int idUsuario, int? tipo, int desdeDiasAtras, int hastaDiasAtras, string mensaje)
    {
        // Arrange: un rango invertido tiene el inicio más reciente que el final.
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerNotificacionesUsuario(
            idUsuario, (TipoNotificacion?)tipo, null,
            DateTime.Today.AddDays(-desdeDiasAtras), DateTime.Today.AddDays(-hastaDiasAtras)));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
    }

    [TestMethod]
    [DataRow(1, 1, null)]
    [DataRow(2, 1, "La notificación seleccionada no existe.")]
    [DataRow(1, 4, "La notificación seleccionada no existe.")]
    [DataRow(1, 0, "La notificación seleccionada no es válida.")]
    [DataRow(0, 1, "El usuario seleccionado no es válido.")]
    public void ObtenerNotificacion_SoloDevuelveLasDelPropioUsuario(int idUsuario, int idNotificacion, string? mensaje)
    {
        // Arrange: la 4 pertenece al usuario 2.
        var controlador = CrearControladorConNotificaciones();

        // Act y Assert
        if (mensaje == null)
            Assert.AreEqual(TipoNotificacion.RutinaAsignada, controlador.ObtenerNotificacion(idUsuario, idNotificacion).Tipo);
        else
            Assert.AreEqual(mensaje, Assert.ThrowsExactly<ArgumentException>(
                () => controlador.ObtenerNotificacion(idUsuario, idNotificacion)).Message);
    }

    [TestMethod]
    public void TieneNotificacionesYContarNoLeidas_CuentanSoloLasDelUsuario()
    {
        // Arrange
        var controlador = CrearControladorConNotificaciones();

        // Act y Assert
        Assert.IsTrue(controlador.TieneNotificaciones(1));
        Assert.IsFalse(controlador.TieneNotificaciones(3));
        Assert.AreEqual(2, controlador.ContarNoLeidas(1));
        Assert.AreEqual(1, controlador.ContarNoLeidas(2));
        Assert.ThrowsExactly<ArgumentException>(() => controlador.ContarNoLeidas(0));
    }

    [TestMethod]
    [DataRow(TipoNotificacion.RutinaAsignada, "Rutina asignada")]
    [DataRow(TipoNotificacion.MetaCumplida, "Meta cumplida")]
    [DataRow(TipoNotificacion.InsigniaLogro, "Insignia por logro")]
    [DataRow(TipoNotificacion.MedicionRegistrada, "Medición física")]
    [DataRow(TipoNotificacion.PagoRegistrado, "Pago registrado")]
    [DataRow(TipoNotificacion.MensualidadPorVencer, "Mensualidad por vencer")]
    [DataRow(TipoNotificacion.MensualidadVencida, "Mensualidad vencida")]
    public void NombreTipo_DevuelveElNombreParaMostrar(TipoNotificacion tipo, string nombre)
    {
        // Act y Assert
        Assert.AreEqual(nombre, NotificacionController.NombreTipo(tipo));
    }

    [TestMethod]
    public void NombreTipo_TipoInvalido_LanzaArgumentOutOfRangeException()
    {
        // Act y Assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => NotificacionController.NombreTipo((TipoNotificacion)9));
    }

    // ===================== Notificaciones financieras =====================

    [TestMethod]
    [DataRow(TipoNotificacion.RutinaAsignada, false)]
    [DataRow(TipoNotificacion.MetaCumplida, false)]
    [DataRow(TipoNotificacion.InsigniaLogro, false)]
    [DataRow(TipoNotificacion.MedicionRegistrada, false)]
    [DataRow(TipoNotificacion.PagoRegistrado, true)]
    [DataRow(TipoNotificacion.MensualidadPorVencer, true)]
    [DataRow(TipoNotificacion.MensualidadVencida, true)]
    public void EsFinanciera_SoloReconoceLosTiposDeMensualidades(TipoNotificacion tipo, bool esperado)
    {
        // Act y Assert
        Assert.AreEqual(esperado, NotificacionController.EsFinanciera(tipo));
    }

    [TestMethod]
    public void SinIncluirFinancieras_NoSeConsultanEnElHistorialNiPorIdentificador()
    {
        // Arrange: la notificación 1 es de una rutina, la 2 y la 3 son financieras.
        var controlador = CrearControlador();
        controlador.Registrar(
        [
            Datos(1),
            Datos(1, tipo: TipoNotificacion.PagoRegistrado),
            Datos(1, idUsuario: 2, tipo: TipoNotificacion.MensualidadVencida)
        ]);

        // Act y Assert
        Assert.AreEqual("1", Ids(controlador.ObtenerNotificacionesUsuario(1, incluirFinancieras: false)));
        Assert.AreEqual("", Ids(controlador.ObtenerNotificacionesUsuario(1, TipoNotificacion.PagoRegistrado, incluirFinancieras: false)));
        Assert.AreEqual(1, controlador.ContarNoLeidas(1, incluirFinancieras: false));
        Assert.IsFalse(controlador.TieneNotificaciones(2, incluirFinancieras: false));
        Assert.AreEqual("La notificación seleccionada no existe.", Assert.ThrowsExactly<ArgumentException>(
            () => controlador.ObtenerNotificacion(1, 2, incluirFinancieras: false)).Message);
        Assert.AreEqual(2, controlador.ObtenerNotificacion(1, 2).Id);
        Assert.AreEqual(2, controlador.ContarNoLeidas(1));
    }

    [TestMethod]
    public void ObtenerNotificacionesFinancieras_IncluyeATodosLosSociosDeLaMasReciente()
    {
        // Arrange
        var controlador = CrearControlador();
        controlador.Registrar(
        [
            Datos(1, tipo: TipoNotificacion.PagoRegistrado, diasAtras: 5),
            Datos(1, idUsuario: 2, tipo: TipoNotificacion.MensualidadVencida, diasAtras: 1),
            Datos(1, idUsuario: 2, tipo: TipoNotificacion.MetaCumplida),
            Datos(1, tipo: TipoNotificacion.MensualidadPorVencer, diasAtras: 1)
        ]);

        // Act y Assert
        Assert.AreEqual("4|2|1", Ids(controlador.ObtenerNotificacionesFinancieras()));
    }

    // ===================== Lectura =====================

    [TestMethod]
    public void MarcarComoLeida_GuardaLaFechaDeLecturaYNoReescribeSiYaEstaLeida()
    {
        // Arrange
        var controlador = CrearControladorConNotificaciones();

        // Act
        Notificacion leida = controlador.MarcarComoLeida(1, 1);
        string huella = Huella(ArchivoNotificaciones);
        Notificacion otraVez = controlador.MarcarComoLeida(1, 1);

        // Assert
        Assert.IsTrue(leida.Leida);
        Assert.AreEqual(leida.FechaLectura, otraVez.FechaLectura);
        Assert.AreEqual(huella, Huella(ArchivoNotificaciones));
        Assert.AreEqual(1, CrearControlador().ContarNoLeidas(1));
    }

    [TestMethod]
    public void MarcarComoLeida_NotificacionDeOtroUsuario_LanzaExcepcion()
    {
        // Arrange
        var controlador = CrearControladorConNotificaciones();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.MarcarComoLeida(1, 4));

        // Assert
        Assert.AreEqual("La notificación seleccionada no existe.", error.Message);
        Assert.AreEqual(1, controlador.ContarNoLeidas(2));
    }

    [TestMethod]
    public void MarcarTodasComoLeidas_SoloAfectaAlUsuarioYDevuelveCuantasCambiaron()
    {
        // Arrange
        var controlador = CrearControladorConNotificaciones();

        // Act
        int primera = controlador.MarcarTodasComoLeidas(1);
        int segunda = controlador.MarcarTodasComoLeidas(1);

        // Assert
        Assert.AreEqual(2, primera);
        Assert.AreEqual(0, segunda);
        Assert.AreEqual(0, CrearControlador().ContarNoLeidas(1));
        Assert.AreEqual(1, controlador.ContarNoLeidas(2));
    }

    [TestMethod]
    public void MarcarComoLeida_FallaElGuardado_LaConservaSinLeer()
    {
        // Arrange
        var controlador = CrearControladorConNotificaciones();
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoNotificaciones, () => error = Assert.Throws<Exception>(
            () => controlador.MarcarTodasComoLeidas(1)));

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.AreEqual(2, controlador.ContarNoLeidas(1));
    }

    [TestMethod]
    public void Constructor_ArchivoPrincipalDanado_PermiteConsultarPeroNoModificar()
    {
        // Arrange: el respaldo conserva la primera notificación.
        // Se fechan el día anterior para que la lectura (DateTime.Now) nunca sea anterior a la notificación,
        // sin importar la hora ni la zona horaria en que se ejecute la prueba.
        var original = CrearControlador();
        original.Registrar([Datos(1, diasAtras: 1)]);
        original.Registrar([Datos(2, diasAtras: 1)]);
        File.WriteAllText(ArchivoNotificaciones, "[ dañado");

        // Act
        var recuperado = CrearControlador();

        // Assert
        Assert.IsTrue(recuperado.DatosRecuperadosDelRespaldo);
        Assert.AreEqual(1, recuperado.ObtenerNotificacionesUsuario(1).Count);
        Assert.ThrowsExactly<InvalidOperationException>(() => recuperado.MarcarComoLeida(1, 1));
        Assert.IsFalse(recuperado.ObtenerNotificacion(1, 1).Leida);
    }

    // ===================== Notificador de rutinas =====================

    // Prepara un entrenador, dos usuarios y una rutina, y crea el notificador sobre la carpeta temporal.
    private (NotificadorRutinas Notificador, NotificacionController Notificaciones, AsignacionRutinaController Asignaciones)
        CrearNotificadorRutinas()
    {
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1));
        UsuarioController usuarios = File.Exists(Path.Combine(Carpeta, "usuarios.json"))
            ? new UsuarioController(new UsuarioRepository(Carpeta))
            : DatosFicticios.UsuariosRegistrados(Carpeta);
        var entrenadores = new EntrenadorController(new EntrenadorRepository(Carpeta), Mock.Of<ICuentasRegistradas>());
        var rutinas = new RutinaController(new RutinaRepository(Carpeta), entrenadores);
        if (!rutinas.HayRutinasRegistradas(incluirEliminadas: true))
            DatosFicticios.CrearRutina(rutinas);
        var asignaciones = new AsignacionRutinaController(
            new AsignacionRutinaRepository(Carpeta), DatosFicticios.BusquedaDeUsuarios(usuarios), entrenadores, rutinas);
        NotificacionController notificaciones = CrearControlador();
        return (new NotificadorRutinas(notificaciones, asignaciones, rutinas), notificaciones, asignaciones);
    }

    [TestMethod]
    public void NotificadorRutinas_AsignarRutina_GeneraLaNotificacionDelUsuario()
    {
        // Arrange
        var (notificador, notificaciones, _) = CrearNotificadorRutinas();
        DateTime inicio = DateTime.Today;
        DateTime fin = DateTime.Today.AddDays(30);

        // Act
        ResultadoAsignacion resultado = notificador.AsignarRutina(1, 1, 1, inicio, fin, 3, null);

        // Assert
        Assert.IsFalse(resultado.NotificacionPendiente);
        Notificacion notificacion = notificaciones.ObtenerNotificacionesUsuario(1).Single();
        Assert.AreEqual(TipoNotificacion.RutinaAsignada, notificacion.Tipo);
        Assert.AreEqual(resultado.Asignacion.Id, notificacion.IdOrigen);
        Assert.AreEqual("Nueva rutina asignada", notificacion.Titulo);
        Assert.AreEqual(
            $"Se te asignó la rutina \"Rutina Ficticia\" del {inicio:dd'/'MM'/'yyyy} al {fin:dd'/'MM'/'yyyy}, " +
            "con una frecuencia de 3 días por semana.", notificacion.Mensaje);
        Assert.IsFalse(notificaciones.TieneNotificaciones(2));
    }

    [TestMethod]
    public void NotificadorRutinas_AsignacionInvalida_NoGeneraNotificacion()
    {
        // Arrange
        var (notificador, notificaciones, _) = CrearNotificadorRutinas();

        // Act
        Assert.ThrowsExactly<ArgumentException>(
            () => notificador.AsignarRutina(99, 1, 1, DateTime.Today, DateTime.Today, 1, null));

        // Assert
        Assert.IsFalse(notificaciones.TieneNotificaciones(99));
        Assert.IsFalse(File.Exists(ArchivoNotificaciones));
    }

    [TestMethod]
    public void NotificadorRutinas_NotificacionNoSePuedeGuardar_ConservaLaAsignacionYLaSincronizaDespues()
    {
        // Arrange: el archivo de notificaciones existe y es de solo lectura.
        var (notificador, notificaciones, asignaciones) = CrearNotificadorRutinas();
        notificaciones.Registrar([Datos(50, idUsuario: 2)]);
        ResultadoAsignacion? resultado = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoNotificaciones,
            () => resultado = notificador.AsignarRutina(1, 1, 1, DateTime.Today, DateTime.Today, 1, null));
        List<Notificacion> sincronizadas = notificador.SincronizarNotificaciones(1);
        List<Notificacion> repetidas = notificador.SincronizarNotificaciones(1);

        // Assert
        Assert.IsTrue(resultado!.NotificacionPendiente);
        Assert.IsNotNull(asignaciones.ObtenerAsignacionPorId(resultado.Asignacion.Id));
        StringAssert.Contains(sincronizadas.Single().Mensaje, "con una frecuencia de 1 día por semana.");
        Assert.AreEqual(0, repetidas.Count);
    }

    [TestMethod]
    public void NotificadorRutinas_NotificacionesRecuperadasDelRespaldo_DejaLaNotificacionPendiente()
    {
        // Arrange
        var original = CrearControlador();
        original.Registrar([Datos(50, idUsuario: 2)]);
        original.Registrar([Datos(51, idUsuario: 2)]);
        File.WriteAllText(ArchivoNotificaciones, "[ dañado");
        var (notificador, _, _) = CrearNotificadorRutinas();

        // Act
        ResultadoAsignacion resultado = notificador.AsignarRutina(1, 1, 1, DateTime.Today, DateTime.Today, 1, null);

        // Assert
        Assert.IsTrue(resultado.NotificacionPendiente);
        Assert.AreEqual(1, resultado.Asignacion.Id);
    }

    [TestMethod]
    public void NotificadorRutinas_RutinaInexistente_NoInventaSuNombre()
    {
        // Arrange: una asignación antigua apunta a una rutina que ya no existe.
        DatosFicticios.GuardarAsignaciones(Carpeta,
            DatosFicticios.Asignacion(1, 99, DateTime.Today.AddDays(-10), DateTime.Today.AddDays(-1)));
        var (notificador, _, _) = CrearNotificadorRutinas();

        // Act
        List<Notificacion> sincronizadas = notificador.SincronizarNotificaciones(1);

        // Assert
        StringAssert.StartsWith(sincronizadas.Single().Mensaje, "Se te asignó una rutina del ");
        Assert.ThrowsExactly<ArgumentException>(() => notificador.SincronizarNotificaciones(0));
    }

    [TestMethod]
    public void NotificadorRutinas_DependenciasNulas_LanzaArgumentNullException()
    {
        // Arrange
        var (_, notificaciones, asignaciones) = CrearNotificadorRutinas();
        var rutinas = new RutinaController(
            new RutinaRepository(Carpeta),
            new EntrenadorController(new EntrenadorRepository(Carpeta), Mock.Of<ICuentasRegistradas>()));

        // Act y Assert
        Assert.AreEqual("notificacionController", Assert.ThrowsExactly<ArgumentNullException>(
            () => new NotificadorRutinas(null!, asignaciones, rutinas)).ParamName);
        Assert.AreEqual("asignacionController", Assert.ThrowsExactly<ArgumentNullException>(
            () => new NotificadorRutinas(notificaciones, null!, rutinas)).ParamName);
        Assert.AreEqual("rutinaController", Assert.ThrowsExactly<ArgumentNullException>(
            () => new NotificadorRutinas(notificaciones, asignaciones, null!)).ParamName);
    }
}
