using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using Buddy.Tests.Infraestructura;
using Moq;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="ClaseController"/>: registro de clases, validación de horarios,
/// búsqueda con filtros, asignación y retiro de instructores, conflictos de horario,
/// persistencia y manejo de errores.
/// </summary>
[TestClass]
public sealed class ClaseControllerTests : PruebaConDatosTemporales
{
    // Entrenadores preparados en cada prueba.
    private const int Instructora = 1;
    private const int OtraInstructora = 2;
    private const int Personal = 3;
    private const int InstructoraInactiva = 4;
    private const int InstructoraLibre = 5;
    private const int InstructoraAlba = 6;

    private string ArchivoClases => Path.Combine(Carpeta, "clases_gimnasio.json");

    [TestInitialize]
    public void PrepararEntrenadores() =>
        GuardarEntrenadores(estadoInstructora: EstadoCuenta.Activo);

    private void GuardarEntrenadores(EstadoCuenta estadoInstructora) =>
        DatosFicticios.GuardarEntrenadores(
            Carpeta,
            DatosFicticios.EntrenadorFicticio(Instructora, TipoEntrenador.InstructorClasesGrupales, estadoInstructora, "Beatriz"),
            DatosFicticios.EntrenadorFicticio(OtraInstructora, TipoEntrenador.InstructorClasesGrupales, nombre: "Diana"),
            DatosFicticios.EntrenadorFicticio(Personal, nombre: "Pablo"),
            DatosFicticios.EntrenadorFicticio(
                InstructoraInactiva, TipoEntrenador.InstructorClasesGrupales, EstadoCuenta.Inactivo, "Inés"),
            DatosFicticios.EntrenadorFicticio(InstructoraLibre, TipoEntrenador.InstructorClasesGrupales, nombre: "Carla"),
            DatosFicticios.EntrenadorFicticio(InstructoraAlba, TipoEntrenador.InstructorClasesGrupales, nombre: "Alba"));

    private ClaseController CrearControlador(string? carpetaEntrenadores = null) =>
        new(new ClaseRepository(Carpeta),
            new EntrenadorController(
                new EntrenadorRepository(carpetaEntrenadores ?? Carpeta), Mock.Of<ICuentasRegistradas>()));

    // Agrega directamente al archivo una clase inactiva, porque el controlador no las desactiva.
    private void GuardarClaseInactiva(int id, string nombre)
    {
        var repositorio = new ClaseRepository(Carpeta);
        List<ClaseGimnasio> clases = repositorio.CargarClases();
        clases.Add(new ClaseGimnasio(
            id, nombre, "Clase inactiva.",
            [new HorarioClase(DiaSemana.Lunes, new TimeOnly(8, 0), new TimeOnly(9, 0))],
            10, DatosFicticios.Fecha(2025, 1, 1), EstadoClase.Inactiva));
        repositorio.GuardarClases(clases);
    }

    // ===================== Constructor =====================

    [TestMethod]
    public void Constructor_DependenciasNulas_LanzaArgumentNullException()
    {
        // Arrange
        var entrenadores = new EntrenadorController(new EntrenadorRepository(Carpeta), Mock.Of<ICuentasRegistradas>());

        // Act
        var sinRepositorio = Assert.ThrowsExactly<ArgumentNullException>(() => new ClaseController(null!, entrenadores));
        var sinEntrenadores = Assert.ThrowsExactly<ArgumentNullException>(
            () => new ClaseController(new ClaseRepository(Carpeta), null!));

        // Assert
        Assert.AreEqual("repositorio", sinRepositorio.ParamName);
        Assert.AreEqual("entrenadorController", sinEntrenadores.ParamName);
    }

    // ===================== Registro =====================

    [TestMethod]
    public void RegistrarClase_DatosValidos_NormalizaElNombreYLaGuarda()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        ClaseGimnasio clase = DatosFicticios.RegistrarClase(
            controlador, "  Yoga    Matutino  ",
            [DatosFicticios.Horario(DiaSemana.Lunes, 8, 9), DatosFicticios.Horario(DiaSemana.Miercoles, 8, 10)],
            capacidad: 25, descripcion: "  Estiramientos.  ");

        // Assert
        Assert.AreEqual(1, clase.Id);
        Assert.AreEqual("Yoga Matutino", clase.Nombre);
        Assert.AreEqual("Estiramientos.", clase.Descripcion);
        Assert.AreEqual(2, clase.Horarios.Count);
        Assert.AreEqual(25, clase.CapacidadMaxima);
        Assert.AreEqual(EstadoClase.Activa, clase.Estado);
        Assert.IsNull(clase.IdInstructor);
        Assert.AreEqual("Yoga Matutino", CrearControlador().ObtenerClasePorId(1)?.Nombre);
    }

    [TestMethod]
    public void RegistrarClase_Reinicio_ContinuaLaNumeracion()
    {
        // Arrange
        DatosFicticios.RegistrarClase(CrearControlador(), "Primera");

        // Act
        ClaseGimnasio segunda = DatosFicticios.RegistrarClase(CrearControlador(), "Segunda");

        // Assert
        Assert.AreEqual(2, segunda.Id);
    }

    [TestMethod]
    [DataRow("nombre", "Debe ingresar el nombre de la clase.")]
    [DataRow("nombreLargo", "El nombre de la clase no puede superar 100 caracteres.")]
    [DataRow("descripcion", "Debe ingresar la descripción de la clase.")]
    [DataRow("descripcionLarga", "La descripción de la clase no puede superar 500 caracteres.")]
    [DataRow("sinHorarios", "Debe agregar al menos un horario.")]
    [DataRow("capacidadCero", "La capacidad máxima debe estar entre 1 y 100 personas.")]
    [DataRow("capacidadExcesiva", "La capacidad máxima debe estar entre 1 y 100 personas.")]
    public void RegistrarClase_DatoGeneralInvalido_LanzaExcepcion(string campo, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.RegistrarClase(
            controlador,
            nombre: campo switch { "nombre" => "   ", "nombreLargo" => new string('n', 101), _ => "Clase" },
            descripcion: campo switch { "descripcion" => "", "descripcionLarga" => new string('d', 501), _ => "Válida" },
            horarios: campo == "sinHorarios" ? [] : null,
            capacidad: campo switch { "capacidadCero" => 0, "capacidadExcesiva" => 101, _ => 10 }));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.IsFalse(controlador.HayClasesRegistradas(incluirInactivas: true));
    }

    [TestMethod]
    [DataRow("nulo", "Faltan los datos del horario (horario 2).")]
    [DataRow("sinDia", "Debe seleccionar el día (horario 2).")]
    [DataRow("sinInicio", "Debe indicar la hora de inicio (horario 2).")]
    [DataRow("sinFin", "Debe indicar la hora de finalización (horario 2).")]
    [DataRow("diaInvalido", "El día del horario no es válido (horario 2).")]
    [DataRow("segundos", "Las horas deben indicarse en horas y minutos, sin segundos (horario 2).")]
    [DataRow("finAnterior", "La hora de finalización debe ser posterior a la hora de inicio (horario 2).")]
    [DataRow("muyCorto", "La duración debe estar entre 15 y 240 minutos (horario 2).")]
    [DataRow("muyLargo", "La duración debe estar entre 15 y 240 minutos (horario 2).")]
    [DataRow("superpuesto", "Los horarios 1 y 2 se superponen.")]
    public void RegistrarClase_HorarioInvalido_IndicaElNumeroDeHorario(string caso, string mensaje)
    {
        // Arrange: el primer horario (lunes de 8:00 a 9:00) es válido.
        var controlador = CrearControlador();
        var diez = new TimeOnly(10, 0);
        DatosHorario? segundo = caso switch
        {
            "nulo" => null,
            "sinDia" => new DatosHorario(null, diez, new TimeOnly(11, 0)),
            "sinInicio" => new DatosHorario(DiaSemana.Martes, null, new TimeOnly(11, 0)),
            "sinFin" => new DatosHorario(DiaSemana.Martes, diez, null),
            "diaInvalido" => new DatosHorario((DiaSemana)9, diez, new TimeOnly(11, 0)),
            "segundos" => new DatosHorario(DiaSemana.Martes, new TimeOnly(10, 0, 30), new TimeOnly(11, 0)),
            "finAnterior" => new DatosHorario(DiaSemana.Martes, diez, diez),
            "muyCorto" => new DatosHorario(DiaSemana.Martes, diez, new TimeOnly(10, 14)),
            "muyLargo" => new DatosHorario(DiaSemana.Martes, diez, new TimeOnly(14, 1)),
            _ => new DatosHorario(DiaSemana.Lunes, new TimeOnly(8, 30), new TimeOnly(9, 30))
        };

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.RegistrarClase(
            controlador, horarios: [DatosFicticios.Horario(DiaSemana.Lunes, 8, 9), segundo!]));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
    }

    [TestMethod]
    public void RegistrarClase_HorariosEnLosLimites_SePermiten()
    {
        // Arrange: horarios contiguos, duración mínima (15) y máxima (240) y capacidad en ambos extremos.
        var controlador = CrearControlador();
        DatosHorario[] horarios =
        [
            DatosFicticios.Horario(DiaSemana.Lunes, 8, 9),
            DatosFicticios.Horario(DiaSemana.Lunes, 9, 13),
            new(DiaSemana.Martes, new TimeOnly(7, 0), new TimeOnly(7, 15))
        ];

        // Act
        ClaseGimnasio minima = DatosFicticios.RegistrarClase(controlador, "Mínima", horarios, capacidad: 1);
        ClaseGimnasio maxima = DatosFicticios.RegistrarClase(controlador, "Máxima", capacidad: 100);

        // Assert
        Assert.AreEqual(3, minima.Horarios.Count);
        Assert.AreEqual(1, minima.CapacidadMaxima);
        Assert.AreEqual(100, maxima.CapacidadMaxima);
    }

    [TestMethod]
    [DataRow("yoga ficticio")]
    [DataRow("  YOGA    FICTICIO  ")]
    public void RegistrarClase_NombreDuplicado_LanzaExcepcion(string nombre)
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarClase(controlador);
        string huellaAntes = Huella(ArchivoClases);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => DatosFicticios.RegistrarClase(controlador, nombre));

        // Assert
        StringAssert.StartsWith(error.Message, "Ya existe una clase registrada con el nombre");
        Assert.AreEqual(1, controlador.ObtenerClasesDisponibles().Count);
        Assert.AreEqual(huellaAntes, Huella(ArchivoClases));
    }

    [TestMethod]
    public void RegistrarClase_NombreConTildeDistinta_SeConsideraOtroNombre()
    {
        // Arrange: la comparación ignora mayúsculas, pero no tildes.
        var controlador = CrearControlador();
        DatosFicticios.RegistrarClase(controlador, "Yoga Ficticio");

        // Act
        ClaseGimnasio clase = DatosFicticios.RegistrarClase(controlador, "Yóga Ficticio");

        // Assert
        Assert.AreEqual(2, clase.Id);
    }

    [TestMethod]
    public void RegistrarClase_FallaElGuardado_NoQuedaEnMemoriaNiConsumeElId()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarClase(controlador);
        string huellaAntes = Huella(ArchivoClases);
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoClases, () => error = Assert.Throws<Exception>(
            () => DatosFicticios.RegistrarClase(controlador, "No Guardada")));

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.AreEqual(1, controlador.ObtenerClasesDisponibles().Count);
        Assert.AreEqual(huellaAntes, Huella(ArchivoClases));
        Assert.AreEqual(2, DatosFicticios.RegistrarClase(controlador, "Otra").Id);
    }

    // ===================== Búsqueda =====================

    [TestMethod]
    [DataRow(null, null, null, null, false, null, "Spinning|Yoga Matutino|Yoga Nocturno")]
    [DataRow("  yoga  ", null, null, null, false, null, "Yoga Matutino|Yoga Nocturno")]
    [DataRow("YOGA   NOCTURNO", null, null, null, false, null, "Yoga Nocturno")]
    [DataRow(null, (int)DiaSemana.Jueves, null, null, false, null, "Yoga Nocturno")]
    [DataRow(null, (int)DiaSemana.Lunes, 18, null, false, null, "Yoga Nocturno")]
    [DataRow(null, null, 8, 9, false, null, "Yoga Matutino")]
    [DataRow(null, null, null, 19, false, null, "Spinning|Yoga Matutino")]
    [DataRow(null, null, 8, 9, true, null, "Pilates|Yoga Matutino")]
    [DataRow(null, null, null, null, false, Instructora, "Yoga Matutino")]
    [DataRow("box", null, null, null, true, null, "")]
    public void BuscarClases_AplicaLosFiltros(
        string? texto, int? dia, int? desde, int? hasta, bool incluirInactivas, int? idInstructor, string esperadas)
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarClase(controlador, "Yoga Matutino", [DatosFicticios.Horario(DiaSemana.Lunes, 8, 9)]);
        DatosFicticios.RegistrarClase(controlador, "Spinning", [DatosFicticios.Horario(DiaSemana.Martes, 18, 19)]);
        DatosFicticios.RegistrarClase(controlador, "Yoga Nocturno",
            [DatosFicticios.Horario(DiaSemana.Lunes, 19, 20), DatosFicticios.Horario(DiaSemana.Jueves, 19, 20)]);
        controlador.AsignarInstructor(1, Instructora);
        GuardarClaseInactiva(4, "Pilates");
        controlador = CrearControlador();

        // Act
        List<ClaseGimnasio> resultado = controlador.BuscarClases(
            texto,
            (DiaSemana?)dia,
            desde == null ? null : new TimeOnly(desde.Value, 0),
            hasta == null ? null : new TimeOnly(hasta.Value, 0),
            incluirInactivas,
            idInstructor);

        // Assert: el resultado se ordena por nombre.
        string[] nombres = esperadas.Length == 0 ? [] : esperadas.Split('|');
        CollectionAssert.AreEqual(nombres, resultado.Select(c => c.Nombre).ToArray());
    }

    [TestMethod]
    [DataRow(9, 0, 0, null, "El día seleccionado no es válido.")]
    [DataRow(null, 30, 0, null, "Las horas de búsqueda deben indicarse en horas y minutos, sin segundos.")]
    [DataRow(null, 0, 0, null, "La hora inicial de búsqueda debe ser anterior a la hora final.")]
    [DataRow(null, 0, 1, 0, "El instructor seleccionado no es válido.")]
    public void BuscarClases_FiltroInvalido_LanzaExcepcion(
        int? dia, int segundosDesde, int horasExtraHasta, int? idInstructor, string mensaje)
    {
        // Arrange: búsqueda desde las 10:00 hasta las 10:00 más las horas indicadas.
        var controlador = CrearControlador();
        var desde = new TimeOnly(10, 0, segundosDesde);
        var hasta = new TimeOnly(10 + horasExtraHasta, 0);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.BuscarClases(
            dia: (DiaSemana?)dia, desde: desde, hasta: hasta, idInstructor: idInstructor));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
    }

    [TestMethod]
    public void ObtenerMensajeSinResultados_DistingueCadaSituacion()
    {
        // Arrange
        var controlador = CrearControlador();
        string sinClases = controlador.ObtenerMensajeSinResultados();
        GuardarClaseInactiva(1, "Pilates");
        controlador = CrearControlador();

        // Act
        string soloInactivas = controlador.ObtenerMensajeSinResultados();
        string incluyendoInactivas = controlador.ObtenerMensajeSinResultados(incluirInactivas: true);

        // Assert
        Assert.AreEqual("No hay clases registradas.", sinClases);
        Assert.AreEqual("No hay clases disponibles en este momento.", soloInactivas);
        Assert.AreEqual("No se encontraron clases con los criterios indicados.", incluyendoInactivas);
        Assert.IsFalse(controlador.HayClasesRegistradas());
        Assert.IsTrue(controlador.HayClasesRegistradas(incluirInactivas: true));
        Assert.AreEqual(0, controlador.ObtenerClasesDisponibles().Count);
    }

    // ===================== Instructores =====================

    [TestMethod]
    public void AsignarInstructor_InstructoraHabilitada_LaAsignaYLaGuarda()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarClase(controlador);

        // Act
        ClaseGimnasio clase = controlador.AsignarInstructor(1, Instructora);

        // Assert
        Assert.AreEqual(Instructora, clase.IdInstructor);
        Assert.IsNotNull(clase.FechaAsignacionInstructor);
        InstructorAsignado asignado = CrearControlador().ObtenerInstructorAsignado(1);
        Assert.AreEqual(SituacionInstructor.Habilitado, asignado.Situacion);
        Assert.AreEqual("Beatriz Ficticio", asignado.Instructor?.NombreCompleto);
    }

    [TestMethod]
    [DataRow(null, "Debe seleccionar un instructor.")]
    [DataRow(99, "El instructor seleccionado no existe.")]
    [DataRow(Personal, "Solo un instructor de clases grupales puede impartir clases.")]
    [DataRow(InstructoraInactiva, "El instructor seleccionado no tiene la cuenta activa.")]
    public void AsignarInstructor_InstructorNoHabilitado_LanzaExcepcion(int? idInstructor, string mensaje)
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarClase(controlador);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.AsignarInstructor(1, idInstructor));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.IsNull(controlador.ObtenerClasePorId(1)!.IdInstructor);
    }

    [TestMethod]
    public void AsignarInstructor_ClaseInexistenteOInactiva_LanzaExcepcion()
    {
        // Arrange
        GuardarClaseInactiva(1, "Pilates");
        var controlador = CrearControlador();

        // Act
        var inexistente = Assert.ThrowsExactly<ArgumentException>(() => controlador.AsignarInstructor(99, Instructora));
        var inactiva = Assert.ThrowsExactly<ArgumentException>(() => controlador.AsignarInstructor(1, Instructora));

        // Assert
        Assert.AreEqual("La clase seleccionada no existe.", inexistente.Message);
        Assert.AreEqual("La clase seleccionada no está activa.", inactiva.Message);
    }

    [TestMethod]
    public void AsignarInstructor_MismaInstructora_LanzaExcepcion()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarClase(controlador);
        controlador.AsignarInstructor(1, Instructora);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.AsignarInstructor(1, Instructora));

        // Assert
        Assert.AreEqual("La clase ya tiene asignado a este instructor.", error.Message);
    }

    [TestMethod]
    public void AsignarInstructor_OtraInstructora_ReemplazaLaAnterior()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarClase(controlador);
        controlador.AsignarInstructor(1, Instructora);

        // Act
        ClaseGimnasio clase = controlador.AsignarInstructor(1, OtraInstructora);

        // Assert
        Assert.AreEqual(OtraInstructora, clase.IdInstructor);
    }

    [TestMethod]
    [DataRow(8, 30, 9, 30, true)]
    [DataRow(9, 0, 10, 0, false)]
    public void AsignarInstructor_OtraClaseDeLaInstructora_RechazaSoloLosHorariosSuperpuestos(
        int horaInicio, int minutoInicio, int horaFin, int minutoFin, bool hayConflicto)
    {
        // Arrange: la instructora imparte "Yoga Ficticio" el lunes de 8:00 a 9:00.
        var controlador = CrearControlador();
        DatosFicticios.RegistrarClase(controlador);
        controlador.AsignarInstructor(1, Instructora);
        DatosFicticios.RegistrarClase(controlador, "Pilates",
            [new DatosHorario(DiaSemana.Lunes, new TimeOnly(horaInicio, minutoInicio), new TimeOnly(horaFin, minutoFin))]);

        // Act
        Exception? error = null;
        try
        {
            controlador.AsignarInstructor(2, Instructora);
        }
        catch (ArgumentException ex)
        {
            error = ex;
        }

        // Assert
        if (hayConflicto)
        {
            Assert.AreEqual(
                "El instructor ya imparte la clase \"Yoga Ficticio\" en un horario que se superpone con esta clase.",
                error?.Message);
            Assert.IsNull(controlador.ObtenerClasePorId(2)!.IdInstructor);
        }
        else
        {
            Assert.IsNull(error);
            Assert.AreEqual(Instructora, controlador.ObtenerClasePorId(2)!.IdInstructor);
        }
    }

    [TestMethod]
    public void AsignarInstructor_FallaElGuardado_ConservaLaClaseSinInstructor()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarClase(controlador);
        Exception? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoClases, () => error = Assert.Throws<Exception>(
            () => controlador.AsignarInstructor(1, Instructora)));

        // Assert
        Assert.IsTrue(error is IOException or UnauthorizedAccessException, error?.GetType().Name);
        Assert.IsNull(controlador.ObtenerClasePorId(1)!.IdInstructor);
    }

    [TestMethod]
    public void RetirarInstructor_ConInstructora_LaQuitaYGuardaElCambio()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarClase(controlador);
        controlador.AsignarInstructor(1, Instructora);

        // Act
        ClaseGimnasio clase = controlador.RetirarInstructor(1);

        // Assert
        Assert.IsNull(clase.IdInstructor);
        Assert.IsNull(clase.FechaAsignacionInstructor);
        Assert.AreEqual(SituacionInstructor.SinInstructor, CrearControlador().ObtenerInstructorAsignado(1).Situacion);
    }

    [TestMethod]
    public void RetirarInstructor_SinInstructora_LanzaExcepcion()
    {
        // Arrange
        var controlador = CrearControlador();
        DatosFicticios.RegistrarClase(controlador);

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.RetirarInstructor(1));

        // Assert
        Assert.AreEqual("La clase no tiene un instructor asignado.", error.Message);
    }

    [TestMethod]
    public void ObtenerInstructorAsignado_InstructoraYaNoCumpleRequisitos_LoIndica()
    {
        // Arrange: la instructora se desactiva después de la asignación.
        var controlador = CrearControlador();
        DatosFicticios.RegistrarClase(controlador);
        controlador.AsignarInstructor(1, Instructora);
        GuardarEntrenadores(estadoInstructora: EstadoCuenta.Inactivo);

        // Act
        InstructorAsignado asignado = CrearControlador().ObtenerInstructorAsignado(1);

        // Assert
        Assert.AreEqual(SituacionInstructor.NoCumpleRequisitos, asignado.Situacion);
        Assert.AreEqual(EstadoCuenta.Inactivo, asignado.Instructor?.Estado);
    }

    [TestMethod]
    public void ObtenerInstructorAsignado_InstructoraNoRegistrada_ConservaSuIdentificador()
    {
        // Arrange: la clase se consulta con un controlador de entrenadores vacío.
        var controlador = CrearControlador();
        DatosFicticios.RegistrarClase(controlador);
        controlador.AsignarInstructor(1, Instructora);

        // Act
        InstructorAsignado asignado = CrearControlador(Subcarpeta("sin-entrenadores")).ObtenerInstructorAsignado(1);

        // Assert
        Assert.AreEqual(SituacionInstructor.NoRegistrado, asignado.Situacion);
        Assert.AreEqual(Instructora, asignado.IdInstructor);
        Assert.IsNull(asignado.Instructor);
    }

    [TestMethod]
    public void ObtenerInstructorAsignado_ClaseInexistente_LanzaExcepcion()
    {
        // Arrange
        var controlador = CrearControlador();

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => controlador.ObtenerInstructorAsignado(1));

        // Assert
        Assert.AreEqual("La clase seleccionada no existe.", error.Message);
    }

    [TestMethod]
    public void ObtenerInstructoresDisponibles_ExcluyeNoHabilitadosActualYConConflicto()
    {
        // Arrange: la clase 1 tiene a Beatriz; Diana imparte una clase superpuesta.
        var controlador = CrearControlador();
        DatosFicticios.RegistrarClase(controlador);
        DatosFicticios.RegistrarClase(controlador, "Zumba",
            [new DatosHorario(DiaSemana.Lunes, new TimeOnly(8, 30), new TimeOnly(9, 30))]);
        controlador.AsignarInstructor(1, Instructora);
        controlador.AsignarInstructor(2, OtraInstructora);

        // Act
        List<DatosInstructor> disponibles = controlador.ObtenerInstructoresDisponibles(1);

        // Assert: solo instructoras activas y libres, ordenadas por nombre.
        CollectionAssert.AreEqual(
            new[] { "Alba Ficticio", "Carla Ficticio" }, disponibles.Select(d => d.NombreCompleto).ToArray());
    }
}
