using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Tests.Infraestructura;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="InsigniaController"/> y de su relación con metas y notificaciones mediante
/// <see cref="NotificadorLogros"/>: condiciones de cada insignia, evidencia y fecha de obtención,
/// separación entre logros e incumplimientos, duplicados, consultas, persistencia y errores.
/// </summary>
[TestClass]
public sealed class InsigniaControllerTests : PruebaConDatosTemporales
{
    private UsuarioController usuarios = null!;
    private MetaController metas = null!;
    private NotificacionController notificaciones = null!;

    private string ArchivoInsignias => Path.Combine(Carpeta, "insignias_usuarios.json");
    private string ArchivoNotificaciones => Path.Combine(Carpeta, "notificaciones.json");

    [TestInitialize]
    public void PrepararUsuarios() => usuarios = DatosFicticios.UsuariosRegistrados(Carpeta);

    // Crea los controladores desde los archivos de la carpeta temporal.
    private InsigniaController CrearControlador()
    {
        metas = new MetaController(new MetaRepository(Carpeta), DatosFicticios.BusquedaDeUsuarios(usuarios));
        notificaciones = new NotificacionController(new NotificacionRepository(Carpeta));
        return new InsigniaController(new InsigniaUsuarioRepository(Carpeta), metas);
    }

    // Recrea todos los controladores y los conecta en un notificador.
    private NotificadorLogros CrearNotificador()
    {
        InsigniaController insignias = CrearControlador();
        return new NotificadorLogros(metas, insignias, notificaciones);
    }

    private static int[] Ids(IEnumerable<InsigniaObtenida> insignias) =>
        insignias.Select(i => i.Insignia.Id).ToArray();

    // Metas cumplidas del usuario 1, creadas hace 80 días, con plazo hasta hoy y cumplidas en los días indicados.
    private static MetaPersonal[] Cumplidas(params int[] diasCumplimiento) =>
        diasCumplimiento.Select((dia, i) => DatosFicticios.Meta(i + 1, -80, 0, actual: 10m, diaActualizacion: dia)).ToArray();

    // ===================== Constructor y carga =====================

    [TestMethod]
    public void Constructor_DependenciasNulas_LanzaArgumentNullException()
    {
        // Arrange
        CrearControlador();

        // Act
        var sinRepositorio = Assert.ThrowsExactly<ArgumentNullException>(() => new InsigniaController(null!, metas));
        var sinMetas = Assert.ThrowsExactly<ArgumentNullException>(
            () => new InsigniaController(new InsigniaUsuarioRepository(Carpeta), null!));

        // Assert
        Assert.AreEqual("repositorio", sinRepositorio.ParamName);
        Assert.AreEqual("metaController", sinMetas.ParamName);
    }

    [TestMethod]
    [DataRow(1, CatalogoInsignias.Constancia, "El archivo de insignias contiene identificadores de asignación repetidos.")]
    [DataRow(2, CatalogoInsignias.PrimerLogro, "El archivo de insignias contiene una misma insignia repetida para un usuario.")]
    public void Constructor_ArchivoConDuplicados_LanzaInvalidOperationException(
        int idSegunda, int insigniaSegunda, string mensaje)
    {
        // Arrange: la segunda asignación repite el identificador o la insignia del usuario.
        new InsigniaUsuarioRepository(Carpeta).GuardarInsignias(
        [
            new InsigniaUsuario(1, 1, CatalogoInsignias.PrimerLogro, 1, DateTime.Today),
            new InsigniaUsuario(idSegunda, 1, insigniaSegunda, 1, DateTime.Today)
        ]);

        // Act
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => CrearControlador());

        // Assert
        Assert.AreEqual(mensaje, error.Message);
    }

    // ===================== Insignias por logro =====================

    [TestMethod]
    public void EvaluarInsignias_SinMetasCumplidas_NoOtorgaNiGuarda()
    {
        // Arrange
        DatosFicticios.GuardarMetas(Carpeta, DatosFicticios.Meta(1, -5, 10));
        var controlador = CrearControlador();

        // Act
        List<InsigniaObtenida> otorgadas = controlador.EvaluarInsignias(1);

        // Assert
        Assert.AreEqual(0, otorgadas.Count);
        Assert.IsFalse(File.Exists(ArchivoInsignias));
    }

    [TestMethod]
    public void EvaluarInsignias_PrimeraMetaCumplida_OtorgaPrimerLogroConLaMetaComoEvidencia()
    {
        // Arrange: cumplida al final del plazo, sin superar el objetivo.
        MetaPersonal meta = Cumplidas(-1)[0];
        DatosFicticios.GuardarMetas(Carpeta, meta);
        var controlador = CrearControlador();

        // Act
        List<InsigniaObtenida> otorgadas = controlador.EvaluarInsignias(1);

        // Assert
        InsigniaObtenida primerLogro = otorgadas.Single();
        Assert.AreEqual(CatalogoInsignias.PrimerLogro, primerLogro.Insignia.Id);
        Assert.AreEqual(1, primerLogro.IdMetaOrigen);
        Assert.AreEqual(meta.FechaCumplimiento, primerLogro.FechaObtencion);
        StringAssert.StartsWith(primerLogro.Mensaje, "¡Felicidades! Obtuviste la insignia \"Primer logro\".");
        Assert.AreEqual(1, CrearControlador().ObtenerInsigniasUsuario(1).Count);
    }

    [TestMethod]
    [DataRow(-40, true)]
    [DataRow(-39, false)]
    public void EvaluarInsignias_AntesDeTiempo_RequiereLaPrimeraMitadDelPlazo(int diaCumplimiento, bool otorgada)
    {
        // Arrange: plazo de 80 días; el día -40 es exactamente la mitad.
        DatosFicticios.GuardarMetas(Carpeta, Cumplidas(diaCumplimiento));
        var controlador = CrearControlador();

        // Act
        int[] ids = Ids(controlador.EvaluarInsignias(1));

        // Assert
        Assert.AreEqual(otorgada, ids.Contains(CatalogoInsignias.AntesDeTiempo));
    }

    [TestMethod]
    [DataRow(0, 10, 10, false)]
    [DataRow(0, 10, 11, true)]
    [DataRow(80, 70, 70, false)]
    [DataRow(80, 70, 69, true)]
    public void EvaluarInsignias_ObjetivoSuperado_RequiereSuperarEstrictamenteElObjetivo(
        int inicial, int objetivo, int alcanzado, bool otorgada)
    {
        // Arrange
        DatosFicticios.GuardarMetas(Carpeta,
            DatosFicticios.Meta(1, -80, 0, inicial: inicial, objetivo: objetivo, actual: alcanzado, diaActualizacion: -1));
        var controlador = CrearControlador();

        // Act
        int[] ids = Ids(controlador.EvaluarInsignias(1));

        // Assert
        Assert.AreEqual(otorgada, ids.Contains(CatalogoInsignias.ObjetivoSuperado));
    }

    [TestMethod]
    [DataRow(4, false)]
    [DataRow(5, true)]
    public void EvaluarInsignias_Constancia_RequiereCincoMetasYUsaLaQuintaComoEvidencia(int cumplidas, bool otorgada)
    {
        // Arrange: las metas se cumplen en días distintos; la de mayor Id es la más antigua.
        DatosFicticios.GuardarMetas(Carpeta, Cumplidas(Enumerable.Range(1, cumplidas).Select(d => -d).ToArray()));
        var controlador = CrearControlador();

        // Act
        List<InsigniaObtenida> otorgadas = controlador.EvaluarInsignias(1);

        // Assert
        InsigniaObtenida? constancia = otorgadas.SingleOrDefault(i => i.Insignia.Id == CatalogoInsignias.Constancia);
        Assert.AreEqual(otorgada, constancia != null);
        Assert.AreEqual(cumplidas, otorgadas.Single(i => i.Insignia.Id == CatalogoInsignias.PrimerLogro).IdMetaOrigen);
        if (otorgada)
            Assert.AreEqual(1, constancia!.IdMetaOrigen);
    }

    [TestMethod]
    public void EvaluarInsignias_SegundaEvaluacion_NoDuplicaNiReescribe()
    {
        // Arrange
        DatosFicticios.GuardarMetas(Carpeta, Cumplidas(-1));
        var controlador = CrearControlador();
        controlador.EvaluarInsignias(1);
        string huellaAntes = Huella(ArchivoInsignias);

        // Act
        List<InsigniaObtenida> segunda = CrearControlador().EvaluarInsignias(1);

        // Assert
        Assert.AreEqual(0, segunda.Count);
        Assert.AreEqual(huellaAntes, Huella(ArchivoInsignias));
    }

    [TestMethod]
    public void EvaluarInsignias_OtroUsuario_ObtieneSusPropiasInsignias()
    {
        // Arrange: ambos usuarios cumplen una meta.
        DatosFicticios.GuardarMetas(Carpeta,
            DatosFicticios.Meta(1, -80, 0, actual: 10m, diaActualizacion: -1),
            DatosFicticios.Meta(2, -80, 0, idUsuario: 2, actual: 10m, diaActualizacion: -1));
        var controlador = CrearControlador();
        controlador.EvaluarInsignias(1);

        // Act
        List<InsigniaObtenida> delSegundo = controlador.EvaluarInsignias(2);

        // Assert
        Assert.AreEqual(2, delSegundo.Single().IdUsuario);
        Assert.AreEqual(2, delSegundo.Single().IdMetaOrigen);
        Assert.AreEqual(1, controlador.ObtenerInsigniasUsuario(1).Count);
    }

    // ===================== Insignias por incumplimiento =====================

    [TestMethod]
    [DataRow(1, "6")]
    [DataRow(3, "6|7")]
    [DataRow(5, "6|7|8")]
    public void EvaluarInsigniasIncumplimiento_CuentaLasMetasVencidas(int vencidas, string esperadas)
    {
        // Arrange: metas vencidas en días distintos.
        DatosFicticios.GuardarMetas(Carpeta,
            Enumerable.Range(1, vencidas).Select(i => DatosFicticios.Meta(i, -30, -i)).ToArray());
        var controlador = CrearControlador();

        // Act
        List<InsigniaObtenida> otorgadas = controlador.EvaluarInsigniasIncumplimiento(1);

        // Assert: la evidencia de "Objetivo pendiente" es la primera meta en vencer y se obtiene al día siguiente.
        Assert.AreEqual(esperadas, string.Join('|', Ids(otorgadas)));
        InsigniaObtenida pendiente = otorgadas.Single(i => i.Insignia.Id == CatalogoInsignias.ObjetivoPendiente);
        Assert.AreEqual(vencidas, pendiente.IdMetaOrigen);
        Assert.AreEqual(DateTime.Today.AddDays(-vencidas + 1), pendiente.FechaObtencion);
        StringAssert.StartsWith(pendiente.Mensaje, "Recibiste la insignia \"Objetivo pendiente\".");
    }

    [TestMethod]
    public void Evaluar_LogrosEIncumplimientos_SeEvaluanPorSeparado()
    {
        // Arrange: una meta vencida y una cumplida.
        DatosFicticios.GuardarMetas(Carpeta,
            DatosFicticios.Meta(1, -30, -1),
            DatosFicticios.Meta(2, -80, 0, actual: 10m, diaActualizacion: -1));
        var controlador = CrearControlador();

        // Act
        int[] logros = Ids(controlador.EvaluarInsignias(1));
        int[] incumplimientos = Ids(controlador.EvaluarInsigniasIncumplimiento(1));

        // Assert
        CollectionAssert.AreEqual(new[] { CatalogoInsignias.PrimerLogro }, logros);
        CollectionAssert.AreEqual(new[] { CatalogoInsignias.ObjetivoPendiente }, incumplimientos);
        Assert.AreEqual(1, controlador.ObtenerInsigniasUsuario(1, TipoInsignia.Logro).Count);
        Assert.AreEqual(1, controlador.ObtenerInsigniasUsuario(1, TipoInsignia.Incumplimiento).Count);
    }

    // ===================== Errores y consultas =====================

    [TestMethod]
    public void EvaluarInsignias_MetasRecuperadasDelRespaldo_NoOtorgaInsignias()
    {
        // Arrange: el respaldo contiene una versión anterior de las metas.
        DatosFicticios.GuardarMetas(Carpeta, Cumplidas(-1));
        DatosFicticios.GuardarMetas(Carpeta, Cumplidas(-1, -2));
        File.WriteAllText(Path.Combine(Carpeta, "metas_personales.json"), "[ dañado");
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => controlador.EvaluarInsignias(1));

        // Assert
        StringAssert.Contains(error.Message, "copia de respaldo");
        Assert.IsFalse(File.Exists(ArchivoInsignias));
    }

    [TestMethod]
    public void EvaluarInsignias_FallaElGuardado_NoOtorgaYPermiteReintentar()
    {
        // Arrange: ya existe una insignia del usuario 2.
        new InsigniaUsuarioRepository(Carpeta).GuardarInsignias(
            [new InsigniaUsuario(1, 2, CatalogoInsignias.PrimerLogro, 9, DateTime.Today)]);
        DatosFicticios.GuardarMetas(Carpeta, Cumplidas(-1));
        var controlador = CrearControlador();
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoInsignias, () => error = Assert.Throws<Exception>(
            () => controlador.EvaluarInsignias(1)));
        List<InsigniaObtenida> reintento = controlador.EvaluarInsignias(1);

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.AreEqual(1, reintento.Count);
        Assert.AreEqual(2, new InsigniaUsuarioRepository(Carpeta).CargarInsignias().Max(i => i.Id));
    }

    [TestMethod]
    [DataRow(null, 8)]
    [DataRow((int)TipoInsignia.Logro, 5)]
    [DataRow((int)TipoInsignia.Incumplimiento, 3)]
    public void ObtenerCatalogo_FiltraPorTipo(int? tipo, int cantidad)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        IReadOnlyList<Insignia> catalogo = controlador.ObtenerCatalogo((TipoInsignia?)tipo);

        // Assert
        Assert.AreEqual(cantidad, catalogo.Count);
        Assert.IsTrue(catalogo.All(i => tipo == null || i.Tipo == (TipoInsignia)tipo));
    }

    [TestMethod]
    public void Consultas_ParametrosInvalidos_LanzanExcepcion()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var tipo = Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerCatalogo((TipoInsignia)9));
        var usuario = Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerInsigniasUsuario(0));
        var evaluar = Assert.ThrowsExactly<ArgumentException>(() => controlador.EvaluarInsignias(-1));

        // Assert
        Assert.AreEqual("El tipo seleccionado no es válido.", tipo.Message);
        Assert.AreEqual("El usuario seleccionado no es válido.", usuario.Message);
        Assert.AreEqual("El usuario seleccionado no es válido.", evaluar.Message);
    }

    // ===================== Notificador de logros =====================

    [TestMethod]
    public void NotificadorLogros_DependenciasNulas_LanzaArgumentNullException()
    {
        // Arrange
        InsigniaController insignias = CrearControlador();

        // Act y Assert
        Assert.AreEqual("metaController", Assert.ThrowsExactly<ArgumentNullException>(
            () => new NotificadorLogros(null!, insignias, notificaciones)).ParamName);
        Assert.AreEqual("insigniaController", Assert.ThrowsExactly<ArgumentNullException>(
            () => new NotificadorLogros(metas, null!, notificaciones)).ParamName);
        Assert.AreEqual("notificacionController", Assert.ThrowsExactly<ArgumentNullException>(
            () => new NotificadorLogros(metas, insignias, null!)).ParamName);
    }

    [TestMethod]
    public void NotificadorLogros_ProgresoSinCumplir_NoGeneraLogros()
    {
        // Arrange
        CrearControlador();
        metas.RegistrarMeta(1, "Bajar de peso", "kg", 80m, 70m, DateTime.Today.AddDays(30));
        NotificadorLogros notificador = CrearNotificador();

        // Act
        ResultadoProgreso resultado = notificador.ActualizarProgreso(1, 75m);

        // Assert
        Assert.AreEqual(75m, resultado.Meta.ValorActual);
        Assert.AreSame(ResultadoLogros.Vacio, resultado.Logros);
        Assert.IsFalse(notificaciones.TieneNotificaciones(1));
    }

    [TestMethod]
    public void NotificadorLogros_MetaCumplida_OtorgaInsigniasYNotificaMetaEInsignias()
    {
        // Arrange
        CrearControlador();
        metas.RegistrarMeta(1, "Bajar de peso", "kg", 80m, 72.5m, DateTime.Today.AddDays(30));
        NotificadorLogros notificador = CrearNotificador();

        // Act: cumplir el mismo día del registro también otorga "Antes de tiempo".
        ResultadoProgreso resultado = notificador.ActualizarProgreso(1, 72.5m);

        // Assert
        CollectionAssert.AreEquivalent(
            new[] { CatalogoInsignias.PrimerLogro, CatalogoInsignias.AntesDeTiempo }, Ids(resultado.Logros.InsigniasOtorgadas));
        Assert.AreEqual(3, resultado.Logros.NotificacionesGeneradas.Count);
        Assert.IsFalse(resultado.Logros.InsigniasPendientes || resultado.Logros.NotificacionesPendientes);
        Notificacion deMeta = notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.MetaCumplida).Single();
        Assert.AreEqual("¡Meta cumplida!", deMeta.Titulo);
        StringAssert.Contains(deMeta.Mensaje, "registraste 72,5 kg y tu objetivo era 72,5 kg");
        Assert.AreEqual(2, notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.InsigniaLogro).Count);
        Assert.AreEqual(3, notificaciones.ContarNoLeidas(1));
    }

    [TestMethod]
    public void NotificadorLogros_Sincronizar_GeneraLasPendientesUnaSolaVezYNoNotificaIncumplimientos()
    {
        // Arrange: una meta cumplida y otra vencida, sin insignias ni notificaciones.
        DatosFicticios.GuardarMetas(Carpeta, Cumplidas(-1)[0], DatosFicticios.Meta(2, -30, -1));
        CrearControlador();
        NotificadorLogros notificador = CrearNotificador();

        // Act
        ResultadoLogros primera = notificador.SincronizarNotificaciones(1);
        ResultadoLogros segunda = notificador.SincronizarNotificaciones(1);

        // Assert
        Assert.AreEqual(2, primera.NotificacionesGeneradas.Count);
        Assert.AreEqual(0, segunda.NotificacionesGeneradas.Count);
        Assert.AreEqual(0, segunda.InsigniasOtorgadas.Count);
        Assert.AreEqual(0, notificaciones.ObtenerNotificacionesUsuario(1)
            .Count(n => n.Tipo == TipoNotificacion.InsigniaLogro && n.IdOrigen == CatalogoInsignias.ObjetivoPendiente));
        Assert.ThrowsExactly<ArgumentException>(() => notificador.SincronizarNotificaciones(0));
    }

    [TestMethod]
    public void NotificadorLogros_InsigniasNoSePuedenGuardar_NotificaLaMetaYDejaInsigniasPendientes()
    {
        // Arrange: el archivo de insignias existe y es de solo lectura.
        new InsigniaUsuarioRepository(Carpeta).GuardarInsignias(
            [new InsigniaUsuario(1, 2, CatalogoInsignias.PrimerLogro, 9, DateTime.Today)]);
        CrearControlador();
        metas.RegistrarMeta(1, "Correr", "km", 0m, 5m, DateTime.Today.AddDays(30));
        NotificadorLogros notificador = CrearNotificador();
        ResultadoProgreso? resultado = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoInsignias, () => resultado = notificador.ActualizarProgreso(1, 5m));

        // Assert
        Assert.IsTrue(resultado!.Logros.InsigniasPendientes);
        Assert.AreEqual(EstadoMeta.Cumplida, resultado.Meta.Estado);
        Assert.AreEqual(TipoNotificacion.MetaCumplida, resultado.Logros.NotificacionesGeneradas.Single().Tipo);
    }

    [TestMethod]
    public void NotificadorLogros_NotificacionesNoSePuedenGuardar_ConservaLasInsigniasYLasDejaPendientes()
    {
        // Arrange: el archivo de notificaciones existe y es de solo lectura.
        CrearControlador();
        notificaciones.Registrar([new DatosNotificacion(2, TipoNotificacion.RutinaAsignada, 1, "Título", "Mensaje", DateTime.Now)]);
        metas.RegistrarMeta(1, "Correr", "km", 0m, 5m, DateTime.Today.AddDays(30));
        NotificadorLogros notificador = CrearNotificador();
        ResultadoProgreso? resultado = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoNotificaciones, () => resultado = notificador.ActualizarProgreso(1, 5m));
        ResultadoLogros reintento = notificador.SincronizarNotificaciones(1);

        // Assert
        Assert.IsTrue(resultado!.Logros.NotificacionesPendientes);
        Assert.AreEqual(0, resultado.Logros.NotificacionesGeneradas.Count);
        Assert.AreEqual(2, resultado.Logros.InsigniasOtorgadas.Count);
        Assert.AreEqual(3, reintento.NotificacionesGeneradas.Count);
    }

    [TestMethod]
    public void NotificadorLogros_NotificacionesRecuperadasDelRespaldo_LasDejaPendientesSinFallar()
    {
        // Arrange: el archivo principal de notificaciones está dañado y existe un respaldo.
        CrearControlador();
        notificaciones.Registrar([new DatosNotificacion(2, TipoNotificacion.RutinaAsignada, 1, "Uno", "Mensaje", DateTime.Now)]);
        notificaciones.Registrar([new DatosNotificacion(2, TipoNotificacion.RutinaAsignada, 2, "Dos", "Mensaje", DateTime.Now)]);
        File.WriteAllText(ArchivoNotificaciones, "[ dañado");
        CrearControlador();
        metas.RegistrarMeta(1, "Correr", "km", 0m, 5m, DateTime.Today.AddDays(30));

        // Act
        ResultadoProgreso resultado = CrearNotificador().ActualizarProgreso(1, 5m);

        // Assert
        Assert.IsTrue(notificaciones.DatosRecuperadosDelRespaldo);
        Assert.IsTrue(resultado.Logros.NotificacionesPendientes);
        Assert.AreEqual(0, resultado.Logros.NotificacionesGeneradas.Count);
    }
}
