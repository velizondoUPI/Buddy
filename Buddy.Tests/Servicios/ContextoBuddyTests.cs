using System.Reflection;
using Buddy.Controllers;
using Buddy.Models;
using Buddy.Servicios;
using Buddy.Tests.Infraestructura;

namespace Buddy.Tests.Servicios;

/// <summary>
/// Pruebas de <see cref="ContextoBuddy"/>: creación de los controladores y notificadores sobre
/// una sola carpeta, resolución de las dependencias circulares, instancias compartidas,
/// persistencia, protección fuera de una operación y estado de los respaldos.
/// </summary>
[TestClass]
public sealed class ContextoBuddyTests : PruebaConDatosTemporales
{
    private bool operacionActiva = true;

    private ContextoBuddy CrearContexto() => new(Carpeta, () => operacionActiva);

    private static PropertyInfo[] Componentes() =>
        typeof(ContextoBuddy).GetProperties(BindingFlags.Public | BindingFlags.Instance);

    // ===================== Creación =====================

    [TestMethod]
    public void Constructor_ParametrosInvalidos_LanzaExcepcion()
    {
        // Act y Assert
        Assert.ThrowsExactly<ArgumentException>(() => new ContextoBuddy("  ", () => true));
        Assert.ThrowsExactly<ArgumentNullException>(() => new ContextoBuddy(null!, () => true));
        Assert.ThrowsExactly<ArgumentNullException>(() => new ContextoBuddy(Carpeta, null!));
    }

    [TestMethod]
    public void Constructor_CreaLosControladoresElControlDeAccesoYLosNotificadores()
    {
        // Arrange
        var contexto = CrearContexto();

        // Act
        object?[] componentes = Componentes().Select(p => p.GetValue(contexto)).ToArray();

        // Assert: 13 controladores de la etapa 4, CuentaController, PagoMensualidadController,
        // CatalogoEjerciciosController, ReporteController, ResumenInicioController, CargaInicialController,
        // ControlAccesoDatos y 4 notificadores.
        Assert.HasCount(24, componentes);
        Assert.IsTrue(componentes.All(c => c != null && ContextoBuddy.EsComponente(c.GetType())));
        Assert.AreEqual(19, componentes.Count(c => c!.GetType().Name.EndsWith("Controller")));
        Assert.AreEqual(24, componentes.Select(c => c!.GetType()).Distinct().Count());
    }

    [TestMethod]
    public void Componentes_SonLasMismasInstanciasEnCadaAcceso()
    {
        // Arrange
        var contexto = CrearContexto();

        // Act y Assert
        foreach (PropertyInfo propiedad in Componentes())
            Assert.AreSame(propiedad.GetValue(contexto), propiedad.GetValue(contexto), propiedad.Name);
    }

    [TestMethod]
    public void EsComponente_SoloReconoceControladoresYNotificadores()
    {
        // Act y Assert
        Assert.IsTrue(ContextoBuddy.EsComponente(typeof(UsuarioController)));
        Assert.IsTrue(ContextoBuddy.EsComponente(typeof(NotificadorRutinas)));
        Assert.IsFalse(ContextoBuddy.EsComponente(typeof(Usuario)));
        Assert.IsFalse(ContextoBuddy.EsComponente(typeof(ContextoBuddy)));
    }

    // ===================== Dependencias compartidas =====================

    [TestMethod]
    public void UsuariosYEntrenadores_CompartenLaValidacionDeCuentas()
    {
        // Arrange: el entrenador ficticio usa el nombre de usuario "entrenador.1".
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1));
        var contexto = CrearContexto();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(
            () => DatosFicticios.RegistrarUsuario(contexto.Usuarios, nombreUsuario: "entrenador.1"));

        // Assert
        StringAssert.Contains(error.Message, "nombre de usuario");
        Assert.IsEmpty(contexto.Usuarios.ObtenerUsuarios());
    }

    [TestMethod]
    public void RutinasYAsignaciones_EstanConectadasYNotificanAlMismoControlador()
    {
        // Arrange
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1));
        var contexto = CrearContexto();
        Usuario usuario = DatosFicticios.RegistrarUsuario(contexto.Usuarios);
        Rutina rutina = DatosFicticios.CrearRutina(contexto.Rutinas);

        // Act: el notificador usa las mismas asignaciones y notificaciones del contexto.
        ResultadoAsignacion resultado = contexto.NotificadorRutinas.AsignarRutina(
            usuario.Id, 1, rutina.Id, DateTime.Today, DateTime.Today.AddDays(30), 3, null);
        EvaluacionEliminacion evaluacion = contexto.Rutinas.EvaluarEliminacion(rutina.Id);

        // Assert
        Assert.IsFalse(resultado.NotificacionPendiente);
        Assert.IsFalse(evaluacion.SePuedeEliminar);
        Assert.AreEqual(resultado.Asignacion.Id, contexto.Asignaciones.ObtenerAsignacionesPorRutina(rutina.Id).Single().Id);
        Assert.HasCount(1, contexto.Notificaciones.ObtenerNotificacionesUsuario(usuario.Id));
        Assert.HasCount(1, contexto.HistorialRutinas.ObtenerHistorial(usuario.Id));
    }

    [TestMethod]
    public void BusquedaDeUsuarios_ReconoceUsuariosRegistradosEnElMismoContexto()
    {
        // Arrange
        var contexto = CrearContexto();
        Usuario usuario = DatosFicticios.RegistrarUsuario(contexto.Usuarios);

        // Act: la búsqueda usa el controlador en memoria, sin volver a leer el archivo.
        ResultadoMedicion resultado = contexto.NotificadorMediciones.RegistrarMedicion(usuario.Id, DatosFicticios.Medicion());

        // Assert
        Assert.AreEqual(usuario.Id, resultado.Medicion.IdUsuario);
        Assert.AreEqual(1, contexto.Estadisticas.ObtenerEstadisticas(usuario.Id).CantidadMediciones);
        Assert.HasCount(1, contexto.Notificaciones.ObtenerNotificacionesUsuario(usuario.Id));
    }

    [TestMethod]
    public void Datos_SeGuardanEnLaCarpetaIndicadaYSeRecuperanAlCrearOtroContexto()
    {
        // Arrange
        var contexto = CrearContexto();

        // Act
        Usuario usuario = DatosFicticios.RegistrarUsuario(contexto.Usuarios);
        var otro = CrearContexto();

        // Assert
        Assert.IsTrue(File.Exists(Path.Combine(Carpeta, "usuarios.json")));
        Assert.AreEqual(usuario.NombreUsuario, otro.Usuarios.ObtenerUsuarios().Single().NombreUsuario);
    }

    [TestMethod]
    public void NotificadorPagos_UsaLosPagosYLasNotificacionesDelContexto()
    {
        // Arrange
        var contexto = CrearContexto();
        Usuario usuario = DatosFicticios.RegistrarUsuario(contexto.Usuarios);

        // Act
        contexto.NotificadorPagos.RegistrarPago(usuario.Id, 20_000m, DateTime.Today, DateTime.Today);
        var otro = CrearContexto();

        // Assert: el pago y su notificación se recuperan al crear otro contexto sobre la misma carpeta.
        Assert.AreEqual("FAC-000001", otro.Pagos.ObtenerPagos(usuario.Id).Single().NumeroFactura);
        Assert.AreEqual(TipoNotificacion.PagoRegistrado, otro.Notificaciones.ObtenerNotificacionesUsuario(usuario.Id).Single().Tipo);
    }

    // ===================== Protección =====================

    [TestMethod]
    public void Componentes_FueraDeUnaOperacion_LanzanInvalidOperationException()
    {
        // Arrange
        var contexto = CrearContexto();
        operacionActiva = false;

        // Act y Assert
        foreach (PropertyInfo propiedad in Componentes())
        {
            var error = Assert.ThrowsExactly<TargetInvocationException>(() => propiedad.GetValue(contexto), propiedad.Name);
            Assert.IsInstanceOfType<InvalidOperationException>(error.InnerException);
            Assert.AreEqual(ContextoBuddy.MensajeFueraDeOperacion, error.InnerException.Message);
        }

        Assert.ThrowsExactly<InvalidOperationException>(() => contexto.ObtenerModulosRecuperados());
    }

    // ===================== Respaldos =====================

    [TestMethod]
    public void ObtenerModulosRecuperados_InformaLosModulosCargadosDesdeElRespaldo()
    {
        // Arrange: un segundo guardado crea el respaldo y luego se daña el archivo principal.
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1));
        var original = CrearContexto();
        IReadOnlyList<string> sinRecuperar = original.ObtenerModulosRecuperados();
        DatosFicticios.CrearRutina(original.Rutinas);
        DatosFicticios.CrearRutina(original.Rutinas, nombre: "Rutina Dos");
        File.WriteAllText(Path.Combine(Carpeta, "rutinas.json"), "[ dañado");

        // Act
        IReadOnlyList<string> recuperados = CrearContexto().ObtenerModulosRecuperados();

        // Assert
        Assert.IsEmpty(sinRecuperar);
        CollectionAssert.AreEqual(new[] { "Rutinas" }, recuperados.ToArray());
    }

    [TestMethod]
    public void ObtenerModulosRecuperados_IncluyeLasMensualidades()
    {
        // Arrange
        DatosFicticios.GuardarPagos(Carpeta, DatosFicticios.Pago(1, venceEnDias: 10));
        DatosFicticios.GuardarPagos(Carpeta, DatosFicticios.Pago(1, venceEnDias: 10));
        File.WriteAllText(Path.Combine(Carpeta, "pagos_mensualidades.json"), "[ dañado");

        // Act y Assert
        CollectionAssert.AreEqual(new[] { "Mensualidades" }, CrearContexto().ObtenerModulosRecuperados().ToArray());
    }
}
