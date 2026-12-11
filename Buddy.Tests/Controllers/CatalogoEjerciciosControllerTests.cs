using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Servicios;
using Buddy.Tests.Infraestructura;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="EjercicioCatalogo"/> y <see cref="CatalogoEjerciciosController"/>: catálogo inicial, permisos,
/// duplicados, edición, desactivación, persistencia, respaldos, selección de ejercicios para las rutinas
/// y compatibilidad con las rutinas, asignaciones y cargas anteriores al catálogo.
/// </summary>
[TestClass]
public sealed class CatalogoEjerciciosControllerTests : PruebaConDatosTemporales
{
    private static readonly SesionIniciada Administrador = new(1, RolAcceso.Administrador, "Administrador Ficticio");

    private string ArchivoCatalogo => Path.Combine(Carpeta, "catalogo_ejercicios.json");

    private CatalogoEjerciciosController CrearControlador() => new(new EjercicioCatalogoRepository(Carpeta));

    private static int IdDe(CatalogoEjerciciosController catalogo, string nombre) =>
        catalogo.ObtenerEjercicios().Single(e => e.Nombre == nombre).Id;

    // ===================== Modelo =====================

    [TestMethod]
    public void Ejercicio_DatosValidos_QuitaLosEspaciosSobrantes()
    {
        // Act
        var ejercicio = new EjercicioCatalogo(1, "  Press   de  banca ", "  Descripción.  ", EstadoEjercicio.Activo);

        // Assert
        Assert.AreEqual("Press de banca", ejercicio.Nombre);
        Assert.AreEqual("Descripción.", ejercicio.Descripcion);
    }

    [TestMethod]
    [DataRow(" ", "Descripción", 0, "Debe ingresar el nombre")]
    [DataRow("Nombre", "", 0, "Debe ingresar la descripción")]
    [DataRow("Nombre", "Descripción", 9, "estado del ejercicio no es válido")]
    public void Ejercicio_DatosInvalidos_LanzaArgumentException(string nombre, string descripcion, int estado, string mensaje)
    {
        // Act y Assert
        StringAssert.Contains(Assert.ThrowsExactly<ArgumentException>(
            () => new EjercicioCatalogo(1, nombre, descripcion, (EstadoEjercicio)estado)).Message, mensaje);
    }

    [TestMethod]
    public void Ejercicio_LimitesDeLongitudEIdentificador()
    {
        // Arrange
        string nombre = new('n', EjercicioCatalogo.LongitudMaximaNombre);
        string descripcion = new('d', EjercicioCatalogo.LongitudMaximaDescripcion);

        // Act y Assert: los límites coinciden con los de los ejercicios de las rutinas.
        Assert.AreEqual(nombre, new EjercicioCatalogo(1, nombre, descripcion, EstadoEjercicio.Activo).Nombre);
        Assert.ThrowsExactly<ArgumentException>(() => new EjercicioCatalogo(1, nombre + "n", descripcion, EstadoEjercicio.Activo));
        Assert.ThrowsExactly<ArgumentException>(() => new EjercicioCatalogo(1, nombre, descripcion + "d", EstadoEjercicio.Activo));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new EjercicioCatalogo(0, nombre, descripcion, EstadoEjercicio.Activo));
        Assert.AreEqual(RutinaController.LongitudMaximaNombreEjercicio, nombre.Length);
        Assert.AreEqual(RutinaController.LongitudMaximaDescripcionEjercicio, descripcion.Length);
    }

    // ===================== Catálogo inicial y carga =====================

    [TestMethod]
    public void Constructor_RepositorioNulo_LanzaArgumentNullException()
    {
        // Act y Assert
        Assert.AreEqual("repositorio", Assert.ThrowsExactly<ArgumentNullException>(
            () => new CatalogoEjerciciosController(null!)).ParamName);
    }

    [TestMethod]
    public void InstalacionNueva_OfreceDoceEjerciciosSinEscribirArchivos()
    {
        // Act
        List<EjercicioCatalogo> iniciales = CrearControlador().ObtenerEjercicios(EstadoEjercicio.Activo);

        // Assert
        Assert.HasCount(12, iniciales);
        Assert.IsTrue(iniciales.Any(e => e.Nombre == "Sentadillas") && iniciales.Any(e => e.Nombre == "Press de banca"));
        Assert.IsTrue(iniciales.All(e => e.Descripcion.Length > 30));
        Assert.IsFalse(File.Exists(ArchivoCatalogo));
    }

    [TestMethod]
    public void PrimerCambio_GuardaElCatalogoInicialCompleto()
    {
        // Act
        EjercicioCatalogo nuevo = CrearControlador().Registrar(Administrador, "Puente de glúteo", "Eleve la cadera.");

        // Assert
        var recargado = CrearControlador();
        Assert.AreEqual(13, nuevo.Id);
        Assert.HasCount(13, recargado.ObtenerEjercicios());
        Assert.AreEqual("Eleve la cadera.", recargado.ObtenerEjercicios().Single(e => e.Id == 13).Descripcion);
        StringAssert.Contains(File.ReadAllText(ArchivoCatalogo), "\"Estado\": \"Activo\"");
    }

    [TestMethod]
    public void CatalogoVacioGuardado_NoSeSustituyePorElInicial()
    {
        // Arrange
        File.WriteAllText(ArchivoCatalogo, "[]");

        // Act y Assert
        var catalogo = CrearControlador();
        Assert.IsEmpty(catalogo.ObtenerEjercicios());
        Assert.AreEqual(1, catalogo.Registrar(Administrador, "Primero", "Descripción.").Id);
    }

    [TestMethod]
    public void ArchivoDanadoSinRespaldo_InformaElErrorYNoLoSustituyePorElInicial()
    {
        // Arrange
        File.WriteAllText(ArchivoCatalogo, "[ dañado");

        // Act y Assert
        Assert.ThrowsExactly<InvalidOperationException>(() => CrearControlador());
        Assert.AreEqual("[ dañado", File.ReadAllText(ArchivoCatalogo));
    }

    [TestMethod]
    public void ArchivoDanadoConRespaldo_PermiteConsultarPeroNoModificar()
    {
        // Arrange: el segundo guardado crea el respaldo con 13 ejercicios.
        var original = CrearControlador();
        original.Registrar(Administrador, "Uno", "Descripción.");
        original.Registrar(Administrador, "Dos", "Descripción.");
        File.WriteAllText(ArchivoCatalogo, "[ dañado");

        // Act
        var recuperado = CrearControlador();
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => recuperado.Desactivar(Administrador, 1));

        // Assert
        Assert.IsTrue(recuperado.DatosRecuperadosDelRespaldo);
        StringAssert.Contains(error.Message, "copia de respaldo");
        Assert.HasCount(13, recuperado.ObtenerEjercicios(EstadoEjercicio.Activo));
        Assert.AreEqual("[ dañado", File.ReadAllText(ArchivoCatalogo));
    }

    [TestMethod]
    [DataRow(true, "identificadores repetidos")]
    [DataRow(false, "repetido el nombre")]
    public void Constructor_CatalogoInconsistente_LanzaInvalidOperationException(bool mismoId, string mensaje)
    {
        // Arrange
        new EjercicioCatalogoRepository(Carpeta).GuardarEjercicios(
        [
            new EjercicioCatalogo(1, "Plancha", "Descripción.", EstadoEjercicio.Activo),
            new EjercicioCatalogo(mismoId ? 1 : 2, mismoId ? "Otro" : "PLANCHA", "Descripción.", EstadoEjercicio.Inactivo)
        ]);

        // Act y Assert
        StringAssert.Contains(Assert.ThrowsExactly<InvalidOperationException>(() => CrearControlador()).Message, mensaje);
    }

    // ===================== Administración =====================

    [TestMethod]
    [DataRow(RolAcceso.Entrenador)]
    [DataRow(RolAcceso.Usuario)]
    public void Cambios_SinSerAdministrador_SeRechazanSinGuardar(RolAcceso rol)
    {
        // Arrange
        var catalogo = CrearControlador();
        var sesion = new SesionIniciada(1, rol, "Persona Ficticia");

        // Act y Assert
        Assert.ThrowsExactly<UnauthorizedAccessException>(() => catalogo.Registrar(sesion, "Nuevo", "Descripción."));
        Assert.ThrowsExactly<UnauthorizedAccessException>(() => catalogo.Editar(sesion, 1, "Nuevo", "Descripción."));
        Assert.ThrowsExactly<UnauthorizedAccessException>(() => catalogo.Desactivar(sesion, 1));
        Assert.ThrowsExactly<UnauthorizedAccessException>(() => catalogo.Reactivar(sesion, 1));
        Assert.ThrowsExactly<ArgumentNullException>(() => catalogo.Desactivar(null!, 1));
        Assert.IsFalse(File.Exists(ArchivoCatalogo));
    }

    [TestMethod]
    [DataRow("Curl de bíceps")]
    [DataRow("CURL DE BÍCEPS")]
    [DataRow("curl de biceps")]
    [DataRow("  Curl   de  bíceps ")]
    public void Registrar_NombreRepetido_SeRechaza(string nombre)
    {
        // Arrange
        var catalogo = CrearControlador();

        // Act y Assert
        StringAssert.Contains(Assert.ThrowsExactly<ArgumentException>(
            () => catalogo.Registrar(Administrador, nombre, "Descripción.")).Message, "Ya existe el ejercicio \"Curl de bíceps\"");
        Assert.HasCount(12, catalogo.ObtenerEjercicios());
    }

    [TestMethod]
    public void Registrar_NombreDeUnInactivo_SugiereReactivarlo()
    {
        // Arrange
        var catalogo = CrearControlador();
        catalogo.Desactivar(Administrador, IdDe(catalogo, "Flexiones"));

        // Act y Assert
        StringAssert.Contains(Assert.ThrowsExactly<ArgumentException>(
            () => catalogo.Registrar(Administrador, "flexiones", "Descripción.")).Message, "Puede reactivarlo");
    }

    [TestMethod]
    public void Editar_ConservaElIdentificadorYElEstadoYRechazaElNombreDeOtro()
    {
        // Arrange
        var catalogo = CrearControlador();
        int id = IdDe(catalogo, "Zancadas");
        catalogo.Desactivar(Administrador, id);

        // Act
        catalogo.Editar(Administrador, id, "ZANCADAS", "Otra descripción.");
        var repetido = Assert.ThrowsExactly<ArgumentException>(() => catalogo.Editar(Administrador, id, "Dominadas", "Descripción."));
        var inexistente = Assert.ThrowsExactly<ArgumentException>(() => catalogo.Editar(Administrador, 99, "Otro", "Descripción."));

        // Assert: un ejercicio puede cambiar las mayúsculas de su propio nombre.
        EjercicioCatalogo guardado = CrearControlador().ObtenerEjercicios(EstadoEjercicio.Inactivo).Single();
        Assert.AreEqual(id, guardado.Id);
        Assert.AreEqual("ZANCADAS", guardado.Nombre);
        Assert.AreEqual("Otra descripción.", guardado.Descripcion);
        StringAssert.Contains(repetido.Message, "Ya existe");
        StringAssert.Contains(inexistente.Message, "no existe");
    }

    [TestMethod]
    public void DesactivarYReactivar_CambianLaDisponibilidadYPersisten()
    {
        // Arrange
        var catalogo = CrearControlador();

        // Act y Assert
        catalogo.Desactivar(Administrador, 1);
        Assert.HasCount(11, CrearControlador().ObtenerEjercicios(EstadoEjercicio.Activo));
        Assert.HasCount(12, CrearControlador().ObtenerEjercicios());
        StringAssert.Contains(Assert.ThrowsExactly<ArgumentException>(() => catalogo.Desactivar(Administrador, 1)).Message, "ya está inactivo");
        catalogo.Reactivar(Administrador, 1);
        Assert.HasCount(12, CrearControlador().ObtenerEjercicios(EstadoEjercicio.Activo));
        StringAssert.Contains(Assert.ThrowsExactly<ArgumentException>(() => catalogo.Reactivar(Administrador, 1)).Message, "ya está activo");
    }

    [TestMethod]
    public void FallaElGuardado_LaMemoriaYElIdentificadorNoCambian()
    {
        // Arrange
        var catalogo = CrearControlador();
        catalogo.Registrar(Administrador, "Uno", "Descripción.");

        // Act
        ConArchivoDeSoloLectura(ArchivoCatalogo, () =>
        {
            Assert.ThrowsExactly<UnauthorizedAccessException>(() => catalogo.Registrar(Administrador, "Dos", "Descripción."));
            Assert.ThrowsExactly<UnauthorizedAccessException>(() => catalogo.Desactivar(Administrador, 1));
        });

        // Assert
        Assert.HasCount(13, catalogo.ObtenerEjercicios(EstadoEjercicio.Activo));
        Assert.AreEqual(14, catalogo.Registrar(Administrador, "Dos", "Descripción.").Id);
    }

    // ===================== Selección para las rutinas =====================

    // Rutina almacenada con un ejercicio anterior al catálogo (id 1) y otro del catálogo (id 2).
    private static Rutina RutinaGuardada() => new(
        1, "Rutina", ObjetivoRutina.DesarrolloFuerza, NivelDificultad.Principiante, "Descripción.", 45, [DiaSemana.Lunes],
        [
            new EjercicioRutina(1, "Fuerza antigua", "Descripción.", DiaSemana.Lunes, 1, 3, 10, 60, null, null),
            new EjercicioRutina(2, "Sentadillas", "Descripción.", DiaSemana.Lunes, 2, 3, 10, 60, null, null)
        ],
        1, DatosFicticios.Fecha(2026, 1, 1), EstadoRutina.Activa, null, 3);

    [TestMethod]
    public void PrepararSeleccion_RutinaNueva_AceptaSoloEjerciciosActivos()
    {
        // Arrange
        var catalogo = CrearControlador();
        catalogo.Desactivar(Administrador, IdDe(catalogo, "Dominadas"));

        // Act
        List<DatosEjercicio> seleccion = catalogo.PrepararSeleccion([DatosFicticios.Ejercicio(nombre: " press de BANCA ", series: 5)], null);
        var inactivo = Assert.ThrowsExactly<ValidacionEjercicioException>(() => catalogo.PrepararSeleccion(
            [DatosFicticios.Ejercicio(nombre: "Sentadillas"), DatosFicticios.Ejercicio(orden: 2, nombre: "Dominadas")], null));
        var inexistente = Assert.ThrowsExactly<ValidacionEjercicioException>(
            () => catalogo.PrepararSeleccion([DatosFicticios.Ejercicio(nombre: "Inventado")], null));
        var vacio = Assert.ThrowsExactly<ValidacionEjercicioException>(
            () => catalogo.PrepararSeleccion([DatosFicticios.Ejercicio(nombre: " ")], null));

        // Assert: se usa el nombre del catálogo y se conservan los demás datos.
        Assert.AreEqual(DatosFicticios.Ejercicio(nombre: "Press de banca", series: 5), seleccion.Single());
        Assert.AreEqual(1, inactivo.IndiceEjercicio);
        StringAssert.Contains(inactivo.Message, "\"Dominadas\" no está disponible");
        StringAssert.Contains(inexistente.Message, "no está disponible");
        StringAssert.Contains(vacio.Message, "debe seleccionar un ejercicio");
        Assert.ThrowsExactly<ArgumentNullException>(() => catalogo.PrepararSeleccion(null!, null));
    }

    [TestMethod]
    public void PrepararSeleccion_EjerciciosQueLaRutinaYaTenia_ConservanSuIdentificador()
    {
        // Arrange: uno es anterior al catálogo y el otro está inactivo.
        var catalogo = CrearControlador();
        catalogo.Desactivar(Administrador, IdDe(catalogo, "Sentadillas"));

        // Act: solo cambian los parámetros.
        List<DatosEjercicio> seleccion = catalogo.PrepararSeleccion(
        [
            DatosFicticios.Ejercicio(id: 1, nombre: "Fuerza antigua", repeticiones: 20),
            DatosFicticios.Ejercicio(id: 2, nombre: "Sentadillas", orden: 2, pesoKg: 80m)
        ], RutinaGuardada());

        // Assert
        CollectionAssert.AreEqual(new int?[] { 1, 2 }, seleccion.Select(e => e.Id).ToArray());
        Assert.AreEqual(20, seleccion[0].Repeticiones);
        Assert.AreEqual(80m, seleccion[1].PesoRecomendadoKg);
    }

    [TestMethod]
    public void PrepararSeleccion_EjercicioRenombradoEnElCatalogo_SeConservaPeroNoSeEligeDeNuevo()
    {
        // Arrange
        var catalogo = CrearControlador();
        catalogo.Editar(Administrador, IdDe(catalogo, "Sentadillas"), "Sentadilla libre", "Descripción.");

        // Act
        DatosEjercicio conservado = catalogo.PrepararSeleccion(
            [DatosFicticios.Ejercicio(id: 2, nombre: "Sentadillas")], RutinaGuardada()).Single();

        // Assert
        Assert.AreEqual(2, conservado.Id);
        Assert.AreEqual("Sentadillas", conservado.Nombre);
        Assert.ThrowsExactly<ValidacionEjercicioException>(
            () => catalogo.PrepararSeleccion([DatosFicticios.Ejercicio(nombre: "Sentadillas")], RutinaGuardada()));
    }

    [TestMethod]
    public void PrepararSeleccion_EjercicioSustituido_PierdeElIdentificadorYDebeEstarActivo()
    {
        // Arrange
        var catalogo = CrearControlador();

        // Act
        DatosEjercicio sustituido = catalogo.PrepararSeleccion(
            [DatosFicticios.Ejercicio(id: 1, nombre: "Dominadas")], RutinaGuardada()).Single();

        // Assert: un ejercicio antiguo tampoco puede copiarse a otra fila, aunque la rutina lo tenga.
        Assert.IsNull(sustituido.Id);
        Assert.AreEqual("Dominadas", sustituido.Nombre);
        Assert.ThrowsExactly<ValidacionEjercicioException>(
            () => catalogo.PrepararSeleccion([DatosFicticios.Ejercicio(id: 2, nombre: "Fuerza antigua")], RutinaGuardada()));
        Assert.ThrowsExactly<ValidacionEjercicioException>(
            () => catalogo.PrepararSeleccion([DatosFicticios.Ejercicio(nombre: "Fuerza antigua")], RutinaGuardada()));
    }

    [TestMethod]
    public void PrepararSeleccion_IdentificadorAjenoALaRutinaAlmacenada_SeRechaza()
    {
        // Arrange
        var catalogo = CrearControlador();
        DatosEjercicio[] falso = [DatosFicticios.Ejercicio(id: 7, nombre: "Fuerza antigua")];

        // Act y Assert
        StringAssert.Contains(Assert.ThrowsExactly<ValidacionEjercicioException>(
            () => catalogo.PrepararSeleccion(falso, RutinaGuardada())).Message, "no pertenece a esta rutina");
        StringAssert.Contains(Assert.ThrowsExactly<ValidacionEjercicioException>(
            () => catalogo.PrepararSeleccion(falso, null)).Message, "no pertenece a esta rutina");
    }

    // ===================== Compatibilidad =====================

    [TestMethod]
    public async Task RutinaAnteriorAlCatalogo_ConservaAsignacionesYCargasAlModificarseYSustituirEjercicios()
    {
        // Arrange: rutina con nombres libres, asignada y con una carga de cada ejercicio.
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1));
        DatosFicticios.UsuariosRegistrados(Carpeta);
        using var acceso = new AccesoBuddy(Carpeta);
        DateTime entrenamiento = DateTime.Today.AddMinutes(1);
        await acceso.EjecutarAsync(c =>
        {
            DatosFicticios.CrearRutina(c.Rutinas, ejercicios:
            [
                DatosFicticios.Ejercicio(orden: 1, nombre: "Fuerza antigua"),
                DatosFicticios.Ejercicio(orden: 2, nombre: "Remo antiguo")
            ]);
            c.NotificadorRutinas.AsignarRutina(1, 1, 1, DateTime.Today, DateTime.Today.AddDays(30), 1, null);
            foreach (int ejercicio in new[] { 1, 2 })
                c.RegistrosPeso.RegistrarPesoEntrenamiento(1, new DatosPesoEntrenamiento(1, ejercicio, entrenamiento, 40m, 3, 10));
        });

        // Act: el primero solo cambia sus series y el segundo se sustituye por uno del catálogo.
        await acceso.EjecutarAsync(c =>
        {
            Rutina guardada = c.Rutinas.ObtenerRutinaPorId(1)!;
            List<DatosEjercicio> seleccion = c.CatalogoEjercicios.PrepararSeleccion(
            [
                DatosFicticios.Ejercicio(id: 1, orden: 1, nombre: "Fuerza antigua", series: 5),
                DatosFicticios.Ejercicio(id: 2, orden: 2, nombre: "Remo con barra")
            ], guardada);
            DatosFicticios.ModificarRutina(c.Rutinas, 1, seleccion);
        });

        // Assert: el sustituto recibe el identificador 3 y las cargas anteriores no cambian.
        string resumen = await acceso.EjecutarAsync(c => string.Join('|',
            c.Rutinas.ObtenerRutinaPorId(1)!.Ejercicios.Select(e => $"{e.Id}:{e.Nombre}:{e.Series}")));
        string cargas = await acceso.EjecutarAsync(c => string.Join('|',
            c.RegistrosPeso.ObtenerRegistros(1).OrderBy(r => r.Id).Select(r => $"{r.IdEjercicioRutina}:{r.NombreEjercicio}:{r.PesoKg:0}")));
        int asignaciones = await acceso.EjecutarAsync(c => c.Asignaciones.ObtenerAsignacionesPorRutina(1).Count);
        Assert.AreEqual("1:Fuerza antigua:5|3:Remo con barra:3", resumen);
        Assert.AreEqual("1:Fuerza antigua:40|2:Remo antiguo:40", cargas);
        Assert.AreEqual(1, asignaciones);
        Assert.IsFalse(File.Exists(ArchivoCatalogo));
    }
}
