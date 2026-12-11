using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Tests.Infraestructura;

/// <summary>
/// Datos ficticios válidos y reutilizables. Cada prueba cambia solo el dato que le interesa,
/// para que el escenario quede claro y no se repitan los demás valores.
/// </summary>
public static class DatosFicticios
{
    /// <summary>
    /// Fecha de nacimiento válida para los usuarios y entrenadores ficticios.
    /// </summary>
    public static DateTime Nacimiento { get; } = Fecha(1995, 1, 1);

    /// <summary>
    /// Fecha y hora sin zona horaria, el mismo tipo de fecha que maneja Buddy.
    /// </summary>
    public static DateTime Fecha(int anio, int mes, int dia, int hora = 0, int minuto = 0) =>
        new(anio, mes, dia, hora, minuto, 0, DateTimeKind.Unspecified);

    /// <summary>
    /// Contraseña válida de los entrenadores ficticios.
    /// </summary>
    public const string Contrasena = "Ficticia123";

    // El hash usa 600 000 iteraciones: se calcula una sola vez por ejecución
    // y lo comparten los entrenadores guardados directamente en el repositorio.
    private static readonly Lazy<(string Hash, string Sal)> credenciales =
        new(() => ServicioContrasenas.GenerarHash(Contrasena));

    // ===================== Usuarios =====================

    /// <summary>
    /// Registra un usuario ficticio con datos válidos, salvo los que se indiquen.
    /// </summary>
    /// <returns>El usuario registrado.</returns>
    public static Usuario RegistrarUsuario(
        UsuarioController controlador,
        string nombreUsuario = "ficticia.uno",
        string correo = "uno@ejemplo.com",
        string nombre = "Persona Ficticia",
        DateTime? fechaNacimiento = null,
        decimal pesoKg = 60m,
        decimal alturaMetros = 1.65m) =>
        controlador.RegistrarUsuario(
            nombre, nombreUsuario, fechaNacimiento ?? Nacimiento, pesoKg, alturaMetros, correo);

    /// <summary>
    /// Actualiza un usuario con datos válidos, salvo los que se indiquen.
    /// </summary>
    public static void ActualizarUsuario(
        UsuarioController controlador,
        int id,
        string nombreUsuario = "ficticia.uno",
        string correo = "uno@ejemplo.com",
        string nombre = "Persona Ficticia",
        decimal pesoKg = 60m,
        decimal alturaMetros = 1.65m) =>
        controlador.ActualizarUsuario(id, nombre, nombreUsuario, Nacimiento, pesoKg, alturaMetros, correo);

    // ===================== Entrenadores =====================

    /// <summary>
    /// Registra un entrenador ficticio mediante el controlador, con datos válidos salvo los que se indiquen.
    /// Calcula el hash de la contraseña, por lo que solo debe usarse en pruebas del registro.
    /// </summary>
    /// <returns>El entrenador registrado.</returns>
    public static Entrenador RegistrarEntrenador(
        EntrenadorController controlador,
        string identificacion = "1-1111-1111",
        string nombreUsuario = "entrenador.uno",
        string correo = "entrenador.uno@ejemplo.com",
        string telefono = "8888-1234",
        string nombre = "Entrenador",
        string primerApellido = "Ficticio",
        DateTime? fechaNacimiento = null,
        string contrasena = Contrasena,
        string? confirmacion = null,
        TipoEntrenador? tipo = TipoEntrenador.EntrenadorPersonal,
        EspecialidadEntrenador? especialidad = EspecialidadEntrenador.EntrenamientoFuerza,
        int aniosExperiencia = 3) =>
        controlador.RegistrarEntrenador(
            identificacion, nombre, primerApellido, segundoApellido: null, fechaNacimiento ?? Nacimiento,
            correo, nombreUsuario, telefono, contrasena, confirmacion ?? contrasena,
            tipo, especialidad, certificaciones: null, aniosExperiencia);

    /// <summary>
    /// Actualiza un entrenador con datos válidos, salvo los que se indiquen.
    /// </summary>
    /// <returns>El entrenador actualizado.</returns>
    public static Entrenador ActualizarEntrenador(
        EntrenadorController controlador,
        int id,
        string nombreUsuario = "entrenador.uno",
        string correo = "entrenador.uno@ejemplo.com",
        string telefono = "8888-1234",
        string nombre = "Entrenador",
        TipoEntrenador? tipo = TipoEntrenador.EntrenadorPersonal,
        int aniosExperiencia = 3) =>
        controlador.ActualizarEntrenador(
            id, nombre, "Ficticio", segundoApellido: null, Nacimiento, correo, nombreUsuario, telefono,
            tipo, EspecialidadEntrenador.EntrenamientoFuerza, certificaciones: null, aniosExperiencia);

    /// <summary>
    /// Crea un entrenador ficticio sin pasar por el registro, para preparar escenarios
    /// (por ejemplo, cuentas inactivas). Sus datos de acceso se derivan del identificador
    /// y su contraseña es <see cref="Contrasena"/>.
    /// </summary>
    public static Entrenador EntrenadorFicticio(
        int id,
        TipoEntrenador tipo = TipoEntrenador.EntrenadorPersonal,
        EstadoCuenta estado = EstadoCuenta.Activo,
        string nombre = "Entrenador") =>
        new(id, $"ID-{id}", nombre, "Ficticio", null, Nacimiento,
            $"entrenador{id}@ejemplo.com", $"entrenador.{id}", "88881234",
            credenciales.Value.Hash, credenciales.Value.Sal, tipo,
            tipo == TipoEntrenador.EntrenadorPersonal
                ? EspecialidadEntrenador.EntrenamientoFuerza
                : EspecialidadEntrenador.Yoga,
            null, 3, Buddy.Models.Entrenador.RolEntrenador, estado, Fecha(2025, 1, 1));

    /// <summary>
    /// Guarda entrenadores ficticios en la carpeta temporal indicada.
    /// </summary>
    public static void GuardarEntrenadores(string carpeta, params Entrenador[] entrenadores) =>
        new EntrenadorRepository(carpeta).GuardarEntrenadores(entrenadores.ToList());

    // ===================== Rutinas =====================

    /// <summary>
    /// Datos válidos de un ejercicio, salvo los que se indiquen.
    /// </summary>
    public static DatosEjercicio Ejercicio(
        DiaSemana? dia = DiaSemana.Lunes,
        int orden = 1,
        string nombre = "Sentadilla",
        int? id = null,
        string descripcion = "Mantener la espalda recta.",
        int series = 3,
        int repeticiones = 12,
        int descansoSegundos = 60,
        decimal? pesoKg = 20m,
        string? indicaciones = null) =>
        new(nombre, descripcion, dia, orden, series, repeticiones, descansoSegundos, pesoKg, indicaciones, id);

    /// <summary>
    /// Crea una rutina ficticia válida. Por defecto se entrena el lunes con un ejercicio.
    /// </summary>
    /// <returns>La rutina creada.</returns>
    public static Rutina CrearRutina(
        RutinaController controlador,
        int? idEntrenador = 1,
        string nombre = "Rutina Ficticia",
        ObjetivoRutina? objetivo = ObjetivoRutina.AcondicionamientoGeneral,
        IEnumerable<DiaSemana>? dias = null,
        IReadOnlyList<DatosEjercicio>? ejercicios = null,
        string descripcion = "Rutina de prueba.",
        int duracionMinutos = 45,
        NivelDificultad? dificultad = NivelDificultad.Principiante) =>
        controlador.CrearRutina(
            idEntrenador, nombre, objetivo, dificultad, descripcion, duracionMinutos,
            dias ?? [DiaSemana.Lunes], ejercicios ?? [Ejercicio()]);

    /// <summary>
    /// Modifica una rutina con datos válidos, salvo los que se indiquen.
    /// </summary>
    /// <returns>La rutina modificada.</returns>
    public static Rutina ModificarRutina(
        RutinaController controlador,
        int idRutina,
        IReadOnlyList<DatosEjercicio> ejercicios,
        int? idEntrenador = 1,
        string nombre = "Rutina Modificada",
        IEnumerable<DiaSemana>? dias = null) =>
        controlador.ModificarRutina(
            idRutina, idEntrenador, nombre, ObjetivoRutina.DesarrolloFuerza, NivelDificultad.Intermedio,
            "Descripción modificada.", 60, dias ?? [DiaSemana.Lunes], ejercicios);

    /// <summary>
    /// Crea una asignación con fechas indicadas, sin pasar por el controlador,
    /// para simular las respuestas de <see cref="IAsignacionesRutina"/>.
    /// </summary>
    public static AsignacionRutina Asignacion(
        int id, int idRutina, DateTime inicio, DateTime fin, int frecuencia = 1, int idUsuario = 1) =>
        new(id, idUsuario, 1, idRutina, inicio, fin, frecuencia, null, Fecha(2025, 1, 1));

    // ===================== Clases =====================

    /// <summary>
    /// Horario de clase con horas exactas.
    /// </summary>
    public static DatosHorario Horario(DiaSemana dia, int horaInicio, int horaFin) =>
        new(dia, new TimeOnly(horaInicio, 0), new TimeOnly(horaFin, 0));

    /// <summary>
    /// Registra una clase ficticia válida. Por defecto se imparte el lunes de 8:00 a 9:00.
    /// </summary>
    /// <returns>La clase registrada.</returns>
    public static ClaseGimnasio RegistrarClase(
        ClaseController controlador,
        string nombre = "Yoga Ficticio",
        IReadOnlyList<DatosHorario>? horarios = null,
        int capacidad = 20,
        string descripcion = "Clase de prueba.") =>
        controlador.RegistrarClase(nombre, descripcion, horarios ?? [Horario(DiaSemana.Lunes, 8, 9)], capacidad);

    // ===================== Búsqueda de usuarios =====================

    /// <summary>
    /// Búsqueda de usuarios por identificador, igual a la que usan los controladores
    /// cuando reciben un <see cref="UsuarioController"/>.
    /// </summary>
    public static Func<int, Usuario?> BusquedaDeUsuarios(UsuarioController usuarios) =>
        id => usuarios.ObtenerUsuarios().FirstOrDefault(u => u.Id == id);

    /// <summary>
    /// Crea un controlador de usuarios en la carpeta indicada con dos usuarios ficticios
    /// (identificadores 1 y 2) nacidos el <see cref="Nacimiento"/>.
    /// </summary>
    public static UsuarioController UsuariosRegistrados(string carpeta)
    {
        var usuarios = new UsuarioController(new UsuarioRepository(carpeta));
        RegistrarUsuario(usuarios);
        RegistrarUsuario(usuarios, "ficticio.dos", "dos@ejemplo.com");
        return usuarios;
    }

    // ===================== Metas =====================

    /// <summary>
    /// Crea una meta con fechas relativas a hoy, sin pasar por el controlador, para preparar
    /// metas cumplidas en el pasado o vencidas. Si se indica <paramref name="diaActualizacion"/>,
    /// la meta registra ese avance y queda cumplida cuando alcanza el objetivo.
    /// </summary>
    public static MetaPersonal Meta(
        int id,
        int diaCreacion,
        int diaLimite,
        int idUsuario = 1,
        decimal inicial = 0m,
        decimal objetivo = 10m,
        decimal? actual = null,
        int? diaActualizacion = null,
        string? descripcion = null)
    {
        DateTime creacion = DateTime.Today.AddDays(diaCreacion);
        DateTime? actualizacion = diaActualizacion == null ? null : DateTime.Today.AddDays(diaActualizacion.Value).AddHours(12);
        decimal valorActual = actual ?? inicial;
        bool cumplida = objetivo > inicial ? valorActual >= objetivo : valorActual <= objetivo;
        return new MetaPersonal(
            id, idUsuario, descripcion ?? $"Meta ficticia {id}", "kg", inicial, objetivo, valorActual,
            DateTime.Today.AddDays(diaLimite), creacion, actualizacion, cumplida ? actualizacion : null);
    }

    /// <summary>
    /// Guarda metas ficticias en la carpeta temporal indicada.
    /// </summary>
    public static void GuardarMetas(string carpeta, params MetaPersonal[] metas) =>
        new MetaRepository(carpeta).GuardarMetas(metas.ToList());

    // ===================== Mediciones =====================

    /// <summary>
    /// Datos válidos de una medición física tomada hace los días indicados, salvo los que se indiquen.
    /// </summary>
    public static DatosMedicion Medicion(
        int diasAtras = 1,
        decimal pesoKg = 70m,
        decimal estaturaCm = 170m,
        decimal? cinturaCm = null,
        decimal? porcentajeGrasa = null) =>
        new(DateTime.Today.AddDays(-diasAtras).AddHours(8), pesoKg, estaturaCm, cinturaCm,
            PorcentajeGrasa: porcentajeGrasa);

    // ===================== Mensualidades =====================

    /// <summary>
    /// Crea el pago de un mes con vencimiento relativo a hoy, sin pasar por el controlador,
    /// para preparar mensualidades vigentes, por vencer o vencidas.
    /// </summary>
    public static PagoMensualidad Pago(int id, int venceEnDias, int idUsuario = 1)
    {
        DateTime vencimiento = DateTime.Today.AddDays(venceEnDias);
        DateTime inicio = vencimiento.AddDays(-29);
        DateTime pago = inicio < DateTime.Today ? inicio : DateTime.Today;
        return new PagoMensualidad(id, idUsuario, "Persona Ficticia", 20_000m, pago, inicio, vencimiento, pago.AddHours(9));
    }

    /// <summary>
    /// Guarda pagos ficticios en la carpeta temporal indicada.
    /// </summary>
    public static void GuardarPagos(string carpeta, params PagoMensualidad[] pagos) =>
        new PagoMensualidadRepository(carpeta).GuardarPagos(pagos.ToList());

    // ===================== Asignaciones y visitas =====================

    /// <summary>
    /// Guarda asignaciones ficticias en la carpeta temporal indicada.
    /// </summary>
    public static void GuardarAsignaciones(string carpeta, params AsignacionRutina[] asignaciones) =>
        new AsignacionRutinaRepository(carpeta).GuardarAsignaciones(asignaciones.ToList());

    /// <summary>
    /// Guarda visitas ficticias en la carpeta temporal indicada.
    /// </summary>
    public static void GuardarVisitas(string carpeta, params Visita[] visitas) =>
        new VisitaRepository(carpeta).GuardarVisitas(visitas.ToList());
}
