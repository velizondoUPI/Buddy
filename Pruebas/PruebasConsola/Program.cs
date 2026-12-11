using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;
using PruebasConsola;

// Pruebas del PBI 1.2.1 con datos temporales. No escribe en %LocalAppData%\Buddy.

int aprobadas = 0, fallidas = 0;

void Comprobar(bool condicion, string descripcion)
{
    if (condicion) { aprobadas++; Console.WriteLine($"  OK    {descripcion}"); }
    else { fallidas++; Console.WriteLine($"  FALLO {descripcion}"); }
}

void DebeFallar(Action accion, string fragmentoMensaje, string descripcion)
{
    try
    {
        accion();
        Comprobar(false, $"{descripcion} (no lanzó excepción)");
    }
    catch (ArgumentException ex)
    {
        Comprobar(ex.Message.Contains(fragmentoMensaje, StringComparison.OrdinalIgnoreCase),
            $"{descripcion} -> \"{ex.Message}\"");
    }
}

// Fecha y hora sin zona horaria, el mismo tipo de fecha que maneja Buddy.
static DateTime Fecha(int anio, int mes, int dia, int hora = 0, int minuto = 0) =>
    new(anio, mes, dia, hora, minuto, 0, DateTimeKind.Unspecified);

// Modifica el texto de los JSON de prueba con un límite de tiempo, como protección ante entradas anómalas.
static string ReemplazarRegex(string texto, string patron, string reemplazo) =>
    System.Text.RegularExpressions.Regex.Replace(texto, patron, reemplazo,
        System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));

string carpeta = Path.Combine(
    AppContext.BaseDirectory, "datos-prueba", Guid.NewGuid().ToString("N"));
string rutaReal = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Buddy");

Comprobar(!carpeta.StartsWith(rutaReal, StringComparison.OrdinalIgnoreCase),
    $"La carpeta de prueba no es la carpeta real ({carpeta})");

var usuariosFicticios = new UsuariosFicticios(
    ("ana.user", "ana@correo.com"));

var controlador = new EntrenadorController(new EntrenadorRepository(carpeta), usuariosFicticios);

static Entrenador Registrar(
    EntrenadorController c,
    string identificacion = "1-2345-6789",
    string nombre = "Carlos",
    string primerApellido = "Mora",
    string? segundoApellido = "  ",
    DateTime? fecha = null,
    string correo = "carlos@buddy.com",
    string usuario = "cmora",
    string telefono = "+506 8888-1234",
    string contrasena = "Segura123",
    string? confirmacion = null,
    TipoEntrenador? tipo = TipoEntrenador.EntrenadorPersonal,
    EspecialidadEntrenador? especialidad = EspecialidadEntrenador.EntrenamientoFuerza,
    string? certificaciones = "",
    int anios = 5) =>
    c.RegistrarEntrenador(identificacion, nombre, primerApellido, segundoApellido,
        fecha ?? Fecha(1990, 5, 20), correo, usuario, telefono,
        contrasena, confirmacion ?? contrasena, tipo, especialidad, certificaciones, anios);

Console.WriteLine("1. Registro válido");
DateTime antes = DateTime.Now;
Entrenador e1 = Registrar(controlador);
Comprobar(e1.Id == 1, "ID asignado automáticamente = 1");
Comprobar(e1.Rol == "Entrenador", "Rol asignado: Entrenador");
Comprobar(e1.Estado == EstadoCuenta.Activo, "Estado asignado: Activo");
Comprobar(e1.FechaRegistro >= antes && e1.FechaRegistro <= DateTime.Now, "Fecha de registro automática");
Comprobar(e1.Telefono == "88881234", "Teléfono normalizado a 8 dígitos");
Comprobar(e1.SegundoApellido == null && e1.Certificaciones == null, "Campos opcionales vacíos se guardan como null");
Comprobar(e1.Edad >= 36, $"Edad calculada ({e1.Edad})");
Comprobar(ServicioContrasenas.VerificarContrasena("Segura123", e1.ContrasenaHash, e1.ContrasenaSalt), "El hash verifica la contraseña correcta");
Comprobar(!ServicioContrasenas.VerificarContrasena("Segura124", e1.ContrasenaHash, e1.ContrasenaSalt), "El hash rechaza una contraseña incorrecta");

Console.WriteLine("2. Contenido del JSON");
string rutaJson = Path.Combine(carpeta, "entrenadores.json");
string json = File.ReadAllText(rutaJson);
Comprobar(File.Exists(rutaJson), "Se creó entrenadores.json en la carpeta temporal");
Comprobar(!json.Contains("Segura123"), "La contraseña NO aparece en texto plano");
Comprobar(json.Contains("\"ContrasenaHash\"") && json.Contains("\"ContrasenaSalt\""), "Se guardan hash y sal");
Comprobar(json.Contains("\"EntrenadorPersonal\"") && json.Contains("\"EntrenamientoFuerza\"") && json.Contains("\"Activo\""), "Enumeraciones guardadas como texto");
Comprobar(!json.Contains("\"Edad\""), "La edad calculada no se guarda");

Console.WriteLine("3. Teléfonos válidos e IDs consecutivos");
string[] telefonosValidos = { "88881234", "8888-1234", "+50688881234", "+506 88881234" };
for (int i = 0; i < telefonosValidos.Length; i++)
{
    Entrenador e = Registrar(controlador, identificacion: $"ID-{i}", correo: $"t{i}@buddy.com",
        usuario: $"tel{i}", telefono: telefonosValidos[i],
        tipo: TipoEntrenador.InstructorClasesGrupales, especialidad: EspecialidadEntrenador.Yoga,
        segundoApellido: "Solís", certificaciones: "Certificación ACE");
    Comprobar(e.Telefono == "88881234" && e.Id == i + 2, $"Teléfono \"{telefonosValidos[i]}\" aceptado, ID {e.Id}");
}

Console.WriteLine("4. Validaciones de campos");
int cantidad = controlador.ObtenerEntrenadores().Count;
string jsonAntes = File.ReadAllText(rutaJson);
DebeFallar(() => Registrar(controlador, identificacion: " "), "identificación", "Identificación vacía");
DebeFallar(() => Registrar(controlador, identificacion: "12#45"), "identificación", "Identificación con caracteres inválidos");
DebeFallar(() => Registrar(controlador, identificacion: new string('9', 21)), "identificación", "Identificación de más de 20 caracteres");
DebeFallar(() => Registrar(controlador, nombre: ""), "nombre", "Nombre vacío");
DebeFallar(() => Registrar(controlador, primerApellido: " "), "primer apellido", "Primer apellido vacío");
DebeFallar(() => Registrar(controlador, fecha: DateTime.Today), "fecha", "Fecha de nacimiento igual a hoy");
DebeFallar(() => Registrar(controlador, fecha: DateTime.Today.AddYears(1)), "fecha", "Fecha de nacimiento futura");
DebeFallar(() => Registrar(controlador, correo: ""), "correo", "Correo vacío");
DebeFallar(() => Registrar(controlador, correo: "abc@"), "correo", "Correo con formato inválido");
DebeFallar(() => Registrar(controlador, usuario: " "), "nombre de usuario", "Nombre de usuario vacío");
DebeFallar(() => Registrar(controlador, telefono: ""), "teléfono", "Teléfono vacío");
foreach (string t in new[] { "1234567", "888812345", "+507 88881234", "8888 1234", "abcd-efgh" })
    DebeFallar(() => Registrar(controlador, telefono: t), "teléfono", $"Teléfono inválido \"{t}\"");
DebeFallar(() => Registrar(controlador, contrasena: "Corta12"), "8 caracteres", "Contraseña de 7 caracteres");
DebeFallar(() => Registrar(controlador, confirmacion: "Distinta123"), "confirmación", "Confirmación distinta");
DebeFallar(() => Registrar(controlador, tipo: null), "tipo", "Sin tipo de entrenador");
DebeFallar(() => Registrar(controlador, tipo: (TipoEntrenador)99), "tipo", "Tipo de entrenador inexistente");
DebeFallar(() => Registrar(controlador, especialidad: null), "especialidad", "Sin especialidad");
DebeFallar(() => Registrar(controlador, anios: -1), "experiencia", "Años de experiencia negativos");

Console.WriteLine("5. Duplicados");
DebeFallar(() => Registrar(controlador, identificacion: "123456789", correo: "x1@buddy.com", usuario: "x1"), "identificación", "Identificación repetida con otro formato (123456789)");
DebeFallar(() => Registrar(controlador, identificacion: "N1", usuario: "CMORA", correo: "x2@buddy.com"), "nombre de usuario", "Usuario repetido entre entrenadores (mayúsculas)");
DebeFallar(() => Registrar(controlador, identificacion: "N2", usuario: "x3", correo: "CARLOS@buddy.com"), "correo", "Correo repetido entre entrenadores (mayúsculas)");
DebeFallar(() => Registrar(controlador, identificacion: "N3", usuario: "Ana.User", correo: "x4@buddy.com"), "nombre de usuario", "Usuario que ya usa un usuario regular");
DebeFallar(() => Registrar(controlador, identificacion: "N4", usuario: "x5", correo: "ANA@correo.com"), "correo", "Correo que ya usa un usuario regular");
Comprobar(controlador.ObtenerEntrenadores().Count == cantidad, "Los registros rechazados no se agregaron en memoria");
Comprobar(File.ReadAllText(rutaJson) == jsonAntes, "Los registros rechazados no modificaron el JSON");

Console.WriteLine("6. Comprobaciones usadas por UsuarioController (sentido inverso)");
Comprobar(controlador.ExisteNombreUsuario(" CMora "), "ExisteNombreUsuario detecta a un entrenador");
Comprobar(controlador.ExisteCorreo("carlos@BUDDY.com"), "ExisteCorreo detecta a un entrenador");
Comprobar(!controlador.ExisteNombreUsuario("nadie") && !controlador.ExisteCorreo(""), "Devuelve false para cuentas inexistentes o vacías");

Console.WriteLine("7. Persistencia al reiniciar");
var recargado = new EntrenadorController(new EntrenadorRepository(carpeta), usuariosFicticios);
var lista = recargado.ObtenerEntrenadores();
Comprobar(lista.Count == 5, $"Se recuperan los 5 entrenadores ({lista.Count})");
Entrenador r1 = lista.First(e => e.Id == 1);
Comprobar(r1.Identificacion == e1.Identificacion && r1.NombreUsuario == e1.NombreUsuario
    && r1.Tipo == e1.Tipo && r1.Especialidad == e1.Especialidad && r1.FechaRegistro == e1.FechaRegistro,
    "Los datos recuperados coinciden con los registrados");
Comprobar(ServicioContrasenas.VerificarContrasena("Segura123", r1.ContrasenaHash, r1.ContrasenaSalt), "El hash recuperado sigue verificando la contraseña");
Entrenador e6 = Registrar(recargado, identificacion: "NUEVO-6", usuario: "nuevo6", correo: "n6@buddy.com");
Comprobar(e6.Id == 6, "La numeración continúa después de reiniciar (ID 6)");

Console.WriteLine("8. Reversión si falla el guardado");
File.SetAttributes(rutaJson, FileAttributes.ReadOnly);
try
{
    Registrar(recargado, identificacion: "FALLA", usuario: "falla", correo: "falla@buddy.com");
    Comprobar(false, "Se esperaba un error de escritura");
}
catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
{
    Comprobar(recargado.ObtenerEntrenadores().Count == 6, $"El entrenador se retiró de memoria tras el error ({ex.GetType().Name})");
}
finally
{
    File.SetAttributes(rutaJson, FileAttributes.Normal);
}
Entrenador e7 = Registrar(recargado, identificacion: "FALLA", usuario: "falla", correo: "falla@buddy.com");
Comprobar(e7.Id == 7, "Tras el error se puede volver a registrar con el ID esperado (7)");

Console.WriteLine("9. Recuperación desde el respaldo (.bak)");
File.WriteAllText(rutaJson, "{ contenido dañado");
var repoRespaldo = new EntrenadorRepository(carpeta);
var desdeRespaldo = new EntrenadorController(repoRespaldo, usuariosFicticios);
Comprobar(repoRespaldo.DatosRecuperadosDelRespaldo && desdeRespaldo.ObtenerEntrenadores().Count == 6,
    "Si el archivo principal está dañado se carga el respaldo");
try
{
    Registrar(desdeRespaldo, identificacion: "BLOQ", usuario: "bloq", correo: "bloq@buddy.com");
    Comprobar(false, "Se esperaba bloqueo de guardado");
}
catch (InvalidOperationException)
{
    Comprobar(desdeRespaldo.ObtenerEntrenadores().Count == 6, "Con datos del respaldo se bloquea el guardado y no se agrega nada");
}

Console.WriteLine("10. Lectura (solo lectura) de los usuarios reales");
var usuarioReal = new UsuarioController();
var reales = usuarioReal.ObtenerUsuarios();
if (reales.Count > 0)
{
    Comprobar(usuarioReal.ExisteNombreUsuario(reales[0].NombreUsuario.ToUpperInvariant()), "UsuarioController.ExisteNombreUsuario detecta un usuario real");
    Comprobar(!usuarioReal.ExisteNombreUsuario("no-existe-" + Guid.NewGuid()), "UsuarioController.ExisteNombreUsuario no da falsos positivos");
}
var conUsuariosReales = new EntrenadorController(
    new EntrenadorRepository(Path.Combine(carpeta, "reales")), usuarioReal);
if (reales.Count > 0)
{
    DebeFallar(() => Registrar(conUsuariosReales, usuario: reales[0].NombreUsuario),
        "nombre de usuario", "Un entrenador no puede usar el nombre de un usuario real");
}

// ===================== PBI 1.2.2 =====================
string carpeta2 = Path.Combine(carpeta, "pbi-1-2-2");
var ctrl = new EntrenadorController(new EntrenadorRepository(carpeta2), usuariosFicticios);
Entrenador a = Registrar(ctrl, identificacion: "1-1111-1111", usuario: "atrainer", correo: "a@buddy.com",
    nombre: "Ana", primerApellido: "Rojas", certificaciones: "NSCA", anios: 3);
Entrenador b = Registrar(ctrl, identificacion: "2-2222-2222", usuario: "btrainer", correo: "b@buddy.com",
    nombre: "Beto", primerApellido: "Vargas");
string rutaJson2 = Path.Combine(carpeta2, "entrenadores.json");

static Entrenador Actualizar(
    EntrenadorController c, int id,
    string nombre = "Ana María", string primerApellido = "Rojas", string? segundoApellido = "Lobo",
    DateTime? fecha = null, string correo = "ana.nueva@buddy.com", string usuario = "amaria",
    string telefono = "7777-6666",
    TipoEntrenador? tipo = TipoEntrenador.InstructorClasesGrupales,
    EspecialidadEntrenador? especialidad = EspecialidadEntrenador.Zumba,
    string? certificaciones = "Zumba Basic 1", int anios = 4) =>
    c.ActualizarEntrenador(id, nombre, primerApellido, segundoApellido,
        fecha ?? Fecha(1992, 3, 10), correo, usuario, telefono,
        tipo, especialidad, certificaciones, anios);

Console.WriteLine("11. Actualización válida (PBI 1.2.2)");
Entrenador act = Actualizar(ctrl, a.Id);
Comprobar(act.Id == a.Id && act.Identificacion == a.Identificacion, "Se conservan ID e identificación");
Comprobar(act.ContrasenaHash == a.ContrasenaHash && act.ContrasenaSalt == a.ContrasenaSalt, "Se conservan hash y sal de la contraseña");
Comprobar(act.Rol == a.Rol && act.Estado == a.Estado && act.FechaRegistro == a.FechaRegistro, "Se conservan rol, estado y fecha de registro");
Comprobar(act.Nombre == "Ana María" && act.SegundoApellido == "Lobo" && act.NombreUsuario == "amaria"
    && act.CorreoElectronico == "ana.nueva@buddy.com" && act.Telefono == "77776666",
    "Se actualizan datos personales y de contacto");
Comprobar(act.Tipo == TipoEntrenador.InstructorClasesGrupales && act.Especialidad == EspecialidadEntrenador.Zumba
    && act.Certificaciones == "Zumba Basic 1" && act.AniosExperiencia == 4, "Se actualizan datos profesionales");
Comprobar(act.FechaNacimiento == Fecha(1992, 3, 10), "Fecha de nacimiento actualizada");
int edadEsperada = DateTime.Today.Year - 1992 - (Fecha(1992, 3, 10) > DateTime.Today.AddYears(-(DateTime.Today.Year - 1992)) ? 1 : 0);
Comprobar(act.Edad == edadEsperada, $"La edad se recalcula ({act.Edad})");
Comprobar(ctrl.ObtenerEntrenadorPorId(a.Id)!.NombreUsuario == "amaria", "La lista en memoria refleja el cambio");
Comprobar(ctrl.ExisteNombreUsuario("amaria") && !ctrl.ExisteNombreUsuario("atrainer"),
    "Las comprobaciones para usuarios ven el nombre nuevo y liberan el anterior");
Entrenador quitar = Actualizar(ctrl, a.Id, segundoApellido: " ", certificaciones: "");
Comprobar(quitar.SegundoApellido == null && quitar.Certificaciones == null, "Se pueden borrar los campos opcionales");
Entrenador mismo = Actualizar(ctrl, a.Id, usuario: "AMARIA", correo: "ANA.NUEVA@buddy.com");
Comprobar(mismo.NombreUsuario == "AMARIA", "Conservar el propio usuario y correo no cuenta como duplicado");

Console.WriteLine("12. Validaciones de la actualización");
string jsonAntes2 = File.ReadAllText(rutaJson2);
DebeFallar(() => Actualizar(ctrl, 999), "no existe", "Entrenador inexistente");
DebeFallar(() => Actualizar(ctrl, a.Id, nombre: " "), "nombre", "Nombre vacío");
DebeFallar(() => Actualizar(ctrl, a.Id, primerApellido: ""), "primer apellido", "Primer apellido vacío");
DebeFallar(() => Actualizar(ctrl, a.Id, fecha: DateTime.Today), "fecha", "Fecha de nacimiento igual a hoy");
DebeFallar(() => Actualizar(ctrl, a.Id, correo: "sin-arroba"), "correo", "Correo inválido");
DebeFallar(() => Actualizar(ctrl, a.Id, usuario: ""), "nombre de usuario", "Usuario vacío");
DebeFallar(() => Actualizar(ctrl, a.Id, telefono: "123"), "teléfono", "Teléfono inválido");
DebeFallar(() => Actualizar(ctrl, a.Id, tipo: null), "tipo", "Sin tipo");
DebeFallar(() => Actualizar(ctrl, a.Id, especialidad: null), "especialidad", "Sin especialidad");
DebeFallar(() => Actualizar(ctrl, a.Id, anios: -2), "experiencia", "Experiencia negativa");
DebeFallar(() => Actualizar(ctrl, a.Id, usuario: "BTRAINER"), "nombre de usuario", "Usuario de otro entrenador");
DebeFallar(() => Actualizar(ctrl, a.Id, correo: "B@buddy.com"), "correo", "Correo de otro entrenador");
DebeFallar(() => Actualizar(ctrl, a.Id, usuario: "ana.user"), "nombre de usuario", "Usuario de un usuario regular");
DebeFallar(() => Actualizar(ctrl, a.Id, correo: "ana@correo.com"), "correo", "Correo de un usuario regular");
Comprobar(File.ReadAllText(rutaJson2) == jsonAntes2, "Las actualizaciones rechazadas no modificaron el JSON");
Comprobar(ctrl.ObtenerEntrenadorPorId(a.Id)!.NombreUsuario == "AMARIA", "Las actualizaciones rechazadas no modificaron la memoria");

Console.WriteLine("13. Reversión y persistencia de la actualización");
File.SetAttributes(rutaJson2, FileAttributes.ReadOnly);
try
{
    Actualizar(ctrl, a.Id, usuario: "fallido");
    Comprobar(false, "Se esperaba un error de escritura");
}
catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
{
    Comprobar(ctrl.ObtenerEntrenadorPorId(a.Id)!.NombreUsuario == "AMARIA" && !ctrl.ExisteNombreUsuario("fallido"),
        "Si falla el guardado, la memoria conserva los datos anteriores");
}
finally
{
    File.SetAttributes(rutaJson2, FileAttributes.Normal);
}
Actualizar(ctrl, a.Id, usuario: "amaria");
var ctrlRecargado = new EntrenadorController(new EntrenadorRepository(carpeta2), usuariosFicticios);
Entrenador rec = ctrlRecargado.ObtenerEntrenadorPorId(a.Id)!;
Comprobar(rec.NombreUsuario == "amaria" && rec.Tipo == TipoEntrenador.InstructorClasesGrupales
    && rec.Identificacion == "1-1111-1111" && rec.FechaRegistro == a.FechaRegistro,
    "Los cambios se conservan al reiniciar");
Comprobar(ctrlRecargado.ObtenerEntrenadorPorId(b.Id)!.NombreUsuario == "btrainer", "Los demás entrenadores no cambian");

Console.WriteLine("14. Cambio de contraseña");
string jsonAntes3 = File.ReadAllText(rutaJson2);
DebeFallar(() => ctrlRecargado.CambiarContrasena(999, "Segura123", "NuevaClave1", "NuevaClave1"), "no existe", "Entrenador inexistente");
DebeFallar(() => ctrlRecargado.CambiarContrasena(a.Id, "", "NuevaClave1", "NuevaClave1"), "actual", "Contraseña actual vacía");
DebeFallar(() => ctrlRecargado.CambiarContrasena(a.Id, "Incorrecta1", "NuevaClave1", "NuevaClave1"), "no es correcta", "Contraseña actual incorrecta");
DebeFallar(() => ctrlRecargado.CambiarContrasena(a.Id, "Segura123", "Corta1", "Corta1"), "8 caracteres", "Contraseña nueva corta");
DebeFallar(() => ctrlRecargado.CambiarContrasena(a.Id, "Segura123", "NuevaClave1", "NuevaClave2"), "confirmación", "Confirmación distinta");
DebeFallar(() => ctrlRecargado.CambiarContrasena(a.Id, "Segura123", "Segura123", "Segura123"), "distinta", "Nueva igual a la actual");
Comprobar(File.ReadAllText(rutaJson2) == jsonAntes3, "Los cambios de contraseña rechazados no modificaron el JSON");
ctrlRecargado.CambiarContrasena(a.Id, "Segura123", "NuevaClave1", "NuevaClave1");
Entrenador conClave = ctrlRecargado.ObtenerEntrenadorPorId(a.Id)!;
Comprobar(ServicioContrasenas.VerificarContrasena("NuevaClave1", conClave.ContrasenaHash, conClave.ContrasenaSalt)
    && !ServicioContrasenas.VerificarContrasena("Segura123", conClave.ContrasenaHash, conClave.ContrasenaSalt),
    "La contraseña nueva funciona y la anterior ya no");
Comprobar(conClave.ContrasenaSalt != rec.ContrasenaSalt, "Se generó una sal nueva");
Comprobar(conClave.NombreUsuario == rec.NombreUsuario && conClave.Tipo == rec.Tipo && conClave.FechaRegistro == rec.FechaRegistro,
    "Cambiar la contraseña no modifica los demás datos");
string jsonFinal = File.ReadAllText(rutaJson2);
Comprobar(!jsonFinal.Contains("NuevaClave1") && !jsonFinal.Contains("Segura123"), "Ninguna contraseña aparece en texto plano en el JSON");
var ctrlTercero = new EntrenadorController(new EntrenadorRepository(carpeta2), usuariosFicticios);
Entrenador persistido = ctrlTercero.ObtenerEntrenadorPorId(a.Id)!;
Comprobar(ServicioContrasenas.VerificarContrasena("NuevaClave1", persistido.ContrasenaHash, persistido.ContrasenaSalt),
    "La contraseña nueva se conserva al reiniciar");

// ===================== PBI 1.3.1 =====================
string carpeta3 = Path.Combine(carpeta, "pbi-1-3-1");
var repoEntrenadores3 = new EntrenadorRepository(carpeta3);
static Entrenador NuevoEntrenador(int id, string usuario, TipoEntrenador tipo, EstadoCuenta estado) =>
    new Entrenador(id, $"ID-{id}", "Nombre", "Apellido", null, Fecha(1990, 1, 1),
        $"{usuario}@buddy.com", usuario, "88881234", "hash", "sal", tipo,
        EspecialidadEntrenador.EntrenamientoFuerza, null, 2, Entrenador.RolEntrenador, estado, DateTime.Now);
repoEntrenadores3.GuardarEntrenadores(new List<Entrenador>
{
    NuevoEntrenador(1, "personal", TipoEntrenador.EntrenadorPersonal, EstadoCuenta.Activo),
    NuevoEntrenador(2, "grupal", TipoEntrenador.InstructorClasesGrupales, EstadoCuenta.Activo),
    NuevoEntrenador(3, "inactivo", TipoEntrenador.EntrenadorPersonal, EstadoCuenta.Inactivo)
});
var entrenadores3 = new EntrenadorController(new EntrenadorRepository(carpeta3), usuariosFicticios);
var rutinas = new RutinaController(new RutinaRepository(carpeta3), entrenadores3);
string rutaRutinas = Path.Combine(carpeta3, "rutinas.json");

static DatosEjercicio Ej(DiaSemana? dia, int orden, string nombre = "Sentadilla", string descripcion = "Espalda recta",
    int series = 4, int reps = 10, int descanso = 90, decimal? peso = null, string? indicaciones = null) =>
    new(nombre, descripcion, dia, orden, series, reps, descanso, peso, indicaciones);

static List<DatosEjercicio> EjerciciosBase() => new()
{
    Ej(DiaSemana.Miercoles, 1, nombre: "Plancha", descripcion: "Abdomen firme", series: 3, reps: 1, descanso: 30),
    Ej(DiaSemana.Lunes, 2, nombre: "  Press banca ", descripcion: "Bajar controlado", peso: 40.5m, indicaciones: "Con asistencia"),
    Ej(DiaSemana.Lunes, 1, nombre: "Sentadilla", indicaciones: "  ")
};

static Rutina Crear(
    RutinaController c,
    int? creador = 1, string nombre = "Fuerza inicial", ObjetivoRutina? objetivo = ObjetivoRutina.DesarrolloFuerza,
    NivelDificultad? dificultad = NivelDificultad.Principiante, string descripcion = "Rutina básica de fuerza",
    int duracion = 60, IEnumerable<DiaSemana>? dias = null, IReadOnlyList<DatosEjercicio>? ejercicios = null) =>
    c.CrearRutina(creador, nombre, objetivo, dificultad, descripcion, duracion,
        dias ?? new[] { DiaSemana.Miercoles, DiaSemana.Lunes, DiaSemana.Lunes },
        ejercicios ?? EjerciciosBase());

void FallaEjercicio(Action accion, int indiceEsperado, string fragmento, string descripcion)
{
    try
    {
        accion();
        Comprobar(false, $"{descripcion} (no lanzó excepción)");
    }
    catch (ValidacionEjercicioException ex)
    {
        Comprobar(ex.IndiceEjercicio == indiceEsperado && ex.Message.Contains(fragmento, StringComparison.OrdinalIgnoreCase),
            $"{descripcion} -> [{ex.IndiceEjercicio}] \"{ex.Message}\"");
    }
    catch (ArgumentException ex)
    {
        Comprobar(false, $"{descripcion} (excepción sin índice: \"{ex.Message}\")");
    }
}

Console.WriteLine("15. Creación válida de rutina (PBI 1.3.1)");
DateTime antesRutina = DateTime.Now;
Rutina ru1 = Crear(rutinas);
Comprobar(ru1.Id == 1 && ru1.IdEntrenadorCreador == 1, "ID único y entrenador creador registrados");
Comprobar(ru1.Estado == EstadoRutina.Activa, "Estado inicial: Activa");
Comprobar(ru1.FechaCreacion >= antesRutina && ru1.FechaCreacion <= DateTime.Now, "Fecha de creación automática");
Comprobar(ru1.DiasEntrenamiento.SequenceEqual(new[] { DiaSemana.Lunes, DiaSemana.Miercoles }), "Días ordenados y sin repetir");
Comprobar(ru1.Ejercicios.Select(e => e.Nombre).SequenceEqual(new[] { "Sentadilla", "Press banca", "Plancha" }),
    "Ejercicios ordenados por día y orden de ejecución, con nombres sin espacios sobrantes");
Comprobar(ru1.Ejercicios.Select(e => e.Id).SequenceEqual(new[] { 1, 2, 3 }), "Identificadores de ejercicios 1, 2, 3");
Comprobar(ru1.Ejercicios[1].PesoRecomendadoKg == 40.5m && ru1.Ejercicios[0].PesoRecomendadoKg == null, "Peso recomendado opcional");
Comprobar(ru1.Ejercicios[0].Indicaciones == null && ru1.Ejercicios[1].Indicaciones == "Con asistencia", "Indicaciones opcionales");
Comprobar(ru1.ObtenerEjerciciosDelDia(DiaSemana.Lunes).Count() == 2, "Varios ejercicios en un mismo día");
Comprobar(rutinas.ObtenerRutinaPorId(1) == ru1 && rutinas.ObtenerRutinaPorId(99) == null, "ObtenerRutinaPorId");

Console.WriteLine("16. Contenido de rutinas.json");
string jsonRutinas = File.ReadAllText(rutaRutinas);
Comprobar(jsonRutinas.Contains("\"DesarrolloFuerza\"") && jsonRutinas.Contains("\"Principiante\"")
    && jsonRutinas.Contains("\"Lunes\"") && jsonRutinas.Contains("\"Activa\""), "Enumeraciones guardadas como texto");
Comprobar(jsonRutinas.Contains("\"Ejercicios\"") && jsonRutinas.Contains("Press banca"), "Rutina y ejercicios en el mismo archivo");

Console.WriteLine("17. Validaciones de datos generales");
int cantidadRutinas = rutinas.ObtenerRutinas().Count;
string jsonRutinasAntes = File.ReadAllText(rutaRutinas);
DebeFallar(() => Crear(rutinas, creador: null), "entrenador creador", "Sin entrenador creador");
DebeFallar(() => Crear(rutinas, creador: 99), "no existe", "Entrenador creador inexistente");
DebeFallar(() => Crear(rutinas, creador: 2), "entrenador personal", "Creador instructor de clases grupales");
DebeFallar(() => Crear(rutinas, creador: 3), "activa", "Creador con cuenta inactiva");
DebeFallar(() => Crear(rutinas, nombre: "  "), "nombre de la rutina", "Nombre vacío");
DebeFallar(() => Crear(rutinas, nombre: new string('x', 101)), "100 caracteres", "Nombre de más de 100 caracteres");
DebeFallar(() => Crear(rutinas, objetivo: null), "objetivo", "Sin objetivo");
DebeFallar(() => Crear(rutinas, objetivo: (ObjetivoRutina)42), "objetivo", "Objetivo inexistente");
DebeFallar(() => Crear(rutinas, dificultad: null), "dificultad", "Sin dificultad");
DebeFallar(() => Crear(rutinas, descripcion: ""), "descripción de la rutina", "Descripción vacía");
DebeFallar(() => Crear(rutinas, descripcion: new string('x', 1001)), "1000 caracteres", "Descripción de más de 1000 caracteres");
DebeFallar(() => Crear(rutinas, duracion: 0), "duración", "Duración 0");
DebeFallar(() => Crear(rutinas, duracion: -5), "duración", "Duración negativa");
DebeFallar(() => Crear(rutinas, dias: Array.Empty<DiaSemana>()), "al menos un día", "Sin días de entrenamiento");
DebeFallar(() => Crear(rutinas, dias: new[] { (DiaSemana)9 }), "días", "Día inexistente");
DebeFallar(() => Crear(rutinas, ejercicios: new List<DatosEjercicio>()), "al menos un ejercicio", "Sin ejercicios");
DebeFallar(() => Crear(rutinas, dias: new[] { DiaSemana.Lunes, DiaSemana.Miercoles, DiaSemana.Viernes }),
    "viernes no tiene ejercicios", "Día seleccionado sin ejercicios");

Console.WriteLine("18. Validaciones de ejercicios (con posición)");
static List<DatosEjercicio> ConCambio(int indice, DatosEjercicio cambio)
{
    var lista = EjerciciosBase();
    lista[indice] = cambio;
    return lista;
}
FallaEjercicio(() => Crear(rutinas, ejercicios: ConCambio(1, Ej(DiaSemana.Lunes, 2, nombre: " "))), 1, "nombre del ejercicio", "Ejercicio sin nombre");
FallaEjercicio(() => Crear(rutinas, ejercicios: ConCambio(2, Ej(DiaSemana.Lunes, 1, descripcion: ""))), 2, "descripción", "Ejercicio sin descripción");
FallaEjercicio(() => Crear(rutinas, ejercicios: ConCambio(0, Ej(null, 1))), 0, "día", "Ejercicio sin día");
FallaEjercicio(() => Crear(rutinas, ejercicios: ConCambio(0, Ej(DiaSemana.Viernes, 1))), 0, "no está seleccionado", "Ejercicio en un día no seleccionado");
FallaEjercicio(() => Crear(rutinas, ejercicios: ConCambio(0, Ej(DiaSemana.Miercoles, 0))), 0, "orden", "Orden 0");
FallaEjercicio(() => Crear(rutinas, ejercicios: ConCambio(0, Ej(DiaSemana.Miercoles, 1, series: 0))), 0, "series", "Series 0");
FallaEjercicio(() => Crear(rutinas, ejercicios: ConCambio(0, Ej(DiaSemana.Miercoles, 1, reps: 0))), 0, "repeticiones", "Repeticiones 0");
FallaEjercicio(() => Crear(rutinas, ejercicios: ConCambio(0, Ej(DiaSemana.Miercoles, 1, descanso: -1))), 0, "descanso", "Descanso negativo");
FallaEjercicio(() => Crear(rutinas, ejercicios: ConCambio(0, Ej(DiaSemana.Miercoles, 1, peso: -0.5m))), 0, "peso", "Peso recomendado negativo");
FallaEjercicio(() => Crear(rutinas, ejercicios: ConCambio(0, Ej(DiaSemana.Miercoles, 1, indicaciones: new string('x', 501)))), 0, "500 caracteres", "Indicaciones de más de 500 caracteres");
FallaEjercicio(() => Crear(rutinas, ejercicios: ConCambio(1, Ej(DiaSemana.Lunes, 1, nombre: "Remo"))), 2, "orden 1", "Orden repetido en el mismo día");
Rutina mismoOrdenOtroDia = Crear(rutinas, nombre: "Orden por día", ejercicios: new List<DatosEjercicio>
{
    Ej(DiaSemana.Lunes, 1), Ej(DiaSemana.Miercoles, 1, nombre: "Remo")
});
Comprobar(mismoOrdenOtroDia.Id == 2, "El mismo orden en días distintos sí se permite");
cantidadRutinas++;
jsonRutinasAntes = File.ReadAllText(rutaRutinas);
DebeFallar(() => Crear(rutinas, nombre: ""), "nombre", "Comprobación previa a revisar el JSON");
Comprobar(rutinas.ObtenerRutinas().Count == cantidadRutinas && File.ReadAllText(rutaRutinas) == jsonRutinasAntes,
    "Las rutinas rechazadas no se agregan en memoria ni modifican el JSON");

Console.WriteLine("19. Persistencia de rutinas");
var rutinasRecargadas = new RutinaController(new RutinaRepository(carpeta3), entrenadores3);
Rutina rr1 = rutinasRecargadas.ObtenerRutinaPorId(1)!;
Comprobar(rutinasRecargadas.ObtenerRutinas().Count == 2, "Se recuperan las rutinas guardadas");
Comprobar(rr1.Nombre == ru1.Nombre && rr1.Objetivo == ru1.Objetivo && rr1.Dificultad == ru1.Dificultad
    && rr1.DuracionMinutos == 60 && rr1.FechaCreacion == ru1.FechaCreacion
    && rr1.DiasEntrenamiento.SequenceEqual(ru1.DiasEntrenamiento), "Datos generales recuperados");
Comprobar(rr1.Ejercicios.Count == 3 && rr1.Ejercicios.Select(e => (e.Id, e.Nombre, e.Dia, e.Orden, e.Series, e.Repeticiones, e.DescansoSegundos, e.PesoRecomendadoKg))
    .SequenceEqual(ru1.Ejercicios.Select(e => (e.Id, e.Nombre, e.Dia, e.Orden, e.Series, e.Repeticiones, e.DescansoSegundos, e.PesoRecomendadoKg))),
    "Ejercicios recuperados con día, orden, series, repeticiones, descanso y peso");
Comprobar(Crear(rutinasRecargadas, nombre: "Tercera").Id == 3, "La numeración continúa después de reiniciar");

Console.WriteLine("20. Rutinas disponibles");
string carpeta4 = Path.Combine(carpeta, "disponibles");
var repoDisponibles = new RutinaRepository(carpeta4);
var ejerciciosModelo = new List<EjercicioRutina> { new(1, "Trote", "Suave", DiaSemana.Lunes, 1, 1, 1, 0, null, null) };
repoDisponibles.GuardarRutinas(new List<Rutina>
{
    new(1, "Activa", ObjetivoRutina.MejoraResistencia, NivelDificultad.Intermedio, "d", 30,
        new[] { DiaSemana.Lunes }, ejerciciosModelo, 1, DateTime.Now, EstadoRutina.Activa),
    new(2, "Eliminada", ObjetivoRutina.MejoraResistencia, NivelDificultad.Intermedio, "d", 30,
        new[] { DiaSemana.Lunes }, ejerciciosModelo, 1, DateTime.Now, EstadoRutina.Eliminada)
});
var controlDisponibles = new RutinaController(new RutinaRepository(carpeta4), entrenadores3);
Comprobar(controlDisponibles.ObtenerRutinasDisponibles().Select(r => r.Nombre).SequenceEqual(new[] { "Activa" })
    && controlDisponibles.ObtenerRutinas().Count == 2, "ObtenerRutinasDisponibles excluye las rutinas eliminadas");

Console.WriteLine("21. Reversión y respaldo de rutinas");
File.SetAttributes(rutaRutinas, FileAttributes.ReadOnly);
try
{
    Crear(rutinasRecargadas, nombre: "Falla");
    Comprobar(false, "Se esperaba un error de escritura");
}
catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
{
    Comprobar(rutinasRecargadas.ObtenerRutinas().Count == 3, "Si falla el guardado, la rutina no queda en memoria");
}
finally
{
    File.SetAttributes(rutaRutinas, FileAttributes.Normal);
}
Comprobar(Crear(rutinasRecargadas, nombre: "Tras el error").Id == 4, "Tras el error se conserva la numeración");
File.WriteAllText(rutaRutinas, "[ dañado");
var repoRespaldoRutinas = new RutinaRepository(carpeta3);
var rutinasRespaldo = new RutinaController(repoRespaldoRutinas, entrenadores3);
Comprobar(repoRespaldoRutinas.DatosRecuperadosDelRespaldo && rutinasRespaldo.ObtenerRutinas().Count == 3,
    "Si rutinas.json está dañado se carga el respaldo");
try
{
    Crear(rutinasRespaldo, nombre: "Bloqueada");
    Comprobar(false, "Se esperaba bloqueo de guardado");
}
catch (InvalidOperationException)
{
    Comprobar(rutinasRespaldo.ObtenerRutinas().Count == 3, "Con datos del respaldo se bloquea el guardado");
}

// ===================== PBI 1.2.3 =====================
string carpeta5 = Path.Combine(carpeta, "pbi-1-2-3");
new EntrenadorRepository(carpeta5).GuardarEntrenadores(new List<Entrenador>
{
    NuevoEntrenador(1, "personal1", TipoEntrenador.EntrenadorPersonal, EstadoCuenta.Activo),
    NuevoEntrenador(2, "grupal2", TipoEntrenador.InstructorClasesGrupales, EstadoCuenta.Activo),
    NuevoEntrenador(3, "inactivo3", TipoEntrenador.EntrenadorPersonal, EstadoCuenta.Inactivo),
    NuevoEntrenador(4, "personal4", TipoEntrenador.EntrenadorPersonal, EstadoCuenta.Activo)
});
static EjercicioRutina EjModelo(int id, DiaSemana dia) => new(id, $"Ejercicio {id}", "Descripción", dia, 1, 3, 10, 60, null, null);
static Rutina RutinaModelo(int id, string nombre, EstadoRutina estado, params DiaSemana[] dias) =>
    new(id, nombre, ObjetivoRutina.AcondicionamientoGeneral, NivelDificultad.Principiante, "Descripción", 45,
        dias, dias.Select((d, i) => EjModelo(i + 1, d)).ToList(), 1, DateTime.Now, estado);
new RutinaRepository(carpeta5).GuardarRutinas(new List<Rutina>
{
    RutinaModelo(1, "Fuerza", EstadoRutina.Activa, DiaSemana.Lunes, DiaSemana.Miercoles),
    RutinaModelo(2, "Cardio", EstadoRutina.Activa, DiaSemana.Viernes),
    RutinaModelo(3, "Retirada", EstadoRutina.Eliminada, DiaSemana.Martes)
});
var usuariosPrueba = new Dictionary<int, Usuario>
{
    [1] = new Usuario(1, "Ana Pérez", "anap", Fecha(1995, 1, 1), 60m, 1.65m, "ana.p@correo.com"),
    [2] = new Usuario(2, "Luis Mora", "luism", Fecha(1990, 6, 15), 80m, 1.80m, "luis@correo.com")
};
var entrenadores5 = new EntrenadorController(new EntrenadorRepository(carpeta5), usuariosFicticios);
var rutinas5 = new RutinaController(new RutinaRepository(carpeta5), entrenadores5);
var asig = new AsignacionRutinaController(new AsignacionRutinaRepository(carpeta5),
    id => usuariosPrueba.GetValueOrDefault(id), entrenadores5, rutinas5);
string rutaAsig = Path.Combine(carpeta5, "asignaciones_rutinas.json");
DateTime hoy = DateTime.Today;

AsignacionRutina Asignar(
    AsignacionRutinaController c, int? usuario = 1, int? entrenador = 1, int? rutina = 1,
    DateTime? inicio = null, DateTime? fin = null, int frecuencia = 2, string? indicaciones = null) =>
    c.AsignarRutina(usuario, entrenador, rutina, inicio ?? hoy, fin ?? hoy.AddDays(27), frecuencia, indicaciones);

Console.WriteLine("22. Asignación válida (PBI 1.2.3)");
DateTime antesAsig = DateTime.Now;
AsignacionRutina a1 = Asignar(asig, inicio: hoy.AddHours(15), indicaciones: "  ");
Comprobar(a1.Id == 1 && a1.IdUsuario == 1 && a1.IdEntrenador == 1 && a1.IdRutina == 1,
    "ID único y relación usuario-entrenador-rutina por identificadores");
Comprobar(a1.FechaInicio == hoy && a1.FechaFin == hoy.AddDays(27) && a1.FrecuenciaSemanal == 2,
    "Fechas (sin hora) y frecuencia guardadas");
Comprobar(a1.FechaCreacion >= antesAsig && a1.FechaCreacion <= DateTime.Now, "Fecha de creación automática");
Comprobar(a1.Estado == EstadoAsignacion.Activa, "Estado inicial Activa cuando empieza hoy");
Comprobar(a1.Indicaciones == null, "Indicaciones vacías se guardan como null");
AsignacionRutina a2 = Asignar(asig, rutina: 2, inicio: hoy.AddDays(7), fin: hoy.AddDays(30), frecuencia: 1,
    indicaciones: " Descansar entre series ");
Comprobar(a2.Estado == EstadoAsignacion.Programada && a2.Indicaciones == "Descansar entre series",
    "Estado inicial Programada cuando empieza después; indicaciones sin espacios sobrantes");
AsignacionRutina a3 = Asignar(asig, rutina: 2, inicio: hoy.AddDays(31), fin: hoy.AddDays(40), frecuencia: 1);
Comprobar(a3.Id == 3, "Un usuario puede tener varias rutinas activas o programadas");

Console.WriteLine("23. Cálculo del estado");
DateTime i0 = Fecha(2026, 1, 10), f0 = Fecha(2026, 1, 20);
Comprobar(AsignacionRutina.CalcularEstado(i0, f0, Fecha(2026, 1, 9)) == EstadoAsignacion.Programada, "Antes del inicio: Programada");
Comprobar(AsignacionRutina.CalcularEstado(i0, f0, i0) == EstadoAsignacion.Activa, "El día de inicio: Activa");
Comprobar(AsignacionRutina.CalcularEstado(i0, f0, f0.AddHours(23)) == EstadoAsignacion.Activa, "El día de finalización: Activa");
Comprobar(AsignacionRutina.CalcularEstado(i0, f0, Fecha(2026, 1, 21)) == EstadoAsignacion.Finalizada, "Después del fin: Finalizada");
Comprobar(a1.CalcularEstado(hoy.AddDays(28)) == EstadoAsignacion.Finalizada, "Una asignación pasa a Finalizada sin modificarse");

Console.WriteLine("24. Validaciones de la asignación");
int cantidadAsig = asig.ObtenerAsignaciones().Count;
string jsonAsigAntes = File.ReadAllText(rutaAsig);
DebeFallar(() => Asignar(asig, usuario: null), "seleccionar un usuario", "Sin usuario");
DebeFallar(() => Asignar(asig, usuario: 99), "usuario seleccionado no existe", "Usuario inexistente");
DebeFallar(() => Asignar(asig, entrenador: null), "seleccionar el entrenador", "Sin entrenador");
DebeFallar(() => Asignar(asig, entrenador: 99), "entrenador seleccionado no existe", "Entrenador inexistente");
DebeFallar(() => Asignar(asig, entrenador: 2, usuario: 2), "entrenador personal", "Instructor de clases grupales");
DebeFallar(() => Asignar(asig, entrenador: 3, usuario: 2), "cuenta activa", "Entrenador inactivo");
DebeFallar(() => Asignar(asig, rutina: null), "seleccionar una rutina", "Sin rutina");
DebeFallar(() => Asignar(asig, rutina: 99), "rutina seleccionada no existe", "Rutina inexistente");
DebeFallar(() => Asignar(asig, rutina: 3, usuario: 2), "no está disponible", "Rutina eliminada");
DebeFallar(() => Asignar(asig, usuario: 2, inicio: hoy.AddDays(-1)), "anterior a hoy", "Inicio anterior a hoy");
DebeFallar(() => Asignar(asig, usuario: 2, inicio: hoy.AddDays(5), fin: hoy.AddDays(4)), "finalización", "Fin anterior al inicio");
DebeFallar(() => Asignar(asig, usuario: 2, frecuencia: 0), "entre 1 y 7", "Frecuencia 0");
DebeFallar(() => Asignar(asig, usuario: 2, frecuencia: 8), "entre 1 y 7", "Frecuencia 8");
DebeFallar(() => Asignar(asig, usuario: 2, indicaciones: new string('x', 501)), "500 caracteres", "Indicaciones de más de 500 caracteres");
Comprobar(asig.ObtenerAsignaciones().Count == cantidadAsig && File.ReadAllText(rutaAsig) == jsonAsigAntes,
    "Las asignaciones rechazadas no se agregan en memoria ni modifican el JSON");
AsignacionRutina mismoDia = Asignar(asig, usuario: 2, rutina: 2, inicio: hoy, fin: hoy, frecuencia: 1);
Comprobar(mismoDia.FechaInicio == mismoDia.FechaFin, "Se permite que el inicio y el fin sean el mismo día");

Console.WriteLine("25. Asignaciones duplicadas (misma rutina, mismo usuario, fechas que coinciden)");
DebeFallar(() => Asignar(asig), "ya tiene asignada esta rutina", "Mismas fechas");
DebeFallar(() => Asignar(asig, inicio: hoy.AddDays(20), fin: hoy.AddDays(40)), "ya tiene asignada", "Solapamiento parcial");
DebeFallar(() => Asignar(asig, inicio: hoy.AddDays(5), fin: hoy.AddDays(6)), "ya tiene asignada", "Período contenido");
DebeFallar(() => Asignar(asig, inicio: hoy, fin: hoy.AddDays(60)), "ya tiene asignada", "Período que contiene al existente");
DebeFallar(() => Asignar(asig, inicio: hoy.AddDays(27), fin: hoy.AddDays(40)),
    $"{hoy:dd/MM/yyyy} al {hoy.AddDays(27):dd/MM/yyyy}", "Coincide solo el último día (el mensaje indica las fechas)");
AsignacionRutina contigua = Asignar(asig, inicio: hoy.AddDays(28), fin: hoy.AddDays(40));
Comprobar(contigua.IdRutina == 1, "Se permite un período que empieza justo después del anterior");
AsignacionRutina otroUsuario = Asignar(asig, usuario: 2, entrenador: 4);
Comprobar(otroUsuario.IdUsuario == 2, "Se permite la misma rutina en las mismas fechas para otro usuario");

Console.WriteLine("26. Advertencia de frecuencia semanal");
Comprobar(asig.ObtenerAdvertenciaFrecuencia(1, 2) == null, "Sin advertencia cuando coincide con los días de la rutina");
string? advertencia = asig.ObtenerAdvertenciaFrecuencia(1, 3);
Comprobar(advertencia != null && advertencia.Contains("2 días") && advertencia.Contains("3 días"),
    $"Advertencia cuando no coincide -> \"{advertencia}\"");
Comprobar(asig.ObtenerAdvertenciaFrecuencia(2, 5)!.Contains("1 día de entrenamiento"), "Texto en singular para 1 día");
Comprobar(asig.ObtenerAdvertenciaFrecuencia(99, 3) == null, "Sin advertencia para rutinas inexistentes");
AsignacionRutina conAdvertencia = Asignar(asig, usuario: 2, rutina: 1, inicio: hoy.AddDays(100), fin: hoy.AddDays(110), frecuencia: 5);
Comprobar(conAdvertencia.FrecuenciaSemanal == 5, "La advertencia no impide asignar una frecuencia distinta");

Console.WriteLine("27. Consulta de rutinas asignadas");
var deUsuario1 = asig.ObtenerAsignacionesPorUsuario(1);
Comprobar(deUsuario1.Count == 4 && deUsuario1.All(a => a.IdUsuario == 1), $"Por usuario: solo las del usuario ({deUsuario1.Count})");
Comprobar(deUsuario1.Select(a => a.FechaInicio).SequenceEqual(deUsuario1.Select(a => a.FechaInicio).OrderByDescending(f => f)),
    "Ordenadas de la más reciente a la más antigua");
Comprobar(asig.ObtenerAsignacionesPorEntrenador(4).Select(a => a.Id).SequenceEqual(new[] { otroUsuario.Id }),
    "Por entrenador: solo las que asignó ese entrenador");
Comprobar(asig.ObtenerAsignacionesPorUsuario(99).Count == 0, "Usuario sin asignaciones: lista vacía");
Comprobar(asig.ObtenerAsignacionPorId(a2.Id) == a2 && asig.ObtenerAsignacionPorId(999) == null, "ObtenerAsignacionPorId");

Console.WriteLine("28. Contenido de asignaciones_rutinas.json");
string jsonAsig = File.ReadAllText(rutaAsig);
Comprobar(jsonAsig.Contains("\"IdUsuario\"") && jsonAsig.Contains("\"IdEntrenador\"") && jsonAsig.Contains("\"IdRutina\""),
    "Se guardan los identificadores de usuario, entrenador y rutina");
Comprobar(!jsonAsig.Contains("\"Estado\""), "El estado no se guarda; se calcula a partir de las fechas");
Comprobar(!File.Exists(Path.Combine(carpeta5, "usuarios.json")), "La asignación no crea ni modifica archivos de usuarios");

Console.WriteLine("29. Persistencia de asignaciones");
var asigRecargado = new AsignacionRutinaController(new AsignacionRutinaRepository(carpeta5),
    id => usuariosPrueba.GetValueOrDefault(id), entrenadores5, rutinas5);
var recuperadas = asigRecargado.ObtenerAsignaciones();
Comprobar(recuperadas.Count == asig.ObtenerAsignaciones().Count, $"Se recuperan todas las asignaciones ({recuperadas.Count})");
AsignacionRutina ra2 = asigRecargado.ObtenerAsignacionPorId(a2.Id)!;
Comprobar(ra2.IdUsuario == a2.IdUsuario && ra2.IdRutina == a2.IdRutina && ra2.FechaInicio == a2.FechaInicio
    && ra2.FechaFin == a2.FechaFin && ra2.FrecuenciaSemanal == a2.FrecuenciaSemanal
    && ra2.Indicaciones == a2.Indicaciones && ra2.FechaCreacion == a2.FechaCreacion, "Los datos recuperados coinciden");
DebeFallar(() => Asignar(asigRecargado), "ya tiene asignada", "Los duplicados se detectan también después de reiniciar");
int siguienteEsperado = recuperadas.Max(a => a.Id) + 1;
Comprobar(Asignar(asigRecargado, usuario: 2, rutina: 2, inicio: hoy.AddDays(200), fin: hoy.AddDays(210), frecuencia: 1).Id == siguienteEsperado,
    "La numeración continúa después de reiniciar");

Console.WriteLine("30. Reversión y respaldo de asignaciones");
int antesFallo = asigRecargado.ObtenerAsignaciones().Count;
File.SetAttributes(rutaAsig, FileAttributes.ReadOnly);
try
{
    Asignar(asigRecargado, usuario: 2, rutina: 2, inicio: hoy.AddDays(300), fin: hoy.AddDays(310), frecuencia: 1);
    Comprobar(false, "Se esperaba un error de escritura");
}
catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
{
    Comprobar(asigRecargado.ObtenerAsignaciones().Count == antesFallo, "Si falla el guardado, la asignación no queda en memoria");
}
finally
{
    File.SetAttributes(rutaAsig, FileAttributes.Normal);
}
Comprobar(Asignar(asigRecargado, usuario: 2, rutina: 2, inicio: hoy.AddDays(300), fin: hoy.AddDays(310), frecuencia: 1).Id == siguienteEsperado + 1,
    "Tras el error se puede repetir la asignación con el ID esperado");
File.WriteAllText(rutaAsig, "{ dañado");
var repoAsigRespaldo = new AsignacionRutinaRepository(carpeta5);
var asigRespaldo = new AsignacionRutinaController(repoAsigRespaldo, id => usuariosPrueba.GetValueOrDefault(id), entrenadores5, rutinas5);
Comprobar(repoAsigRespaldo.DatosRecuperadosDelRespaldo && asigRespaldo.ObtenerAsignaciones().Count == antesFallo,
    "Si el archivo está dañado se cargan las asignaciones del respaldo");
try
{
    Asignar(asigRespaldo, usuario: 2, rutina: 2, inicio: hoy.AddDays(400), fin: hoy.AddDays(410), frecuencia: 1);
    Comprobar(false, "Se esperaba bloqueo de guardado");
}
catch (InvalidOperationException)
{
    Comprobar(asigRespaldo.ObtenerAsignaciones().Count == antesFallo, "Con datos del respaldo se bloquea el guardado");
}

// ===================== PBI 1.3.2 =====================
string carpeta6 = Path.Combine(carpeta, "pbi-1-3-2");
static Rutina RutinaConsulta(int id, string nombre, ObjetivoRutina objetivo, EstadoRutina estado = EstadoRutina.Activa) =>
    new(id, nombre, objetivo, NivelDificultad.Principiante, $"Descripción de {nombre}", 45,
        new[] { DiaSemana.Lunes }, new List<EjercicioRutina> { EjModelo(1, DiaSemana.Lunes) },
        1, DateTime.Now, estado);

Console.WriteLine("31. Consulta sin rutinas (PBI 1.3.2)");
var consultaVacia = new RutinaController(new RutinaRepository(Path.Combine(carpeta6, "vacia")), entrenadores5);
Comprobar(!consultaVacia.HayRutinasRegistradas(), "Sin rutinas: HayRutinasRegistradas es false");
Comprobar(consultaVacia.BuscarRutinas().Count == 0 && consultaVacia.BuscarRutinas("fuerza").Count == 0,
    "Sin rutinas: la búsqueda devuelve una lista vacía");
string carpetaSoloEliminadas = Path.Combine(carpeta6, "solo-eliminadas");
new RutinaRepository(carpetaSoloEliminadas).GuardarRutinas(new List<Rutina>
{
    RutinaConsulta(1, "Retirada", ObjetivoRutina.PerdidaGrasa, EstadoRutina.Eliminada)
});
var soloEliminadas = new RutinaController(new RutinaRepository(carpetaSoloEliminadas), entrenadores5);
Comprobar(!soloEliminadas.HayRutinasRegistradas() && soloEliminadas.HayRutinasRegistradas(incluirEliminadas: true),
    "Las rutinas eliminadas no cuentan como registradas por defecto");

Console.WriteLine("32. Búsqueda por nombre, objetivo y orden");
string carpetaConsulta = Path.Combine(carpeta6, "datos");
new RutinaRepository(carpetaConsulta).GuardarRutinas(new List<Rutina>
{
    RutinaConsulta(1, "Fuerza total", ObjetivoRutina.DesarrolloFuerza),
    RutinaConsulta(2, "cardio intenso", ObjetivoRutina.MejoraResistencia),
    RutinaConsulta(3, "Fuerza retirada", ObjetivoRutina.DesarrolloFuerza, EstadoRutina.Eliminada),
    RutinaConsulta(4, "Abdomen", ObjetivoRutina.AcondicionamientoGeneral),
    RutinaConsulta(5, "Cardio suave", ObjetivoRutina.MejoraResistencia),
    new Rutina(6, "fuerza básica", ObjetivoRutina.DesarrolloFuerza, NivelDificultad.Intermedio, "Dos días", 60,
        new[] { DiaSemana.Lunes, DiaSemana.Jueves },
        new List<EjercicioRutina>
        {
            new(1, "Sentadilla", "Espalda recta", DiaSemana.Lunes, 2, 4, 8, 90, 40m, null),
            new(2, "Plancha", "Abdomen firme", DiaSemana.Lunes, 1, 3, 1, 30, null, "Mantener 45 s"),
            new(3, "Peso muerto", "Cadera atrás", DiaSemana.Jueves, 1, 5, 5, 120, 60m, null)
        }, 1, DateTime.Now, EstadoRutina.Activa)
});
string rutaConsulta = Path.Combine(carpetaConsulta, "rutinas.json");
string hashConsultaAntes = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(rutaConsulta)));
var consulta = new RutinaController(new RutinaRepository(carpetaConsulta), entrenadores5);
static int[] Ids(List<Rutina> lista) => lista.Select(r => r.Id).ToArray();

Comprobar(consulta.HayRutinasRegistradas(), "Con rutinas activas: HayRutinasRegistradas es true");
Comprobar(Ids(consulta.BuscarRutinas()).SequenceEqual(new[] { 4, 2, 5, 6, 1 }),
    "Sin filtros: solo activas, ordenadas por nombre sin distinguir mayúsculas");
Comprobar(Ids(consulta.BuscarRutinas("FUERZA")).SequenceEqual(new[] { 6, 1 }),
    "Búsqueda por nombre sin distinguir mayúsculas (excluye la eliminada)");
Comprobar(Ids(consulta.BuscarRutinas("  cardio  ")).SequenceEqual(new[] { 2, 5 }), "Ignora espacios al inicio y al final");
Comprobar(Ids(consulta.BuscarRutinas("dom")).SequenceEqual(new[] { 4 }), "Encuentra coincidencias parciales");
Comprobar(consulta.BuscarRutinas("").Count == 5 && consulta.BuscarRutinas("   ").Count == 5,
    "Texto vacío o en blanco no filtra");
Comprobar(Ids(consulta.BuscarRutinas(objetivo: ObjetivoRutina.MejoraResistencia)).SequenceEqual(new[] { 2, 5 }),
    "Filtro por objetivo");
Comprobar(Ids(consulta.BuscarRutinas("suave", ObjetivoRutina.MejoraResistencia)).SequenceEqual(new[] { 5 }),
    "Nombre y objetivo combinados");
Comprobar(consulta.BuscarRutinas("abdomen", ObjetivoRutina.PerdidaGrasa).Count == 0,
    "Combinación sin coincidencias: lista vacía");
Comprobar(consulta.BuscarRutinas("zzz").Count == 0 && consulta.HayRutinasRegistradas(),
    "Sin coincidencias se distingue de no tener rutinas");
Comprobar(Ids(consulta.BuscarRutinas("retirada", incluirEliminadas: true)).SequenceEqual(new[] { 3 }),
    "Las eliminadas aparecen solo si se piden");
Comprobar(Ids(consulta.BuscarRutinas(incluirEliminadas: true)).SequenceEqual(new[] { 4, 2, 5, 6, 3, 1 }),
    "Con eliminadas: todas, ordenadas por nombre");
Comprobar(consulta.BuscarRutinas(null).Count == 5, "Texto null no filtra");
Comprobar(consulta.BuscarRutinas("basica").Count == 0, "La búsqueda distingue acentos (\"basica\" no encuentra \"básica\")");
Comprobar(Ids(consulta.BuscarRutinas("BÁSICA")).SequenceEqual(new[] { 6 }), "Mayúsculas con acento coinciden");
Comprobar(consulta.BuscarRutinas(objetivo: ObjetivoRutina.PerdidaGrasa).Count == 0,
    "Objetivo sin rutinas activas: lista vacía");
DebeFallar(() => consulta.BuscarRutinas(objetivo: (ObjetivoRutina)99), "objetivo", "Objetivo inválido");
var copia = consulta.BuscarRutinas();
copia.Clear();
Comprobar(consulta.BuscarRutinas().Count == 5, "Modificar la lista devuelta no afecta al controlador");

Console.WriteLine("33. Detalle y ejercicios de una rutina");
Rutina detalle = consulta.ObtenerRutinaPorId(6)!;
Comprobar(detalle.Nombre == "fuerza básica" && detalle.Descripcion == "Dos días" &&
          detalle.Objetivo == ObjetivoRutina.DesarrolloFuerza, "Detalle: nombre, descripción y objetivo");
Comprobar(detalle.Ejercicios.Select(e => e.Nombre).SequenceEqual(new[] { "Plancha", "Sentadilla", "Peso muerto" }),
    "Ejercicios ordenados por día y orden de ejecución");
EjercicioRutina sentadilla = detalle.Ejercicios.First(e => e.Nombre == "Sentadilla");
Comprobar(sentadilla.Series == 4 && sentadilla.Repeticiones == 8 && sentadilla.DescansoSegundos == 90,
    "Series, repeticiones y descanso del ejercicio");
Comprobar(detalle.ObtenerEjerciciosDelDia(DiaSemana.Jueves).Select(e => e.Nombre).SequenceEqual(new[] { "Peso muerto" }) &&
          !detalle.ObtenerEjerciciosDelDia(DiaSemana.Martes).Any(), "Ejercicios de un día específico");
Comprobar(consulta.ObtenerRutinaPorId(3)?.Estado == EstadoRutina.Eliminada,
    "Una rutina eliminada sigue disponible por ID para el historial");
Comprobar(consulta.ObtenerRutinaPorId(999) == null, "Rutina inexistente: null");

Console.WriteLine("34. La consulta no modifica los datos");
string hashConsultaDespues = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(rutaConsulta)));
Comprobar(hashConsultaAntes == hashConsultaDespues && !File.Exists(rutaConsulta + ".bak"),
    "Consultar no reescribe rutinas.json");
var consultaReiniciada = new RutinaController(new RutinaRepository(carpetaConsulta), entrenadores5);
Comprobar(Ids(consultaReiniciada.BuscarRutinas("fuerza")).SequenceEqual(new[] { 6, 1 }),
    "Mismos resultados después de reiniciar");

// ===================== PBI 1.3.3 =====================
string carpeta7 = Path.Combine(carpeta, "pbi-1-3-3");
string rutaRutinas7 = Path.Combine(carpeta7, "rutinas.json");
var asignacionesPrueba = new AsignacionesFicticias();
var rutinas7 = new RutinaController(new RutinaRepository(carpeta7), entrenadores5);
rutinas7.ConfigurarAsignaciones(asignacionesPrueba);
static DatosEjercicio Conservar(EjercicioRutina e, int? series = null, int? reps = null, int? descanso = null,
    decimal? peso = null, string? indicaciones = null, DiaSemana? dia = null) =>
    new(e.Nombre, e.Descripcion, dia ?? e.Dia, e.Orden, series ?? e.Series, reps ?? e.Repeticiones,
        descanso ?? e.DescansoSegundos, peso ?? e.PesoRecomendadoKg, indicaciones ?? e.Indicaciones, e.Id);
static List<DatosEjercicio> ConservarTodos(Rutina r) => r.Ejercicios.Select(e => Conservar(e)).ToList();
static Rutina Modificar(RutinaController c, int idRutina, IReadOnlyList<DatosEjercicio> ejercicios, int? responsable = 4,
    string nombre = "Fuerza modificada", ObjetivoRutina? objetivo = ObjetivoRutina.AumentoMasaMuscular,
    NivelDificultad? dificultad = NivelDificultad.Intermedio, string descripcion = "Descripción modificada",
    int duracion = 50, IEnumerable<DiaSemana>? dias = null) =>
    c.ModificarRutina(idRutina, responsable, nombre, objetivo, dificultad, descripcion, duracion,
        dias ?? new[] { DiaSemana.Lunes, DiaSemana.Miercoles }, ejercicios);
static int[] IdsEjercicios(Rutina r) => r.Ejercicios.Select(e => e.Id).OrderBy(id => id).ToArray();

Console.WriteLine("35. Modelo y compatibilidad con JSON anteriores (PBI 1.3.3)");
Rutina m1 = Crear(rutinas7);
Comprobar(m1.SiguienteIdEjercicio == 4 && m1.FechaModificacion == null,
    "Rutina nueva: contador de ejercicios n + 1 y sin fecha de modificación");
string jsonM1 = File.ReadAllText(rutaRutinas7);
Comprobar(jsonM1.Contains("\"SiguienteIdEjercicio\": 4") && jsonM1.Contains("\"FechaModificacion\": null"),
    "rutinas.json guarda los campos nuevos");
string carpetaAntigua = Path.Combine(carpeta7, "json-anterior");
Directory.CreateDirectory(carpetaAntigua);
string jsonAntiguo = ReemplazarRegex(
    jsonM1, ",\\s*\"FechaModificacion\": null,\\s*\"SiguienteIdEjercicio\": \\d+", "");
File.WriteAllText(Path.Combine(carpetaAntigua, "rutinas.json"), jsonAntiguo);
var repoAntiguo = new RutinaRepository(carpetaAntigua);
Rutina? antigua = new RutinaController(repoAntiguo, entrenadores5).ObtenerRutinaPorId(1);
Comprobar(!jsonAntiguo.Contains("SiguienteIdEjercicio") && !repoAntiguo.DatosRecuperadosDelRespaldo &&
          antigua?.FechaModificacion == null && antigua?.SiguienteIdEjercicio == 4,
    "Un JSON sin los campos nuevos se lee: fecha null y contador = ID más alto + 1");
string rutaRutinasReal = Path.Combine(rutaReal, "rutinas.json");
if (File.Exists(rutaRutinasReal))
{
    string hashRealAntes = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(rutaRutinasReal)));
    string carpetaCopiaReal = Path.Combine(carpeta7, "copia-real");
    Directory.CreateDirectory(carpetaCopiaReal);
    File.Copy(rutaRutinasReal, Path.Combine(carpetaCopiaReal, "rutinas.json"));
    var repoCopiaReal = new RutinaRepository(carpetaCopiaReal);
    List<Rutina> copiaReal = new RutinaController(repoCopiaReal, entrenadores5).ObtenerRutinas();
    string hashRealDespues = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(rutaRutinasReal)));
    Comprobar(copiaReal.Count > 0 && !repoCopiaReal.DatosRecuperadosDelRespaldo &&
              copiaReal.All(r => r.SiguienteIdEjercicio == r.Ejercicios.Max(e => e.Id) + 1) &&
              hashRealAntes == hashRealDespues,
        $"Una copia temporal del rutinas.json real se lee sin cambios ({copiaReal.Count} rutinas); el original no se modifica");
}
List<EjercicioRutina> unEjercicio = new() { EjModelo(1, DiaSemana.Lunes) };
DebeFallar(() => new Rutina(1, "R", ObjetivoRutina.PerdidaGrasa, NivelDificultad.Principiante, "D", 30,
    new[] { DiaSemana.Lunes }, unEjercicio, 1, DateTime.Now, EstadoRutina.Activa, null, -1),
    "negativo", "Contador de ejercicios negativo");
DebeFallar(() => new Rutina(1, "R", ObjetivoRutina.PerdidaGrasa, NivelDificultad.Principiante, "D", 30,
    new[] { DiaSemana.Lunes }, unEjercicio, 1, DateTime.Now, EstadoRutina.Activa, null, 1),
    "mayor", "Contador igual al ID de un ejercicio existente");
DebeFallar(() => new Rutina(1, "R", ObjetivoRutina.PerdidaGrasa, NivelDificultad.Principiante, "D", 30,
    new[] { DiaSemana.Lunes }, unEjercicio, 1, DateTime.Now, EstadoRutina.Activa, DateTime.Now.AddDays(-1), 2),
    "anterior a la fecha de creación", "Fecha de modificación anterior a la creación");
string carpetaIncoherente = Path.Combine(carpeta7, "contador-incoherente");
var repoIncoherente = new RutinaRepository(carpetaIncoherente);
repoIncoherente.GuardarRutinas(new List<Rutina> { m1 });
repoIncoherente.GuardarRutinas(new List<Rutina> { m1 });
string rutaIncoherente = Path.Combine(carpetaIncoherente, "rutinas.json");
File.WriteAllText(rutaIncoherente, File.ReadAllText(rutaIncoherente).Replace("\"SiguienteIdEjercicio\": 4", "\"SiguienteIdEjercicio\": 2"));
var repoIncoherenteCarga = new RutinaRepository(carpetaIncoherente);
var rutinasIncoherentes = new RutinaController(repoIncoherenteCarga, entrenadores5);
Comprobar(repoIncoherenteCarga.DatosRecuperadosDelRespaldo && rutinasIncoherentes.ObtenerRutinaPorId(1)?.SiguienteIdEjercicio == 4,
    "Un contador incoherente en el archivo se trata como dañado y se recupera el respaldo");

Console.WriteLine("36. Modificación válida");
DateTime antesModificar = DateTime.Now;
Rutina m2 = Modificar(rutinas7, m1.Id, ConservarTodos(m1));
Comprobar(m2.Id == m1.Id && m2.IdEntrenadorCreador == 1 && m2.FechaCreacion == m1.FechaCreacion && m2.Estado == EstadoRutina.Activa,
    "Se conservan ID, entrenador creador (no el responsable), fecha de creación y estado");
Comprobar(m2.Nombre == "Fuerza modificada" && m2.Objetivo == ObjetivoRutina.AumentoMasaMuscular &&
          m2.Dificultad == NivelDificultad.Intermedio && m2.Descripcion == "Descripción modificada" && m2.DuracionMinutos == 50,
    "Se modifican nombre, objetivo, dificultad, descripción y duración");
Comprobar(m2.FechaModificacion >= antesModificar && m2.FechaModificacion <= DateTime.Now, "Se registra la fecha de modificación");
Comprobar(rutinas7.ObtenerRutinaPorId(m1.Id) == m2 && rutinas7.ObtenerRutinas().Count == 1,
    "La rutina modificada reemplaza a la anterior sin duplicarla");
Comprobar(IdsEjercicios(m2).SequenceEqual(new[] { 1, 2, 3 }) && m2.SiguienteIdEjercicio == 4,
    "Conservar los ejercicios mantiene sus ID y el contador");
Rutina m3 = Modificar(rutinas7, m1.Id, ConservarTodos(m2));
Comprobar(m3.FechaModificacion >= m2.FechaModificacion && rutinas7.ObtenerRutinaPorId(m1.Id) == m3,
    "Se permite guardar sin cambios y se actualiza la fecha de modificación");

Console.WriteLine("37. Agregar, modificar y quitar ejercicios");
EjercicioRutina sentadilla1 = m3.Ejercicios.First(e => e.Id == 1);
EjercicioRutina plancha3 = m3.Ejercicios.First(e => e.Id == 3);
Rutina m4 = Modificar(rutinas7, m1.Id, new List<DatosEjercicio>
{
    Conservar(sentadilla1, series: 5, reps: 6, descanso: 120, peso: 70m, indicaciones: "Bajar lento"),
    Conservar(plancha3, dia: DiaSemana.Viernes),
    Ej(DiaSemana.Lunes, 2, nombre: "Zancadas", descripcion: "Paso largo", series: 3, reps: 12, descanso: 60)
}, dias: new[] { DiaSemana.Lunes, DiaSemana.Viernes });
EjercicioRutina sentadillaMod = m4.Ejercicios.First(e => e.Id == 1);
Comprobar(sentadillaMod.Series == 5 && sentadillaMod.Repeticiones == 6 && sentadillaMod.DescansoSegundos == 120 &&
          sentadillaMod.PesoRecomendadoKg == 70m && sentadillaMod.Indicaciones == "Bajar lento",
    "Se actualizan series, repeticiones, descanso, peso e indicaciones conservando el ID");
Comprobar(m4.Ejercicios.First(e => e.Nombre == "Zancadas").Id == 4 && m4.SiguienteIdEjercicio == 5,
    "Un ejercicio nuevo recibe el siguiente ID (4) y el contador avanza");
Comprobar(IdsEjercicios(m4).SequenceEqual(new[] { 1, 3, 4 }), "El ejercicio no enviado (ID 2) se elimina");
Comprobar(m4.Ejercicios.First(e => e.Id == 3).Dia == DiaSemana.Viernes &&
          m4.DiasEntrenamiento.SequenceEqual(new[] { DiaSemana.Lunes, DiaSemana.Viernes }),
    "Se cambian los días de entrenamiento y el día de un ejercicio");

Console.WriteLine("38. Los ID de ejercicios eliminados no se reutilizan");
Rutina m5 = Modificar(rutinas7, m1.Id, new List<DatosEjercicio>
{
    Conservar(m4.Ejercicios.First(e => e.Id == 1)),
    Conservar(m4.Ejercicios.First(e => e.Id == 3)),
    Ej(DiaSemana.Lunes, 2, nombre: "Remo", descripcion: "Espalda recta")
}, dias: new[] { DiaSemana.Lunes, DiaSemana.Viernes });
Comprobar(m5.Ejercicios.First(e => e.Nombre == "Remo").Id == 5 && !m5.Ejercicios.Any(e => e.Id == 4) && m5.SiguienteIdEjercicio == 6,
    "Al quitar el ID más alto (4) y agregar otro, el nuevo recibe el 5");
var rutinas7Reiniciada = new RutinaController(new RutinaRepository(carpeta7), entrenadores5);
Rutina m5Recargada = rutinas7Reiniciada.ObtenerRutinaPorId(m1.Id)!;
Rutina m6 = Modificar(rutinas7Reiniciada, m1.Id, new List<DatosEjercicio>
{
    Conservar(m5Recargada.Ejercicios.First(e => e.Id == 1)),
    Conservar(m5Recargada.Ejercicios.First(e => e.Id == 3)),
    Ej(DiaSemana.Lunes, 2, nombre: "Puente", descripcion: "Glúteo activo")
}, dias: new[] { DiaSemana.Lunes, DiaSemana.Viernes });
Comprobar(m5Recargada.SiguienteIdEjercicio == 6 && m6.Ejercicios.First(e => e.Nombre == "Puente").Id == 6,
    "Después de reiniciar, el contador se recupera y el nuevo ejercicio recibe el 6 (no el 5)");
List<DatosEjercicio> ConIdAjeno(int id) => new()
{
    Conservar(m6.Ejercicios.First(e => e.Id == 1)),
    Conservar(m6.Ejercicios.First(e => e.Id == 3)) with { Id = id }
};
FallaEjercicio(() => Modificar(rutinas7Reiniciada, m1.Id, ConIdAjeno(5), dias: new[] { DiaSemana.Lunes, DiaSemana.Viernes }),
    1, "no pertenece a esta rutina", "Un ID eliminado (5) no puede volver a usarse");
FallaEjercicio(() => Modificar(rutinas7Reiniciada, m1.Id, ConIdAjeno(99), dias: new[] { DiaSemana.Lunes, DiaSemana.Viernes }),
    1, "no pertenece a esta rutina", "Un ID que nunca existió (99) se rechaza");
FallaEjercicio(() => Modificar(rutinas7Reiniciada, m1.Id, ConIdAjeno(1), dias: new[] { DiaSemana.Lunes, DiaSemana.Viernes }),
    1, "está repetido", "Un ID repetido se rechaza");
FallaEjercicio(() => Crear(rutinas7Reiniciada, ejercicios: new List<DatosEjercicio>
    {
        Ej(DiaSemana.Lunes, 1),
        Ej(DiaSemana.Miercoles, 1) with { Id = 7 }
    }),
    1, "no puede tener un identificador", "Al crear, un ejercicio con ID se rechaza");
Comprobar(rutinas7Reiniciada.ObtenerRutinas().Count == 1, "Las creaciones rechazadas no agregan rutinas");
File.WriteAllText(rutaRutinas7, "[ dañado");
var repoRespaldo7 = new RutinaRepository(carpeta7);
var rutinasRespaldo7 = new RutinaController(repoRespaldo7, entrenadores5);
Rutina enRespaldo = rutinasRespaldo7.ObtenerRutinaPorId(m1.Id)!;
Comprobar(repoRespaldo7.DatosRecuperadosDelRespaldo && enRespaldo.SiguienteIdEjercicio == 6 && enRespaldo.Ejercicios.Any(e => e.Id == 5),
    "El respaldo contiene una versión anterior: contador 6 y todavía el ejercicio 5");
try
{
    Modificar(rutinasRespaldo7, m1.Id, new List<DatosEjercicio>
    {
        Conservar(enRespaldo.Ejercicios.First(e => e.Id == 1)),
        Conservar(enRespaldo.Ejercicios.First(e => e.Id == 3)),
        Ej(DiaSemana.Lunes, 2, nombre: "Nuevo", descripcion: "Reutilizaría el 6")
    }, dias: new[] { DiaSemana.Lunes, DiaSemana.Viernes });
    Comprobar(false, "Se esperaba bloqueo de guardado con datos del respaldo");
}
catch (InvalidOperationException)
{
    Comprobar(rutinasRespaldo7.ObtenerRutinaPorId(m1.Id) == enRespaldo,
        "Con datos del respaldo la modificación se bloquea: no se puede reutilizar el ID 6 ya usado");
}
// Se restaura el archivo principal con la versión más reciente para continuar.
new RutinaRepository(Path.Combine(carpeta7, "restaurar")).GuardarRutinas(rutinas7Reiniciada.ObtenerRutinas());
File.Copy(Path.Combine(carpeta7, "restaurar", "rutinas.json"), rutaRutinas7, overwrite: true);

Console.WriteLine("39. Validaciones de la modificación");
var rutinas7b = new RutinaController(new RutinaRepository(carpeta7), entrenadores5);
rutinas7b.ConfigurarAsignaciones(asignacionesPrueba);
Rutina base7 = rutinas7b.ObtenerRutinaPorId(m1.Id)!;
List<DatosEjercicio> ejerciciosBase7 = ConservarTodos(base7);
DiaSemana[] diasBase7 = { DiaSemana.Lunes, DiaSemana.Viernes };
string jsonAntesValidar = File.ReadAllText(rutaRutinas7);
DebeFallar(() => Modificar(rutinas7b, 999, ejerciciosBase7, dias: diasBase7), "no existe", "Rutina inexistente");
string carpetaEliminada = Path.Combine(carpeta7, "eliminada");
new RutinaRepository(carpetaEliminada).GuardarRutinas(new List<Rutina> { RutinaModelo(1, "Retirada", EstadoRutina.Eliminada, DiaSemana.Lunes) });
var rutinasEliminadas = new RutinaController(new RutinaRepository(carpetaEliminada), entrenadores5);
DebeFallar(() => Modificar(rutinasEliminadas, 1, ConservarTodos(rutinasEliminadas.ObtenerRutinaPorId(1)!), dias: new[] { DiaSemana.Lunes }),
    "rutina eliminada", "Rutina eliminada");
DebeFallar(() => Modificar(rutinas7b, base7.Id, ejerciciosBase7, responsable: null, dias: diasBase7), "entrenador responsable", "Sin entrenador responsable");
DebeFallar(() => Modificar(rutinas7b, base7.Id, ejerciciosBase7, responsable: 99, dias: diasBase7), "responsable seleccionado no existe", "Responsable inexistente");
DebeFallar(() => Modificar(rutinas7b, base7.Id, ejerciciosBase7, responsable: 2, dias: diasBase7), "Solo un entrenador personal puede modificar", "Responsable de clases grupales");
DebeFallar(() => Modificar(rutinas7b, base7.Id, ejerciciosBase7, responsable: 3, dias: diasBase7), "responsable no tiene la cuenta activa", "Responsable inactivo");
DebeFallar(() => Modificar(rutinas7b, base7.Id, ejerciciosBase7, nombre: " ", dias: diasBase7), "nombre de la rutina", "Nombre vacío");
DebeFallar(() => Modificar(rutinas7b, base7.Id, ejerciciosBase7, nombre: new string('x', 101), dias: diasBase7), "100 caracteres", "Nombre demasiado largo");
DebeFallar(() => Modificar(rutinas7b, base7.Id, ejerciciosBase7, objetivo: null, dias: diasBase7), "objetivo", "Sin objetivo");
DebeFallar(() => Modificar(rutinas7b, base7.Id, ejerciciosBase7, descripcion: "", dias: diasBase7), "descripción", "Descripción vacía");
DebeFallar(() => Modificar(rutinas7b, base7.Id, ejerciciosBase7, duracion: 0, dias: diasBase7), "duración", "Duración cero");
DebeFallar(() => Modificar(rutinas7b, base7.Id, ejerciciosBase7, dias: Array.Empty<DiaSemana>()), "al menos un día", "Sin días");
DebeFallar(() => Modificar(rutinas7b, base7.Id, ejerciciosBase7, dias: new[] { DiaSemana.Lunes, DiaSemana.Viernes, DiaSemana.Domingo }),
    "domingo no tiene ejercicios", "Día sin ejercicios");
DebeFallar(() => Modificar(rutinas7b, base7.Id, new List<DatosEjercicio>(), dias: diasBase7), "al menos un ejercicio", "Sin ejercicios");
List<DatosEjercicio> conSerieCero = ConservarTodos(base7);
conSerieCero[2] = conSerieCero[2] with { Series = 0 };
FallaEjercicio(() => Modificar(rutinas7b, base7.Id, conSerieCero, dias: diasBase7), 2, "series", "Ejercicio inválido indica su posición");
List<DatosEjercicio> conOrdenRepetido = ConservarTodos(base7);
conOrdenRepetido.Add(Ej(DiaSemana.Viernes, 1, nombre: "Otro", descripcion: "Mismo orden"));
FallaEjercicio(() => Modificar(rutinas7b, base7.Id, conOrdenRepetido, dias: diasBase7), 3, "orden 1", "Orden repetido en un mismo día");
Comprobar(rutinas7b.ObtenerRutinaPorId(base7.Id) == base7 && File.ReadAllText(rutaRutinas7) == jsonAntesValidar,
    "Las modificaciones rechazadas no cambian la memoria ni el JSON");

Console.WriteLine("40. Advertencias por asignaciones");
Comprobar(rutinas7b.ObtenerAdvertenciaModificacion(base7.Id) == null, "Sin asignaciones (verificado): no hay advertencia");
DebeFallar(() => rutinas7b.ObtenerAdvertenciaModificacion(999), "no existe", "Advertencia de una rutina inexistente");
try
{
    rutinas7Reiniciada.ObtenerAdvertenciaModificacion(base7.Id);
    Comprobar(false, "Se esperaba un error sin la consulta de asignaciones configurada");
}
catch (InvalidOperationException ex)
{
    Comprobar(ex.Message.Contains("no está configurada"), "Sin configurar las asignaciones no se interpreta como ausencia de asignaciones");
}
asignacionesPrueba.Asignaciones.Add(new AsignacionRutina(1, 1, 1, base7.Id, hoy.AddDays(-40), hoy.AddDays(-10), 5, null, DateTime.Now.AddDays(-41)));
string? soloFinalizada = rutinas7b.ObtenerAdvertenciaModificacion(base7.Id);
Comprobar(soloFinalizada != null && soloFinalizada.Contains("1 asignación finalizada") && soloFinalizada.Contains("historial") &&
          !soloFinalizada.Contains("activa") && !soloFinalizada.Contains("frecuencia"),
    $"Solo asignaciones finalizadas: advierte sobre el historial -> \"{soloFinalizada}\"");
asignacionesPrueba.Asignaciones.Add(new AsignacionRutina(2, 1, 1, base7.Id, hoy.AddDays(-2), hoy.AddDays(20), 3, null, DateTime.Now.AddDays(-3)));
asignacionesPrueba.Asignaciones.Add(new AsignacionRutina(3, 2, 4, base7.Id, hoy.AddDays(5), hoy.AddDays(30), 2, null, DateTime.Now));
string? conVigentes = rutinas7b.ObtenerAdvertenciaModificacion(base7.Id);
Comprobar(conVigentes != null && conVigentes.Contains("2 asignaciones activas o programadas") && conVigentes.Contains("1 asignación finalizada"),
    $"Activas, programadas y finalizadas -> \"{conVigentes?.Replace("\n", " | ")}\"");
Comprobar(conVigentes!.Contains("1 asignación vigente tiene una frecuencia semanal distinta de 2 días"),
    "Sin días nuevos compara los días actuales (2) y no cuenta la finalizada");
string? conDiasNuevos = rutinas7b.ObtenerAdvertenciaModificacion(base7.Id,
    new[] { DiaSemana.Lunes, DiaSemana.Miercoles, DiaSemana.Viernes });
Comprobar(conDiasNuevos != null && conDiasNuevos.Contains("1 asignación vigente tiene una frecuencia semanal distinta de 3 días"),
    "Con los nuevos días (3) solo difiere la programada (frecuencia 2); la activa (frecuencia 3) ya coincide");
string? conDiasRepetidos = rutinas7b.ObtenerAdvertenciaModificacion(base7.Id,
    new[] { DiaSemana.Lunes, DiaSemana.Lunes, DiaSemana.Viernes });
Comprobar(conDiasRepetidos != null && conDiasRepetidos.Contains("distinta de 2 días"), "Los días repetidos se cuentan una sola vez");
Rutina conAsignaciones = Modificar(rutinas7b, base7.Id, ConservarTodos(base7), nombre: "Fuerza con asignaciones", dias: diasBase7);
AsignacionRutina vigente = asignacionesPrueba.Asignaciones[1];
Comprobar(conAsignaciones.Nombre == "Fuerza con asignaciones" && vigente.FechaInicio == hoy.AddDays(-2) &&
          vigente.FrecuenciaSemanal == 3 && vigente.IdRutina == base7.Id,
    "La modificación se permite con asignaciones y estas conservan sus datos");
var deRutina2 = asigRecargado.ObtenerAsignacionesPorRutina(2);
Comprobar(deRutina2.Count == asigRecargado.ObtenerAsignaciones().Count(a => a.IdRutina == 2) && deRutina2.All(a => a.IdRutina == 2) &&
          deRutina2.Select(a => a.FechaInicio).SequenceEqual(deRutina2.Select(a => a.FechaInicio).OrderByDescending(f => f)),
    $"AsignacionRutinaController.ObtenerAsignacionesPorRutina ({deRutina2.Count}), ordenadas por fecha");
rutinas5.ConfigurarAsignaciones(asigRecargado);
string? advertenciaReal = rutinas5.ObtenerAdvertenciaModificacion(1);
Comprobar(advertenciaReal != null && advertenciaReal.Contains("activas o programadas"),
    "Conectado al controlador de asignaciones, advierte sobre las asignaciones reales de la prueba");

Console.WriteLine("41. Persistencia y errores de guardado");
var rutinas7c = new RutinaController(new RutinaRepository(carpeta7), entrenadores5);
Rutina persistida = rutinas7c.ObtenerRutinaPorId(base7.Id)!;
Comprobar(persistida.Nombre == "Fuerza con asignaciones" && persistida.FechaModificacion == conAsignaciones.FechaModificacion &&
          persistida.SiguienteIdEjercicio == conAsignaciones.SiguienteIdEjercicio &&
          IdsEjercicios(persistida).SequenceEqual(IdsEjercicios(conAsignaciones)) && persistida.FechaCreacion == m1.FechaCreacion,
    "Después de reiniciar se recuperan los cambios, la fecha de modificación, el contador y los ID");
string jsonAntesFallo = File.ReadAllText(rutaRutinas7);
File.SetAttributes(rutaRutinas7, FileAttributes.ReadOnly);
try
{
    Modificar(rutinas7c, base7.Id, ConservarTodos(persistida), nombre: "No se guarda", dias: diasBase7);
    Comprobar(false, "Se esperaba un error de escritura");
}
catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
{
    Comprobar(rutinas7c.ObtenerRutinaPorId(base7.Id) == persistida && File.ReadAllText(rutaRutinas7) == jsonAntesFallo,
        "Si falla el guardado, la rutina en memoria y el JSON no cambian");
}
finally
{
    File.SetAttributes(rutaRutinas7, FileAttributes.Normal);
}
Rutina reintento = Modificar(rutinas7c, base7.Id, ConservarTodos(persistida), nombre: "Guardada al reintentar", dias: diasBase7);
Comprobar(reintento.Nombre == "Guardada al reintentar" &&
          new RutinaController(new RutinaRepository(carpeta7), entrenadores5).ObtenerRutinaPorId(base7.Id)!.Nombre == "Guardada al reintentar",
    "Después del error se puede reintentar y el cambio persiste");

// ===================== PBI 1.3.4 =====================
string carpeta8 = Path.Combine(carpeta, "pbi-1-3-4");
string rutaRutinas8 = Path.Combine(carpeta8, "rutinas.json");
string rutaAsignaciones8 = Path.Combine(carpeta8, "asignaciones_rutinas.json");
static string Huella(string ruta) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(ruta)));
var rutinas8 = new RutinaController(new RutinaRepository(carpeta8), entrenadores5);
Rutina rt1Original = Crear(rutinas8, nombre: "Sin asignaciones");
Rutina rt1 = Modificar(rutinas8, rt1Original.Id, ConservarTodos(rt1Original), nombre: "Sin asignaciones");
Rutina rt2 = Crear(rutinas8, nombre: "Solo finalizadas");
Rutina rt3 = Crear(rutinas8, nombre: "Con activa");
Rutina rt4 = Crear(rutinas8, nombre: "Con programada");
Rutina rt5 = Crear(rutinas8, nombre: "Termina hoy");
Rutina rt6 = Crear(rutinas8, nombre: "Para validar");
Rutina rt7 = Crear(rutinas8, nombre: "Error de guardado");
Rutina rt8 = Crear(rutinas8, nombre: "Respaldo");
new AsignacionRutinaRepository(carpeta8).GuardarAsignaciones(new List<AsignacionRutina>
{
    new(1, 1, 1, rt2.Id, hoy.AddDays(-60), hoy.AddDays(-30), 2, null, DateTime.Now.AddDays(-61)),
    new(2, 2, 1, rt2.Id, hoy.AddDays(-20), hoy.AddDays(-1), 2, null, DateTime.Now.AddDays(-21)),
    new(3, 1, 1, rt3.Id, hoy.AddDays(-5), hoy.AddDays(10), 2, null, DateTime.Now.AddDays(-6)),
    new(4, 2, 1, rt3.Id, hoy.AddDays(-90), hoy.AddDays(-60), 2, null, DateTime.Now.AddDays(-91)),
    new(5, 1, 1, rt4.Id, hoy.AddDays(3), hoy.AddDays(20), 2, null, DateTime.Now),
    new(6, 2, 4, rt5.Id, hoy.AddDays(-7), hoy, 2, null, DateTime.Now.AddDays(-8))
});
var asig8 = new AsignacionRutinaController(new AsignacionRutinaRepository(carpeta8),
    id => usuariosPrueba.GetValueOrDefault(id), entrenadores5, rutinas8);
rutinas8.ConfigurarAsignaciones(asig8);

Console.WriteLine("42. Modelo y compatibilidad (PBI 1.3.4)");
string json8 = File.ReadAllText(rutaRutinas8);
Comprobar(rt1.FechaEliminacion == null && json8.Contains("\"FechaEliminacion\": null"),
    "Rutina activa: FechaEliminacion es null y se guarda en el JSON");
string carpetaSinFechaEliminacion = Path.Combine(carpeta8, "json-anterior");
Directory.CreateDirectory(carpetaSinFechaEliminacion);
string jsonSinFechaEliminacion = ReemplazarRegex(json8, ",\\s*\"FechaEliminacion\": null", "");
File.WriteAllText(Path.Combine(carpetaSinFechaEliminacion, "rutinas.json"), jsonSinFechaEliminacion);
var repoSinFechaEliminacion = new RutinaRepository(carpetaSinFechaEliminacion);
List<Rutina> sinFechaEliminacion = new RutinaController(repoSinFechaEliminacion, entrenadores5).ObtenerRutinas();
Comprobar(!jsonSinFechaEliminacion.Contains("FechaEliminacion") && !repoSinFechaEliminacion.DatosRecuperadosDelRespaldo &&
          sinFechaEliminacion.Count == 8 && sinFechaEliminacion.All(r => r.FechaEliminacion == null),
    "Un JSON anterior sin FechaEliminacion se lee correctamente");
DateTime creacionModelo = DateTime.Now.AddDays(-10);
Rutina NuevaConFechas(EstadoRutina estado, DateTime? modificacion, DateTime? eliminacion) =>
    new(1, "R", ObjetivoRutina.PerdidaGrasa, NivelDificultad.Principiante, "D", 30, new[] { DiaSemana.Lunes },
        new List<EjercicioRutina> { EjModelo(1, DiaSemana.Lunes) }, 1, creacionModelo, estado, modificacion, 0, eliminacion);
DebeFallar(() => NuevaConFechas(EstadoRutina.Activa, null, DateTime.Now), "Solo una rutina eliminada",
    "FechaEliminacion en una rutina activa");
DebeFallar(() => NuevaConFechas(EstadoRutina.Eliminada, null, creacionModelo.AddDays(-1)), "anterior a la fecha de creación",
    "FechaEliminacion anterior a la creación");
DebeFallar(() => NuevaConFechas(EstadoRutina.Eliminada, creacionModelo.AddDays(5), creacionModelo.AddDays(4)), "de modificación",
    "FechaEliminacion anterior a la modificación");
Comprobar(NuevaConFechas(EstadoRutina.Eliminada, null, null).FechaEliminacion == null &&
          NuevaConFechas(EstadoRutina.Eliminada, creacionModelo.AddDays(5), creacionModelo.AddDays(5)).Estado == EstadoRutina.Eliminada,
    "Se aceptan rutinas eliminadas sin fecha (datos anteriores) y con fecha válida");

Console.WriteLine("43. Evaluación previa (EvaluarEliminacion)");
string huellaRutinasAntes = Huella(rutaRutinas8);
string huellaAsignacionesAntes = Huella(rutaAsignaciones8);
EvaluacionEliminacion evSin = rutinas8.EvaluarEliminacion(rt1.Id);
Comprobar(evSin.SePuedeEliminar && evSin.AsignacionesVigentes == 0 && evSin.AsignacionesFinalizadas == 0 &&
          evSin.Mensaje.Contains("dejará de estar disponible") && !evSin.Mensaje.Contains("historial"),
    $"Sin asignaciones: se permite -> \"{evSin.Mensaje}\"");
EvaluacionEliminacion evFinalizadas = rutinas8.EvaluarEliminacion(rt2.Id);
Comprobar(evFinalizadas.SePuedeEliminar && evFinalizadas.AsignacionesFinalizadas == 2 &&
          evFinalizadas.Mensaje.Contains("Sus 2 asignaciones finalizadas conservarán el historial"),
    $"Solo finalizadas: se permite y conserva el historial -> \"{evFinalizadas.Mensaje}\"");
EvaluacionEliminacion evActiva = rutinas8.EvaluarEliminacion(rt3.Id);
Comprobar(!evActiva.SePuedeEliminar && evActiva.AsignacionesVigentes == 1 && evActiva.AsignacionesFinalizadas == 1 &&
          evActiva.Mensaje.Contains("1 asignación activa o programada") && evActiva.Mensaje.Contains($"{hoy.AddDays(10):dd/MM/yyyy}"),
    $"Asignación activa: se bloquea -> \"{evActiva.Mensaje}\"");
EvaluacionEliminacion evProgramada = rutinas8.EvaluarEliminacion(rt4.Id);
Comprobar(!evProgramada.SePuedeEliminar && evProgramada.AsignacionesVigentes == 1 &&
          evProgramada.Mensaje.Contains($"{hoy.AddDays(20):dd/MM/yyyy}"),
    "Asignación programada: se bloquea e indica su fecha de finalización");
EvaluacionEliminacion evHoy = rutinas8.EvaluarEliminacion(rt5.Id);
Comprobar(asig8.ObtenerAsignacionPorId(6)!.Estado == EstadoAsignacion.Activa && !evHoy.SePuedeEliminar &&
          evHoy.Mensaje.Contains($"{hoy:dd/MM/yyyy}"),
    "Una asignación que finaliza hoy sigue activa y bloquea la eliminación");
DebeFallar(() => rutinas8.EvaluarEliminacion(999), "no existe", "Evaluar una rutina inexistente");
Comprobar(Huella(rutaRutinas8) == huellaRutinasAntes && Huella(rutaAsignaciones8) == huellaAsignacionesAntes &&
          rutinas8.ObtenerRutinaPorId(rt1.Id) == rt1 && rutinas8.ObtenerRutinasDisponibles().Count == 8,
    "Evaluar no modifica la memoria ni los archivos");
void DebeBloquearVerificacion(Action accion, string fragmento, string descripcion)
{
    try
    {
        accion();
        Comprobar(false, $"{descripcion} (no lanzó excepción)");
    }
    catch (InvalidOperationException ex)
    {
        Comprobar(ex.Message.Contains(fragmento), $"{descripcion} -> \"{ex.Message}\"");
    }
}
var rutinasSinConfigurar = new RutinaController(new RutinaRepository(carpeta8), entrenadores5);
var rutinasConError = new RutinaController(new RutinaRepository(carpeta8), entrenadores5);
rutinasConError.ConfigurarAsignaciones(new AsignacionesConError());
var rutinasSinResultado = new RutinaController(new RutinaRepository(carpeta8), entrenadores5);
rutinasSinResultado.ConfigurarAsignaciones(new AsignacionesSinResultado());
DebeBloquearVerificacion(() => rutinasSinConfigurar.EvaluarEliminacion(rt1.Id), "no está configurada",
    "Evaluar sin la consulta de asignaciones configurada");
DebeBloquearVerificacion(() => rutinasConError.EvaluarEliminacion(rt1.Id), "no está disponible",
    "Evaluar cuando la consulta de asignaciones falla");
DebeBloquearVerificacion(() => rutinasSinResultado.EvaluarEliminacion(rt1.Id), "no devolvió resultados",
    "Evaluar cuando la consulta no devuelve una lista");

Console.WriteLine("44. Eliminación lógica válida");
DateTime antesEliminar = DateTime.Now;
Rutina rt1Eliminada = rutinas8.EliminarRutina(rt1.Id, 4);
Comprobar(rt1Eliminada.Estado == EstadoRutina.Eliminada && rt1Eliminada.FechaEliminacion >= antesEliminar &&
          rt1Eliminada.FechaEliminacion <= DateTime.Now, "Estado Eliminada y fecha de eliminación registrada");
Comprobar(rt1Eliminada.Id == rt1.Id && rt1Eliminada.IdEntrenadorCreador == 1 && rt1Eliminada.FechaCreacion == rt1.FechaCreacion &&
          rt1Eliminada.Nombre == rt1.Nombre && rt1Eliminada.Objetivo == rt1.Objetivo && rt1Eliminada.Dificultad == rt1.Dificultad &&
          rt1Eliminada.Descripcion == rt1.Descripcion && rt1Eliminada.DuracionMinutos == rt1.DuracionMinutos &&
          rt1Eliminada.DiasEntrenamiento.SequenceEqual(rt1.DiasEntrenamiento),
    "Se conservan ID, creador (no el responsable), fecha de creación y datos generales");
Comprobar(rt1.FechaModificacion != null && rt1Eliminada.FechaModificacion == rt1.FechaModificacion &&
          rt1Eliminada.SiguienteIdEjercicio == rt1.SiguienteIdEjercicio,
    "Se conservan FechaModificacion (no se actualiza) y SiguienteIdEjercicio");
var DescribirEjercicios = (Rutina r) => r.Ejercicios.Select(e =>
    (e.Id, e.Nombre, e.Descripcion, e.Dia, e.Orden, e.Series, e.Repeticiones, e.DescansoSegundos, e.PesoRecomendadoKg, e.Indicaciones));
Comprobar(DescribirEjercicios(rt1Eliminada).SequenceEqual(DescribirEjercicios(rt1)), "Se conservan todos los ejercicios con sus datos e ID");
Rutina? rt1EnArchivo = new RutinaRepository(carpeta8).CargarRutinas().FirstOrDefault(r => r.Id == rt1.Id);
Comprobar(rt1EnArchivo != null && rt1EnArchivo.Estado == EstadoRutina.Eliminada && rt1EnArchivo.Ejercicios.Count == rt1.Ejercicios.Count &&
          new RutinaRepository(carpeta8).CargarRutinas().Count == 8,
    "La rutina y sus ejercicios siguen en el JSON (no hay borrado físico)");
List<AsignacionRutina> finalizadasAntes = asig8.ObtenerAsignacionesPorRutina(rt2.Id);
Rutina rt2Eliminada = rutinas8.EliminarRutina(rt2.Id, 1);
List<AsignacionRutina> finalizadasDespues = asig8.ObtenerAsignacionesPorRutina(rt2.Id);
Comprobar(rt2Eliminada.Estado == EstadoRutina.Eliminada && finalizadasDespues.Count == 2 &&
          finalizadasDespues.Select(a => (a.Id, a.FechaInicio, a.FechaFin, a.FrecuenciaSemanal))
              .SequenceEqual(finalizadasAntes.Select(a => (a.Id, a.FechaInicio, a.FechaFin, a.FrecuenciaSemanal))) &&
          Huella(rutaAsignaciones8) == huellaAsignacionesAntes,
    "Con solo asignaciones finalizadas se elimina y las asignaciones no cambian");

Console.WriteLine("45. Efectos en consultas, asignaciones e historial");
Comprobar(!rutinas8.ObtenerRutinasDisponibles().Any(r => r.Id == rt1.Id || r.Id == rt2.Id) &&
          rutinas8.ObtenerRutinasDisponibles().Count == 6, "Las eliminadas no aparecen en las rutinas disponibles");
Comprobar(!rutinas8.BuscarRutinas().Any(r => r.Estado == EstadoRutina.Eliminada) &&
          rutinas8.BuscarRutinas("asignaciones").Count == 0 &&
          rutinas8.BuscarRutinas("asignaciones", incluirEliminadas: true).Select(r => r.Id).SequenceEqual(new[] { rt1.Id }),
    "BuscarRutinas las excluye por defecto y las incluye si se piden");
Comprobar(rutinas8.ObtenerRutinaPorId(rt1.Id) == rt1Eliminada && rutinas8.ObtenerRutinaPorId(rt2.Id)?.Nombre == "Solo finalizadas",
    "Siguen disponibles por ID para el historial de asignaciones");
DebeFallar(() => asig8.AsignarRutina(1, 1, rt1.Id, hoy.AddDays(100), hoy.AddDays(110), 2, null),
    "no está disponible para asignación", "No se puede asignar una rutina eliminada");
DebeFallar(() => Modificar(rutinas8, rt1.Id, ConservarTodos(rt1Eliminada)), "rutina eliminada", "No se puede modificar una rutina eliminada");
DebeFallar(() => rutinas8.EvaluarEliminacion(rt1.Id), "ya fue eliminada", "Evaluar una rutina ya eliminada");
string carpetaUnica = Path.Combine(carpeta8, "unica");
var rutinasUnica = new RutinaController(new RutinaRepository(carpetaUnica), entrenadores5);
rutinasUnica.ConfigurarAsignaciones(new AsignacionesFicticias());
Rutina unica = Crear(rutinasUnica, nombre: "Única");
rutinasUnica.EliminarRutina(unica.Id, 1);
Comprobar(!rutinasUnica.HayRutinasRegistradas() && rutinasUnica.HayRutinasRegistradas(incluirEliminadas: true),
    "Si se eliminan todas, HayRutinasRegistradas es false por defecto");

Console.WriteLine("46. Eliminaciones rechazadas");
string huellaAntesRechazos = Huella(rutaRutinas8);
DebeFallar(() => rutinas8.EliminarRutina(999, 4), "no existe", "Rutina inexistente");
DebeFallar(() => rutinas8.EliminarRutina(rt1.Id, 4), "ya fue eliminada", "Rutina ya eliminada");
DebeFallar(() => rutinas8.EliminarRutina(rt3.Id, 4), "1 asignación activa o programada", "Rutina con una asignación activa");
DebeFallar(() => rutinas8.EliminarRutina(rt4.Id, 4), "1 asignación activa o programada", "Rutina con una asignación programada");
DebeFallar(() => rutinas8.EliminarRutina(rt5.Id, 4), $"{hoy:dd/MM/yyyy}", "Rutina con una asignación que finaliza hoy");
DebeFallar(() => rutinas8.EliminarRutina(rt6.Id, null), "entrenador responsable", "Sin entrenador responsable");
DebeFallar(() => rutinas8.EliminarRutina(rt6.Id, 99), "responsable seleccionado no existe", "Responsable inexistente");
DebeFallar(() => rutinas8.EliminarRutina(rt6.Id, 2), "Solo un entrenador personal puede eliminar", "Responsable de clases grupales");
DebeFallar(() => rutinas8.EliminarRutina(rt6.Id, 3), "responsable no tiene la cuenta activa", "Responsable inactivo");
DebeBloquearVerificacion(() => rutinasSinConfigurar.EliminarRutina(rt6.Id, 4), "no está configurada",
    "Eliminar sin la consulta de asignaciones configurada");
DebeBloquearVerificacion(() => rutinasConError.EliminarRutina(rt6.Id, 4), "no está disponible",
    "Eliminar cuando la consulta de asignaciones falla");
Comprobar(Huella(rutaRutinas8) == huellaAntesRechazos &&
          new[] { rt3.Id, rt4.Id, rt5.Id, rt6.Id }.All(id => rutinas8.ObtenerRutinaPorId(id)!.Estado == EstadoRutina.Activa) &&
          rutinasSinConfigurar.ObtenerRutinaPorId(rt6.Id)!.Estado == EstadoRutina.Activa,
    "Los rechazos no cambian la memoria ni el JSON");
Comprobar(rutinas8.EvaluarEliminacion(rt6.Id).SePuedeEliminar, "La rutina 'Para validar' se puede eliminar al evaluarla");
asig8.AsignarRutina(2, 4, rt6.Id, hoy, hoy.AddDays(5), 2, null);
DebeFallar(() => rutinas8.EliminarRutina(rt6.Id, 4), "activa o programada",
    "Si se asigna después de la evaluación, EliminarRutina vuelve a verificar y bloquea");

Console.WriteLine("47. Persistencia y errores de guardado");
var rutinas8Reiniciada = new RutinaController(new RutinaRepository(carpeta8), entrenadores5);
Rutina rt1Recargada = rutinas8Reiniciada.ObtenerRutinaPorId(rt1.Id)!;
Comprobar(rt1Recargada.Estado == EstadoRutina.Eliminada && rt1Recargada.FechaEliminacion == rt1Eliminada.FechaEliminacion &&
          rt1Recargada.FechaModificacion == rt1.FechaModificacion && rt1Recargada.SiguienteIdEjercicio == rt1.SiguienteIdEjercicio &&
          DescribirEjercicios(rt1Recargada).SequenceEqual(DescribirEjercicios(rt1)) &&
          rutinas8Reiniciada.ObtenerRutinaPorId(rt2.Id)!.Estado == EstadoRutina.Eliminada,
    "Después de reiniciar se conservan el estado, las fechas, el contador y los ejercicios");
string jsonAntesFallo8 = File.ReadAllText(rutaRutinas8);
File.SetAttributes(rutaRutinas8, FileAttributes.ReadOnly);
try
{
    rutinas8.EliminarRutina(rt7.Id, 4);
    Comprobar(false, "Se esperaba un error de escritura");
}
catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
{
    Comprobar(rutinas8.ObtenerRutinaPorId(rt7.Id) == rt7 && File.ReadAllText(rutaRutinas8) == jsonAntesFallo8,
        "Si falla el guardado, la rutina sigue activa en memoria y el JSON no cambia");
}
finally
{
    File.SetAttributes(rutaRutinas8, FileAttributes.Normal);
}
rutinas8.EliminarRutina(rt7.Id, 4);
Comprobar(new RutinaController(new RutinaRepository(carpeta8), entrenadores5).ObtenerRutinaPorId(rt7.Id)!.Estado == EstadoRutina.Eliminada,
    "Después del error se puede reintentar y la eliminación persiste");
File.WriteAllText(rutaRutinas8, "[ dañado");
var repoRespaldo8 = new RutinaRepository(carpeta8);
var rutinasRespaldo8 = new RutinaController(repoRespaldo8, entrenadores5);
rutinasRespaldo8.ConfigurarAsignaciones(asig8);
Rutina rt8EnRespaldo = rutinasRespaldo8.ObtenerRutinaPorId(rt8.Id)!;
try
{
    rutinasRespaldo8.EliminarRutina(rt8.Id, 4);
    Comprobar(false, "Se esperaba bloqueo de guardado con datos del respaldo");
}
catch (InvalidOperationException)
{
    Comprobar(repoRespaldo8.DatosRecuperadosDelRespaldo && rutinasRespaldo8.ObtenerRutinaPorId(rt8.Id) == rt8EnRespaldo &&
              rt8EnRespaldo.Estado == EstadoRutina.Activa,
        "Con datos del respaldo la eliminación se bloquea y la rutina no cambia");
}

// ===================== PBI 1.4.1 =====================
string carpeta9 = Path.Combine(carpeta, "pbi-1-4-1");
string rutaClases9 = Path.Combine(carpeta9, "clases_gimnasio.json");
string rutaClasesReal = Path.Combine(rutaReal, "clases_gimnasio.json");
string? huellaClasesReal = File.Exists(rutaClasesReal) ? Huella(rutaClasesReal) : null;
DateTime fechaModelo = Fecha(2026, 1, 5, 9, 0);
static TimeOnly Hora(int hora, int minuto = 0) => new TimeOnly(hora, minuto);
static DatosHorario Horario(DiaSemana? dia, TimeOnly? inicio, TimeOnly? fin) => new DatosHorario(dia, inicio, fin);
static List<DatosHorario> UnHorario(TimeOnly? inicio = null, TimeOnly? fin = null) =>
    new() { Horario(DiaSemana.Lunes, inicio ?? Hora(18), fin ?? Hora(19)) };
// Desde el PBI 1.4.3 ClaseController requiere EntrenadorController; las pruebas anteriores no usan instructores.
var entrenadoresClases = new EntrenadorController(
    new EntrenadorRepository(Path.Combine(carpeta, "entrenadores-clases")), usuariosFicticios);
ClaseController NuevoClaseController(ClaseRepository repositorio) => new ClaseController(repositorio, entrenadoresClases);
var clases9 = NuevoClaseController(new ClaseRepository(carpeta9));
ClaseGimnasio Registrar9(string nombre, List<DatosHorario>? horarios = null, int capacidad = 20,
    string descripcion = "Clase grupal de prueba.", ClaseController? c = null) =>
    (c ?? clases9).RegistrarClase(nombre, descripcion, horarios ?? UnHorario(), capacidad);
ClaseGimnasio ClaseModelo(int id = 1, string nombre = "Modelo", string descripcion = "Descripción",
    IReadOnlyList<HorarioClase>? horarios = null, int capacidad = 10, DateTime? fecha = null,
    EstadoClase estado = EstadoClase.Activa) =>
    new ClaseGimnasio(id, nombre, descripcion,
        horarios ?? new List<HorarioClase> { new(DiaSemana.Lunes, Hora(7), Hora(8)) },
        capacidad, fecha ?? fechaModelo, estado);

Console.WriteLine("48. Modelo HorarioClase (PBI 1.4.1)");
var lunes18 = new HorarioClase(DiaSemana.Lunes, Hora(18), Hora(19));
Comprobar(lunes18.Dia == DiaSemana.Lunes && lunes18.HoraInicio == Hora(18) && lunes18.HoraFin == Hora(19) &&
          lunes18.DuracionMinutos == 60, "Un horario válido conserva sus datos y calcula su duración");
Comprobar(HorarioClase.ObtenerErrorValidacion(DiaSemana.Lunes, Hora(18), Hora(19)) == null,
    "ObtenerErrorValidacion devuelve null para un horario válido");
DebeFallar(() => new HorarioClase((DiaSemana)0, Hora(18), Hora(19)), "día del horario no es válido", "Día no definido");
DebeFallar(() => new HorarioClase(DiaSemana.Lunes, Hora(18), Hora(18)), "posterior", "Inicio igual al fin");
DebeFallar(() => new HorarioClase(DiaSemana.Lunes, Hora(23), Hora(1)), "posterior", "Horario que cruza la medianoche");
DebeFallar(() => new HorarioClase(DiaSemana.Lunes, new TimeOnly(18, 0, 30), Hora(19)), "sin segundos", "Segundos en la hora de inicio");
DebeFallar(() => new HorarioClase(DiaSemana.Lunes, Hora(18), new TimeOnly(19, 0, 0, 1)), "sin segundos", "Milisegundos en la hora de fin");
DebeFallar(() => new HorarioClase(DiaSemana.Lunes, Hora(18), Hora(18, 14)), "entre 15 y 240", "Duración de 14 minutos");
DebeFallar(() => new HorarioClase(DiaSemana.Lunes, Hora(8), Hora(12, 1)), "entre 15 y 240", "Duración de 241 minutos");
Comprobar(new HorarioClase(DiaSemana.Lunes, Hora(18), Hora(18, 15)).DuracionMinutos == HorarioClase.DuracionMinimaMinutos &&
          new HorarioClase(DiaSemana.Lunes, Hora(8), Hora(12)).DuracionMinutos == HorarioClase.DuracionMaximaMinutos,
    "Se aceptan las duraciones límite de 15 y 240 minutos");
var lunes1830 = new HorarioClase(DiaSemana.Lunes, Hora(18, 30), Hora(19, 30));
Comprobar(lunes18.SeSuperponeCon(lunes1830) && lunes1830.SeSuperponeCon(lunes18),
    "Se superponen si comparten parte del intervalo, en ambos sentidos");
Comprobar(new HorarioClase(DiaSemana.Lunes, Hora(17), Hora(20)).SeSuperponeCon(lunes18), "Un horario que contiene a otro se superpone");
Comprobar(!lunes18.SeSuperponeCon(new HorarioClase(DiaSemana.Lunes, Hora(19), Hora(20))) &&
          !new HorarioClase(DiaSemana.Lunes, Hora(17), Hora(18)).SeSuperponeCon(lunes18),
    "Los horarios consecutivos no se superponen");
Comprobar(!lunes18.SeSuperponeCon(new HorarioClase(DiaSemana.Martes, Hora(18), Hora(19))),
    "La misma hora en días distintos no se superpone");
DebeFallar(() => lunes18.SeSuperponeCon(null!), "otro", "SeSuperponeCon rechaza null");

Console.WriteLine("49. Modelo ClaseGimnasio");
var horariosDesordenados = new List<HorarioClase> {
    new(DiaSemana.Miercoles, Hora(7), Hora(8)), new(DiaSemana.Lunes, Hora(18), Hora(19)), new(DiaSemana.Lunes, Hora(7), Hora(8)) };
var modelo9 = ClaseModelo(nombre: "  Pilates  ", descripcion: "  Control postural.  ", horarios: horariosDesordenados, capacidad: 15);
Comprobar(modelo9.Nombre == "Pilates" && modelo9.Descripcion == "Control postural." && modelo9.CapacidadMaxima == 15 &&
          modelo9.Estado == EstadoClase.Activa && modelo9.FechaCreacion == fechaModelo,
    "Una clase válida conserva sus datos y recorta los espacios");
Comprobar(modelo9.Horarios.Select(h => (h.Dia, h.HoraInicio)).SequenceEqual(new[] {
        (DiaSemana.Lunes, Hora(7)), (DiaSemana.Lunes, Hora(18)), (DiaSemana.Miercoles, Hora(7)) }),
    "Los horarios se ordenan por día y hora de inicio");
horariosDesordenados.Clear();
Comprobar(modelo9.Horarios.Count == 3 && modelo9.Horarios is System.Collections.ObjectModel.ReadOnlyCollection<HorarioClase>,
    "Los horarios son de solo lectura y no dependen de la lista original");
DebeFallar(() => ClaseModelo(id: 0), "id", "Identificador cero");
DebeFallar(() => ClaseModelo(nombre: "  "), "nombre de la clase es obligatorio", "Nombre vacío");
DebeFallar(() => ClaseModelo(nombre: new string('N', ClaseGimnasio.LongitudMaximaNombre + 1)), "no puede superar 100",
    "Nombre de 101 caracteres");
DebeFallar(() => ClaseModelo(descripcion: ""), "descripción de la clase es obligatoria", "Descripción vacía");
DebeFallar(() => ClaseModelo(descripcion: new string('D', ClaseGimnasio.LongitudMaximaDescripcion + 1)), "no puede superar 500",
    "Descripción de 501 caracteres");
Comprobar(ClaseModelo(nombre: new string('N', 100), descripcion: new string('D', 500)).Nombre.Length == 100,
    "Se aceptan el nombre de 100 y la descripción de 500 caracteres");
DebeFallar(() => new ClaseGimnasio(1, "M", "D", null!, 10, fechaModelo, EstadoClase.Activa), "al menos un horario", "Horarios null");
DebeFallar(() => ClaseModelo(horarios: new List<HorarioClase>()), "al menos un horario", "Sin horarios");
DebeFallar(() => ClaseModelo(horarios: new List<HorarioClase> { lunes18, null! }), "al menos un horario", "Horario null en la lista");
DebeFallar(() => ClaseModelo(horarios: new List<HorarioClase> { lunes18, lunes1830 }), "no pueden superponerse", "Horarios superpuestos");
DebeFallar(() => ClaseModelo(capacidad: 0), "entre 1 y 100", "Capacidad 0");
DebeFallar(() => ClaseModelo(capacidad: 101), "entre 1 y 100", "Capacidad 101");
DebeFallar(() => ClaseModelo(fecha: default(DateTime)), "fecha de creación", "Fecha de creación sin definir");
DebeFallar(() => ClaseModelo(estado: (EstadoClase)7), "estado de la clase", "Estado no definido");
Comprobar(ClaseModelo(estado: EstadoClase.Inactiva).Estado == EstadoClase.Inactiva, "Se acepta el estado Inactiva");

Console.WriteLine("50. Registro válido (RegistrarClase)");
DateTime antesRegistro9 = DateTime.Now;
ClaseGimnasio cl1 = Registrar9("  Spinning   intermedio  ", new List<DatosHorario> {
        Horario(DiaSemana.Miercoles, Hora(18), Hora(19)), Horario(DiaSemana.Lunes, Hora(18), Hora(19)),
        Horario(DiaSemana.Lunes, Hora(7), Hora(8)) },
    capacidad: 20, descripcion: "  Ciclismo en interiores.  ");
DateTime despuesRegistro9 = DateTime.Now;
Comprobar(cl1.Id == 1 && cl1.Nombre == "Spinning intermedio" && cl1.Descripcion == "Ciclismo en interiores.",
    "Se registra con ID 1 y con el nombre y la descripción normalizados");
Comprobar(cl1.Estado == EstadoClase.Activa && cl1.FechaCreacion >= antesRegistro9 && cl1.FechaCreacion <= despuesRegistro9,
    "Se registra activa y con la fecha de creación actual");
Comprobar(cl1.Horarios.Count == 3 && cl1.Horarios[0].Dia == DiaSemana.Lunes && cl1.Horarios[0].HoraInicio == Hora(7) &&
          cl1.Horarios[1].HoraInicio == Hora(18) && cl1.Horarios[2].Dia == DiaSemana.Miercoles,
    "Se registran varios horarios, también el mismo día a distintas horas, ordenados");
Comprobar(cl1.CapacidadMaxima == 20, "La capacidad es por sesión y no se multiplica por los horarios");
ClaseGimnasio cl2 = Registrar9("Funcional", new List<DatosHorario> {
    Horario(DiaSemana.Martes, Hora(7), Hora(8)), Horario(DiaSemana.Martes, Hora(8), Hora(9)) });
Comprobar(cl2.Id == 2 && cl2.Horarios.Count == 2, "Se aceptan horarios consecutivos y los IDs son consecutivos");
ClaseGimnasio cl3 = Registrar9("Zumba", UnHorario());
Comprobar(cl3.Id == 3 && cl3.Horarios[0].SeSuperponeCon(cl1.Horarios[1]),
    "No se bloquean horarios coincidentes entre clases diferentes");
Comprobar(clases9.ObtenerClasePorId(cl1.Id) == cl1 && clases9.ObtenerClasePorId(99) == null,
    "ObtenerClasePorId devuelve la clase o null si no existe");
Comprobar(File.Exists(rutaClases9) && new ClaseRepository(carpeta9).CargarClases().Count == 3,
    "Las clases se guardan en clases_gimnasio.json de la carpeta temporal");

Console.WriteLine("51. Nombre y descripción obligatorios");
DebeFallar(() => Registrar9(null!), "Debe ingresar el nombre de la clase", "Nombre null");
DebeFallar(() => Registrar9(""), "Debe ingresar el nombre de la clase", "Nombre vacío");
DebeFallar(() => Registrar9("   "), "Debe ingresar el nombre de la clase", "Nombre solo con espacios");
DebeFallar(() => Registrar9(new string('N', 101)), "no puede superar 100", "Nombre de 101 caracteres");
Comprobar(Registrar9("  " + new string('L', 100) + "  ").Nombre.Length == 100,
    "Se acepta un nombre de 100 caracteres con espacios externos");
Comprobar(Registrar9("Baile" + new string(' ', 120) + "latino").Nombre == "Baile latino",
    "La longitud se valida después de normalizar los espacios");
DebeFallar(() => Registrar9("Sin descripción", descripcion: null!), "Debe ingresar la descripción", "Descripción null");
DebeFallar(() => Registrar9("Sin descripción", descripcion: "  "), "Debe ingresar la descripción", "Descripción solo con espacios");
DebeFallar(() => Registrar9("Descripción larga", descripcion: new string('D', 501)), "no puede superar 500",
    "Descripción de 501 caracteres");
Comprobar(Registrar9("Descripción máxima", descripcion: new string('D', 500)).Descripcion.Length == 500,
    "Se acepta una descripción de 500 caracteres");

Console.WriteLine("52. Validación de horarios");
DebeFallar(() => clases9.RegistrarClase("H", "D", null!, 10), "Debe agregar al menos un horario", "Lista de horarios null");
DebeFallar(() => Registrar9("H", new List<DatosHorario>()), "Debe agregar al menos un horario", "Lista de horarios vacía");
DebeFallar(() => Registrar9("H", new() { Horario(DiaSemana.Lunes, Hora(7), Hora(8)), null! }),
    "Faltan los datos del horario (horario 2)", "Horario null en la lista");
DebeFallar(() => Registrar9("H", new() { Horario(null, Hora(7), Hora(8)) }), "Debe seleccionar el día (horario 1)", "Día sin seleccionar");
DebeFallar(() => Registrar9("H", new() { Horario(DiaSemana.Lunes, null, Hora(8)) }), "hora de inicio (horario 1)",
    "Hora de inicio sin indicar");
DebeFallar(() => Registrar9("H", new() { Horario(DiaSemana.Lunes, Hora(7), null) }), "hora de finalización (horario 1)",
    "Hora de finalización sin indicar");
DebeFallar(() => Registrar9("H", new() { Horario((DiaSemana)8, Hora(7), Hora(8)) }), "no es válido (horario 1)", "Día no definido");
DebeFallar(() => Registrar9("H", UnHorario(Hora(18), Hora(18))), "posterior a la hora de inicio (horario 1)", "Fin igual al inicio");
DebeFallar(() => Registrar9("H", UnHorario(Hora(23), Hora(1))), "posterior a la hora de inicio", "Horario que cruza la medianoche");
DebeFallar(() => Registrar9("H", UnHorario(Hora(18), Hora(18, 14))), "entre 15 y 240 minutos (horario 1)", "Duración de 14 minutos");
DebeFallar(() => Registrar9("H", UnHorario(Hora(8), Hora(12, 1))), "entre 15 y 240 minutos", "Duración de 241 minutos");
Comprobar(Registrar9("Clase corta", UnHorario(Hora(6), Hora(6, 15))).Horarios[0].DuracionMinutos == 15 &&
          Registrar9("Clase larga", UnHorario(Hora(8), Hora(12))).Horarios[0].DuracionMinutos == 240,
    "Se registran clases con duraciones de 15 y 240 minutos");
DebeFallar(() => Registrar9("H", UnHorario(new TimeOnly(18, 0, 30), Hora(19))), "sin segundos (horario 1)", "Segundos en la hora de inicio");
DebeFallar(() => Registrar9("H", UnHorario(Hora(18), new TimeOnly(19, 0, 0, 500))), "sin segundos", "Milisegundos en la hora de fin");
DebeFallar(() => Registrar9("H", UnHorario(Hora(18), Hora(19).Add(TimeSpan.FromTicks(1)))), "sin segundos",
    "La fracción de segundo más pequeña también se rechaza");
DebeFallar(() => Registrar9("H", new() { Horario(DiaSemana.Lunes, Hora(7), Hora(8)), Horario(DiaSemana.Martes, Hora(7), Hora(8)),
        Horario(DiaSemana.Lunes, Hora(7, 30), Hora(8, 30)) }),
    "Los horarios 1 y 3 se superponen", "La superposición indica los números de los horarios");
DebeFallar(() => Registrar9("H", new() { Horario(DiaSemana.Viernes, Hora(9), Hora(10)), Horario(DiaSemana.Viernes, Hora(9), Hora(10)) }),
    "Los horarios 1 y 2 se superponen", "Horario repetido");
DebeFallar(() => Registrar9("H", new() { Horario(DiaSemana.Lunes, Hora(7), Hora(8)), Horario(DiaSemana.Martes, Hora(7), Hora(8)),
        Horario(DiaSemana.Jueves, Hora(7), Hora(7, 10)) }),
    "(horario 3)", "El mensaje indica el número del horario con error");

Console.WriteLine("53. Capacidad máxima por sesión");
DebeFallar(() => Registrar9("C", capacidad: 0), "entre 1 y 100 personas", "Capacidad 0");
DebeFallar(() => Registrar9("C", capacidad: -1), "entre 1 y 100 personas", "Capacidad negativa");
DebeFallar(() => Registrar9("C", capacidad: 101), "entre 1 y 100 personas", "Capacidad 101");
Comprobar(Registrar9("Capacidad mínima", capacidad: 1).CapacidadMaxima == ClaseGimnasio.CapacidadMinimaPermitida &&
          Registrar9("Capacidad máxima", capacidad: 100).CapacidadMaxima == ClaseGimnasio.CapacidadMaximaPermitida,
    "Se aceptan las capacidades límite de 1 y 100");

Console.WriteLine("54. Nombres duplicados");
ClaseGimnasio clYoga = Registrar9("Yoga básico");
string huellaAntesDuplicado9 = Huella(rutaClases9);
DebeFallar(() => Registrar9("Yoga básico"), "Ya existe una clase registrada con el nombre \"Yoga básico\"", "Mismo nombre");
DebeFallar(() => Registrar9("YOGA BÁSICO"), "Ya existe", "Mismo nombre con mayúsculas");
DebeFallar(() => Registrar9("  yoga    básico  "), "Ya existe", "Mismo nombre con espacios extra");
DebeFallar(() => Registrar9("Yoga\tbásico"), "Ya existe", "Mismo nombre con tabulación entre palabras");
DebeFallar(() => Registrar9("Yoga básico", new() { Horario(DiaSemana.Sabado, Hora(9), Hora(10)) }, capacidad: 5), "Ya existe",
    "Mismo nombre con otros horarios y otra capacidad");
Comprobar(Huella(rutaClases9) == huellaAntesDuplicado9, "Los registros rechazados no modifican el archivo");
ClaseGimnasio clSinTilde = Registrar9("Yoga basico");
Comprobar(clSinTilde.Id == clYoga.Id + 1, "Se distinguen las tildes y los rechazos no consumen identificadores");
var clases9Reiniciada = NuevoClaseController(new ClaseRepository(carpeta9));
DebeFallar(() => Registrar9("yoga BÁSICO", c: clases9Reiniciada), "Ya existe", "Después de reiniciar se detecta el duplicado");
DebeFallar(() => Registrar9("YOGA   BASICO", c: clases9Reiniciada), "Ya existe",
    "Después de reiniciar se detecta el duplicado sin tilde");
string carpetaNombreJson9 = Path.Combine(carpeta9, "nombre-json");
new ClaseRepository(carpetaNombreJson9).GuardarClases(new List<ClaseGimnasio> { ClaseModelo(nombre: "Pilates   suave") });
DebeFallar(() => Registrar9("pilates suave", c: NuevoClaseController(new ClaseRepository(carpetaNombreJson9))), "Ya existe",
    "Un nombre del JSON con espacios repetidos también se normaliza al comparar");

Console.WriteLine("55. Persistencia, respaldos y errores de guardado");
var DescribirHorarios = (ClaseGimnasio c) => c.Horarios.Select(h => (h.Dia, h.HoraInicio, h.HoraFin));
ClaseGimnasio cl1Recargada = clases9Reiniciada.ObtenerClasePorId(cl1.Id)!;
Comprobar(cl1Recargada.Nombre == cl1.Nombre && cl1Recargada.Descripcion == cl1.Descripcion &&
          cl1Recargada.CapacidadMaxima == cl1.CapacidadMaxima && cl1Recargada.FechaCreacion == cl1.FechaCreacion &&
          cl1Recargada.Estado == cl1.Estado && DescribirHorarios(cl1Recargada).SequenceEqual(DescribirHorarios(cl1)),
    "Después de reiniciar se conservan todos los datos, incluidas las horas");
string json9 = File.ReadAllText(rutaClases9);
Comprobar(json9.Contains("\"HoraInicio\": \"07:00:00\"") && json9.Contains("\"Dia\": \"Lunes\"") &&
          json9.Contains("\"Estado\": \"Activa\"") && !json9.Contains("DuracionMinutos"),
    "El JSON guarda las horas como HH:mm:ss, los enums como texto y no guarda la duración");
ClaseGimnasio clTrasReinicio = Registrar9("Tras reinicio", c: clases9Reiniciada);
Comprobar(clTrasReinicio.Id == clSinTilde.Id + 1, "Después de reiniciar el siguiente ID continúa sin reutilizar");
string jsonAntesFallo9 = File.ReadAllText(rutaClases9);
int idEsperado9 = clTrasReinicio.Id + 1;
File.SetAttributes(rutaClases9, FileAttributes.ReadOnly);
try
{
    Registrar9("Pilates", c: clases9Reiniciada);
    Comprobar(false, "Se esperaba un error de escritura");
}
catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
{
    Comprobar(clases9Reiniciada.ObtenerClasePorId(idEsperado9) == null && File.ReadAllText(rutaClases9) == jsonAntesFallo9,
        "Si falla el guardado, la clase no queda en memoria y el JSON no cambia");
}
finally
{
    File.SetAttributes(rutaClases9, FileAttributes.Normal);
}
ClaseGimnasio clReintento = Registrar9("Pilates", c: clases9Reiniciada);
Comprobar(clReintento.Id == idEsperado9 &&
          NuevoClaseController(new ClaseRepository(carpeta9)).ObtenerClasePorId(idEsperado9)?.Nombre == "Pilates",
    "El error no consume el ID ni el nombre: el reintento usa el mismo ID y persiste");
string carpetaVacia9 = Path.Combine(carpeta9, "vacia");
Comprobar(NuevoClaseController(new ClaseRepository(carpetaVacia9)).ObtenerClasePorId(1) == null &&
          !File.Exists(Path.Combine(carpetaVacia9, "clases_gimnasio.json")),
    "Sin archivo se inicia sin clases y el JSON no se crea hasta registrar una");
File.WriteAllText(rutaClases9, "[ dañado");
var repoRespaldo9 = new ClaseRepository(carpeta9);
var clasesRespaldo9 = NuevoClaseController(repoRespaldo9);
Comprobar(repoRespaldo9.DatosRecuperadosDelRespaldo && clasesRespaldo9.ObtenerClasePorId(cl1.Id)?.Nombre == cl1.Nombre,
    "Si el archivo principal está dañado, las clases se recuperan del respaldo");
try
{
    Registrar9("Bloqueada", c: clasesRespaldo9);
    Comprobar(false, "Se esperaba bloqueo de guardado con datos del respaldo");
}
catch (InvalidOperationException)
{
    Comprobar(clasesRespaldo9.ObtenerClasePorId(idEsperado9) == null && File.ReadAllText(rutaClases9) == "[ dañado",
        "Con datos del respaldo el registro se bloquea y no queda en memoria ni en el archivo");
}
File.WriteAllText(rutaClases9 + ".bak", "[ dañado");
try
{
    NuevoClaseController(new ClaseRepository(carpeta9));
    Comprobar(false, "Se esperaba un error con el archivo y el respaldo dañados");
}
catch (InvalidOperationException ex)
{
    Comprobar(ex.Message.Contains("clases del gimnasio"), $"Archivo y respaldo dañados -> \"{ex.Message}\"");
}
string carpetaJson9 = Path.Combine(carpeta9, "json-invalido");
string rutaJson9 = Path.Combine(carpetaJson9, "clases_gimnasio.json");
var clasesValidas9 = new List<ClaseGimnasio> {
    ClaseModelo(nombre: "Funcional", horarios: new List<HorarioClase> { lunes18 }, capacidad: 20) };
new ClaseRepository(carpetaJson9).GuardarClases(clasesValidas9);
new ClaseRepository(carpetaJson9).GuardarClases(clasesValidas9);
string jsonValido9 = File.ReadAllText(rutaJson9);
foreach ((string original, string invalido, string caso) in new[] {
    ("\"18:00:00\"", "\"18:00:30\"", "una hora con segundos"),
    ("\"18:00:00\"", "\"18:00:00.5000000\"", "una hora con fracción de segundo"),
    ("\"19:00:00\"", "\"23:00:00\"", "una duración mayor que 240 minutos"),
    ("\"19:00:00\"", "\"17:00:00\"", "una hora de fin anterior a la de inicio"),
    ("\"CapacidadMaxima\": 20", "\"CapacidadMaxima\": 150", "una capacidad mayor que 100"),
    ("\"Funcional\"", "\"" + new string('N', 101) + "\"", "un nombre de 101 caracteres") })
{
    File.WriteAllText(rutaJson9, jsonValido9.Replace(original, invalido));
    var repoInvalido9 = new ClaseRepository(carpetaJson9);
    var clasesInvalidas9 = NuevoClaseController(repoInvalido9);
    Comprobar(jsonValido9.Contains(original) && repoInvalido9.DatosRecuperadosDelRespaldo &&
              clasesInvalidas9.ObtenerClasePorId(1)?.CapacidadMaxima == 20,
        $"Un JSON con {caso} se rechaza y se recupera el respaldo");
}
Comprobar((File.Exists(rutaClasesReal) ? Huella(rutaClasesReal) : null) == huellaClasesReal,
    "Las pruebas no crean ni modifican clases_gimnasio.json en la carpeta real");

// ===================== PBI 1.4.2 =====================
string carpeta10 = Path.Combine(carpeta, "pbi-1-4-2");
string rutaClases10 = Path.Combine(carpeta10, "clases_gimnasio.json");
static List<HorarioClase> Sesiones(params (DiaSemana Dia, int Inicio, int Fin)[] sesiones) =>
    sesiones.Select(s => new HorarioClase(s.Dia, Hora(s.Inicio), Hora(s.Fin))).ToList();
// El ID 7 se guarda antes que el 6 para comprobar el orden secundario por ID.
var clasesFicticias10 = new List<ClaseGimnasio> {
    ClaseModelo(1, "Yoga básico", horarios: Sesiones((DiaSemana.Lunes, 7, 8), (DiaSemana.Miercoles, 7, 8))),
    ClaseModelo(2, "Spinning", horarios: Sesiones((DiaSemana.Lunes, 18, 19), (DiaSemana.Lunes, 19, 20))),
    ClaseModelo(3, "Zumba", horarios: Sesiones((DiaSemana.Martes, 18, 19))),
    ClaseModelo(4, "Pilates", horarios: Sesiones((DiaSemana.Lunes, 18, 19)), estado: EstadoClase.Inactiva),
    ClaseModelo(5, "Funcional mixto", horarios: Sesiones((DiaSemana.Lunes, 7, 8), (DiaSemana.Martes, 18, 19))),
    ClaseModelo(7, "Aeróbicos", horarios: Sesiones((DiaSemana.Viernes, 10, 11))),
    ClaseModelo(6, "AERÓBICOS", horarios: Sesiones((DiaSemana.Viernes, 9, 10))),
    ClaseModelo(8, "Baile latino", horarios: Sesiones((DiaSemana.Sabado, 10, 11)), estado: EstadoClase.Inactiva) };
new ClaseRepository(carpeta10).GuardarClases(clasesFicticias10);
var clases10 = NuevoClaseController(new ClaseRepository(carpeta10));
string huellaAntesConsultas10 = Huella(rutaClases10);
string[] archivosAntes10 = Directory.GetFiles(carpeta10);
ClaseGimnasio yoga10 = clases10.ObtenerClasePorId(1)!;
static bool SonIds(IEnumerable<ClaseGimnasio> lista, params int[] ids) => lista.Select(c => c.Id).SequenceEqual(ids);

Console.WriteLine("56. Consultas básicas (PBI 1.4.2)");
string carpetaVacia10 = Path.Combine(carpeta10, "vacia");
var clasesVacias10 = NuevoClaseController(new ClaseRepository(carpetaVacia10));
Comprobar(!clasesVacias10.HayClasesRegistradas() && !clasesVacias10.HayClasesRegistradas(incluirInactivas: true) &&
          clasesVacias10.ObtenerClasesDisponibles().Count == 0 && clasesVacias10.BuscarClases(incluirInactivas: true).Count == 0,
    "Sin clases registradas las consultas devuelven listas vacías");
DebeFallar(() => clasesVacias10.BuscarClases(dia: (DiaSemana)9), "día seleccionado no es válido",
    "El día se valida aunque no haya clases");
DebeFallar(() => clasesVacias10.BuscarClases(desde: Hora(10), hasta: Hora(9)), "anterior a la hora final",
    "El rango horario se valida aunque no haya clases");
Comprobar(!Directory.EnumerateFileSystemEntries(carpetaVacia10).Any(),
    "Las consultas no crean archivos cuando el almacenamiento está vacío");
string carpetaInactivas10 = Path.Combine(carpeta10, "solo-inactivas");
new ClaseRepository(carpetaInactivas10).GuardarClases(new List<ClaseGimnasio> {
    ClaseModelo(1, "Pilates", estado: EstadoClase.Inactiva) });
var clasesInactivas10 = NuevoClaseController(new ClaseRepository(carpetaInactivas10));
Comprobar(!clasesInactivas10.HayClasesRegistradas() && clasesInactivas10.HayClasesRegistradas(incluirInactivas: true) &&
          clasesInactivas10.ObtenerClasesDisponibles().Count == 0 && SonIds(clasesInactivas10.BuscarClases(incluirInactivas: true), 1),
    "Con solo clases inactivas no hay disponibles, pero sí registradas");
Comprobar(clases10.HayClasesRegistradas() && clases10.HayClasesRegistradas(incluirInactivas: true),
    "Con clases activas ambas variantes de HayClasesRegistradas devuelven true");
Comprobar(SonIds(clases10.ObtenerClasesDisponibles(), 6, 7, 5, 2, 1, 3),
    "ObtenerClasesDisponibles excluye las inactivas y ordena por nombre y luego por ID");
Comprobar(SonIds(clases10.BuscarClases(incluirInactivas: true), 6, 7, 8, 5, 4, 2, 1, 3),
    "Con incluirInactivas se devuelven todas las clases con el mismo orden");
Comprobar(SonIds(clases10.BuscarClases(), 6, 7, 5, 2, 1, 3), "BuscarClases sin filtros equivale a ObtenerClasesDisponibles");
List<ClaseGimnasio> copia10 = clases10.ObtenerClasesDisponibles();
copia10.Clear();
Comprobar(clases10.ObtenerClasesDisponibles().Count == 6 && !ReferenceEquals(clases10.BuscarClases(), clases10.BuscarClases()),
    "Las listas devueltas son copias: modificarlas no cambia la colección interna");
Comprobar(clases10.ObtenerClasePorId(4)?.Estado == EstadoClase.Inactiva,
    "ObtenerClasePorId también devuelve clases inactivas para consultar su detalle");

Console.WriteLine("57. Mensajes sin resultados");
Comprobar(clasesVacias10.ObtenerMensajeSinResultados() == "No hay clases registradas." &&
          clasesVacias10.ObtenerMensajeSinResultados(incluirInactivas: true) == "No hay clases registradas.",
    "Sin clases: \"No hay clases registradas.\"");
Comprobar(clasesInactivas10.ObtenerMensajeSinResultados() == "No hay clases disponibles en este momento.",
    "Solo con inactivas: \"No hay clases disponibles en este momento.\"");
Comprobar(clasesInactivas10.BuscarClases("yoga", incluirInactivas: true).Count == 0 &&
          clasesInactivas10.ObtenerMensajeSinResultados(incluirInactivas: true) == "No se encontraron clases con los criterios indicados.",
    "Incluyendo inactivas y sin coincidencias: \"No se encontraron clases con los criterios indicados.\"");
Comprobar(clases10.BuscarClases("natación").Count == 0 &&
          clases10.ObtenerMensajeSinResultados() == "No se encontraron clases con los criterios indicados.",
    "Con clases activas y sin coincidencias se informa que no hubo resultados");

Console.WriteLine("58. Búsqueda por nombre");
Comprobar(SonIds(clases10.BuscarClases("yoga"), 1), "Coincidencia parcial al inicio del nombre");
Comprobar(SonIds(clases10.BuscarClases("mix"), 5), "Coincidencia parcial dentro del nombre");
Comprobar(SonIds(clases10.BuscarClases("YOGA BÁS"), 1) && SonIds(clases10.BuscarClases("aeró"), 6, 7),
    "No distingue mayúsculas, también en letras con tilde");
Comprobar(clases10.BuscarClases("basico").Count == 0 && clases10.BuscarClases("aerobicos").Count == 0,
    "Distingue tildes, igual que la consulta de rutinas");
Comprobar(SonIds(clases10.BuscarClases("  yoga    básico  "), 1) && SonIds(clases10.BuscarClases("yoga\tbásico"), 1),
    "Normaliza los espacios internos y externos del texto de búsqueda");
Comprobar(SonIds(clases10.BuscarClases(null), 6, 7, 5, 2, 1, 3) && SonIds(clases10.BuscarClases(""), 6, 7, 5, 2, 1, 3) &&
          SonIds(clases10.BuscarClases("   "), 6, 7, 5, 2, 1, 3),
    "Un texto null, vacío o solo con espacios no filtra");
Comprobar(clases10.BuscarClases("natación").Count == 0, "Un texto sin coincidencias devuelve una lista vacía");
Comprobar(clases10.BuscarClases("pila").Count == 0 && SonIds(clases10.BuscarClases("pila", incluirInactivas: true), 4),
    "Las clases inactivas solo aparecen con incluirInactivas");
Comprobar(NuevoClaseController(new ClaseRepository(carpetaNombreJson9)).BuscarClases("pilates suave").Count == 1,
    "Un nombre del JSON con espacios repetidos también se normaliza al buscar");

Console.WriteLine("59. Filtro por día");
Comprobar(SonIds(clases10.BuscarClases(dia: DiaSemana.Lunes), 5, 2, 1), "Devuelve las clases con alguna sesión ese día, ordenadas");
Comprobar(clases10.BuscarClases(dia: DiaSemana.Lunes).Count(c => c.Id == 2) == 1,
    "Una clase con dos sesiones el mismo día aparece una sola vez");
Comprobar(SonIds(clases10.BuscarClases(dia: DiaSemana.Martes), 5, 3) && clases10.BuscarClases(dia: DiaSemana.Domingo).Count == 0,
    "Otro día con clases y un día sin clases");
Comprobar(SonIds(clases10.BuscarClases(dia: DiaSemana.Lunes, incluirInactivas: true), 5, 4, 2, 1),
    "Con incluirInactivas también aparecen las inactivas de ese día");
DebeFallar(() => clases10.BuscarClases(dia: (DiaSemana)0), "día seleccionado no es válido", "Día no definido");

Console.WriteLine("60. Filtro por rango horario");
Comprobar(SonIds(clases10.BuscarClases(desde: Hora(18)), 5, 2, 3),
    "Solo desde: sesiones que empiezan a partir de esa hora, incluida");
Comprobar(SonIds(clases10.BuscarClases(hasta: Hora(8)), 5, 1),
    "Solo hasta: sesiones que terminan a más tardar a esa hora, incluida");
Comprobar(SonIds(clases10.BuscarClases(desde: Hora(18), hasta: Hora(19)), 5, 2, 3),
    "Una sesión igual al intervalo se incluye (extremos incluidos)");
Comprobar(SonIds(clases10.BuscarClases(desde: Hora(18, 30), hasta: Hora(20)), 2), "Una sesión contenida en el intervalo se incluye");
Comprobar(clases10.BuscarClases(desde: Hora(18, 30), hasta: Hora(19, 30)).Count == 0,
    "Las sesiones que solo coinciden en parte con el intervalo se excluyen");
Comprobar(clases10.BuscarClases(desde: Hora(7), hasta: Hora(7, 59)).Count == 0,
    "Una sesión que termina un minuto después del intervalo se excluye");
DebeFallar(() => clases10.BuscarClases(desde: Hora(18), hasta: Hora(18)), "anterior a la hora final", "Desde igual a hasta");
DebeFallar(() => clases10.BuscarClases(desde: Hora(19), hasta: Hora(18)), "anterior a la hora final", "Desde posterior a hasta");
DebeFallar(() => clases10.BuscarClases(desde: new TimeOnly(18, 0, 30)), "sin segundos", "Segundos en la hora desde");
DebeFallar(() => clases10.BuscarClases(hasta: Hora(19).Add(TimeSpan.FromTicks(1))), "sin segundos",
    "Fracción de segundo en la hora hasta");

Console.WriteLine("61. Filtros combinados");
Comprobar(SonIds(clases10.BuscarClases(dia: DiaSemana.Lunes, desde: Hora(18)), 2),
    "El día y la hora deben cumplirse en una misma sesión");
Comprobar(clases10.BuscarClases(dia: DiaSemana.Martes, hasta: Hora(8)).Count == 0,
    "No coincide una clase combinando el día de una sesión con la hora de otra");
Comprobar(SonIds(clases10.BuscarClases("funcional", DiaSemana.Martes, Hora(18), Hora(19)), 5),
    "Nombre, día y rango horario combinados");
Comprobar(SonIds(clases10.BuscarClases("spin", DiaSemana.Lunes, Hora(18), Hora(20)), 2),
    "Sin duplicados cuando varias sesiones cumplen los filtros");
Comprobar(SonIds(clases10.BuscarClases(dia: DiaSemana.Lunes, desde: Hora(18), hasta: Hora(19), incluirInactivas: true), 4, 2),
    "Filtros combinados con incluirInactivas");
Comprobar(clases10.BuscarClases("yoga", dia: DiaSemana.Martes).Count == 0 &&
          SonIds(clases10.BuscarClases("yoga", dia: DiaSemana.Miercoles), 1),
    "Nombre y día combinados");

Console.WriteLine("62. Las consultas no modifican los datos");
Comprobar(Huella(rutaClases10) == huellaAntesConsultas10 && Directory.GetFiles(carpeta10).SequenceEqual(archivosAntes10),
    "Después de todas las consultas el JSON no cambia y no se crean archivos");
Comprobar(ReferenceEquals(clases10.ObtenerClasePorId(1), yoga10) && yoga10.Nombre == "Yoga básico" && yoga10.Horarios.Count == 2,
    "La memoria conserva los mismos objetos y datos");
try
{
    ((IList<HorarioClase>)clases10.BuscarClases("yoga")[0].Horarios).Add(lunes18);
    Comprobar(false, "Se esperaba que los horarios fueran de solo lectura");
}
catch (NotSupportedException)
{
    Comprobar(clases10.ObtenerClasePorId(1)!.Horarios.Count == 2, "Los horarios de una clase consultada no se pueden modificar");
}
Comprobar(clases10.ObtenerClasePorId(2)!.CapacidadMaxima == 10,
    "La capacidad consultada es por sesión: no se suma por horarios ni se descuentan cupos");
var clases10Reiniciada = NuevoClaseController(new ClaseRepository(carpeta10));
Comprobar(SonIds(clases10Reiniciada.ObtenerClasesDisponibles(), 6, 7, 5, 2, 1, 3) &&
          SonIds(clases10Reiniciada.BuscarClases(dia: DiaSemana.Lunes, desde: Hora(18), hasta: Hora(19), incluirInactivas: true), 4, 2) &&
          clases10Reiniciada.ObtenerMensajeSinResultados() == "No se encontraron clases con los criterios indicados.",
    "Después de reiniciar las consultas devuelven los mismos resultados");
string carpetaRespaldo10 = Path.Combine(carpeta10, "respaldo");
string rutaRespaldo10 = Path.Combine(carpetaRespaldo10, "clases_gimnasio.json");
new ClaseRepository(carpetaRespaldo10).GuardarClases(clasesFicticias10);
new ClaseRepository(carpetaRespaldo10).GuardarClases(clasesFicticias10);
File.WriteAllText(rutaRespaldo10, "[ dañado");
string huellaBak10 = Huella(rutaRespaldo10 + ".bak");
var repoRespaldo10 = new ClaseRepository(carpetaRespaldo10);
var clasesRespaldo10 = NuevoClaseController(repoRespaldo10);
Comprobar(repoRespaldo10.DatosRecuperadosDelRespaldo && SonIds(clasesRespaldo10.ObtenerClasesDisponibles(), 6, 7, 5, 2, 1, 3) &&
          SonIds(clasesRespaldo10.BuscarClases("yoga", DiaSemana.Lunes), 1),
    "Con datos recuperados del respaldo las consultas funcionan");
Comprobar(File.ReadAllText(rutaRespaldo10) == "[ dañado" && Huella(rutaRespaldo10 + ".bak") == huellaBak10 &&
          Directory.GetFiles(carpetaRespaldo10).Length == 2,
    "Consultar datos del respaldo no intenta guardar ni crea archivos");
Comprobar((File.Exists(rutaClasesReal) ? Huella(rutaClasesReal) : null) == huellaClasesReal,
    "Las consultas no crean ni modifican clases_gimnasio.json en la carpeta real");

// ===================== PBI 1.4.3 =====================
string carpeta11 = Path.Combine(carpeta, "pbi-1-4-3");
string rutaClases11 = Path.Combine(carpeta11, "clases_gimnasio.json");
DateTime fechaAsignacionModelo = fechaModelo.AddDays(1);
static List<HorarioClase> HorariosModelo() => Sesiones((DiaSemana.Lunes, 7, 8));
// Entrenadores ficticios construidos directamente: el hash y la sal son textos de prueba.
Entrenador EntrenadorFicticio(int id, string nombre, TipoEntrenador tipo = TipoEntrenador.InstructorClasesGrupales,
    EstadoCuenta estado = EstadoCuenta.Activo) =>
    new Entrenador(id, $"ID-{id}", nombre, "Prueba", null, Fecha(1990, 1, 1), $"instructor{id}@buddy.com",
        $"instructor{id}", "88881234", "hash-ficticio", "sal-ficticia", tipo, EspecialidadEntrenador.Yoga, null, 3,
        Entrenador.RolEntrenador, estado, fechaModelo);
ClaseGimnasio ClaseConInstructor(int id, string nombre, List<HorarioClase> horarios, int? idInstructor,
    EstadoClase estado = EstadoClase.Activa) =>
    new ClaseGimnasio(id, nombre, "Descripción", horarios, 10, fechaModelo, estado,
        idInstructor, idInstructor == null ? null : fechaAsignacionModelo);
// Bruno se guarda antes que Ana para comprobar el orden por nombre.
new EntrenadorRepository(carpeta11).GuardarEntrenadores(new List<Entrenador> {
    EntrenadorFicticio(2, "Bruno"), EntrenadorFicticio(1, "Ana"), EntrenadorFicticio(3, "Carla"),
    EntrenadorFicticio(4, "Diego", TipoEntrenador.EntrenadorPersonal), EntrenadorFicticio(5, "Elena", estado: EstadoCuenta.Inactivo),
    EntrenadorFicticio(6, "Fabián") });
var entrenadores11 = new EntrenadorController(new EntrenadorRepository(carpeta11), usuariosFicticios);
new ClaseRepository(carpeta11).GuardarClases(new List<ClaseGimnasio> {
    ClaseConInstructor(1, "Spinning", Sesiones((DiaSemana.Lunes, 18, 19), (DiaSemana.Miercoles, 18, 19)), null),
    ClaseConInstructor(2, "Zumba", new List<HorarioClase> { new(DiaSemana.Miercoles, Hora(18, 30), Hora(19, 30)) }, null),
    ClaseConInstructor(3, "Yoga", Sesiones((DiaSemana.Lunes, 19, 20)), null),
    ClaseConInstructor(4, "Pilates", Sesiones((DiaSemana.Lunes, 18, 19)), 1, EstadoClase.Inactiva),
    ClaseConInstructor(5, "Funcional", Sesiones((DiaSemana.Lunes, 18, 19)), null),
    ClaseConInstructor(6, "Crossfit", Sesiones((DiaSemana.Viernes, 7, 8)), null),
    ClaseConInstructor(7, "Baile", Sesiones((DiaSemana.Martes, 10, 11)), 99),
    ClaseConInstructor(8, "Estiramiento", Sesiones((DiaSemana.Jueves, 7, 8)), 5),
    ClaseConInstructor(9, "Aeróbicos", new List<HorarioClase> {
        new(DiaSemana.Martes, Hora(9), Hora(10)), new(DiaSemana.Viernes, Hora(7, 30), Hora(8, 30)) }, null),
    ClaseConInstructor(10, "Box", Sesiones((DiaSemana.Sabado, 9, 10)), null) });
var clases11 = new ClaseController(new ClaseRepository(carpeta11), entrenadores11);
var DescribirClase = (ClaseGimnasio c) => (c.Id, c.Nombre, c.Descripcion, c.CapacidadMaxima, c.FechaCreacion, c.Estado,
    string.Join(";", c.Horarios.Select(h => $"{h.Dia} {h.HoraInicio}-{h.HoraFin}")));

Console.WriteLine("63. Modelo y compatibilidad (PBI 1.4.3)");
Comprobar(ClaseModelo().IdInstructor == null && ClaseModelo().FechaAsignacionInstructor == null,
    "Una clase sin instructor tiene ambos datos en null");
var conInstructor11 = new ClaseGimnasio(1, "M", "D", HorariosModelo(), 10, fechaModelo, EstadoClase.Activa, 3, fechaAsignacionModelo);
Comprobar(conInstructor11.IdInstructor == 3 && conInstructor11.FechaAsignacionInstructor == fechaAsignacionModelo,
    "Una clase con instructor conserva el ID y la fecha de asignación");
DebeFallar(() => new ClaseGimnasio(1, "M", "D", HorariosModelo(), 10, fechaModelo, EstadoClase.Activa, 0, fechaAsignacionModelo),
    "instructor asignado no es válido", "ID de instructor 0");
DebeFallar(() => new ClaseGimnasio(1, "M", "D", HorariosModelo(), 10, fechaModelo, EstadoClase.Activa, -1, fechaAsignacionModelo),
    "instructor asignado no es válido", "ID de instructor negativo");
DebeFallar(() => new ClaseGimnasio(1, "M", "D", HorariosModelo(), 10, fechaModelo, EstadoClase.Activa, 3, null),
    "deben indicarse juntos", "Instructor sin fecha de asignación");
DebeFallar(() => new ClaseGimnasio(1, "M", "D", HorariosModelo(), 10, fechaModelo, EstadoClase.Activa, null, fechaAsignacionModelo),
    "deben indicarse juntos", "Fecha de asignación sin instructor");
DebeFallar(() => new ClaseGimnasio(1, "M", "D", HorariosModelo(), 10, fechaModelo, EstadoClase.Activa, 3, fechaModelo.AddMinutes(-1)),
    "no puede ser anterior a la fecha de creación", "Fecha de asignación anterior a la creación");
Comprobar(new ClaseGimnasio(1, "M", "D", HorariosModelo(), 10, fechaModelo, EstadoClase.Activa, 3, fechaModelo).IdInstructor == 3,
    "Se acepta una fecha de asignación igual a la de creación");
DebeFallar(() => new ClaseController(new ClaseRepository(carpeta11), null!), "entrenadorController",
    "El controlador de entrenadores es obligatorio");
string carpetaJson11 = Path.Combine(carpeta11, "json");
string rutaJson11 = Path.Combine(carpetaJson11, "clases_gimnasio.json");
new ClaseRepository(carpetaJson11).GuardarClases(new List<ClaseGimnasio> { ClaseModelo(1, "Antigua") });
string jsonSinInstructor11 = ReemplazarRegex(File.ReadAllText(rutaJson11),
    @",\s*""IdInstructor"": null,\s*""FechaAsignacionInstructor"": null", "");
File.WriteAllText(rutaJson11, jsonSinInstructor11);
var repoAntiguo11 = new ClaseRepository(carpetaJson11);
ClaseGimnasio? antigua11 = repoAntiguo11.CargarClases().FirstOrDefault();
Comprobar(!jsonSinInstructor11.Contains("Instructor") && !repoAntiguo11.DatosRecuperadosDelRespaldo &&
          antigua11?.IdInstructor == null && antigua11?.FechaAsignacionInstructor == null && antigua11?.Nombre == "Antigua",
    "Un JSON anterior, sin los datos del instructor, se lee con ambos en null");
new ClaseRepository(carpetaJson11).GuardarClases(new List<ClaseGimnasio> { ClaseModelo(1, "Antigua") });
new ClaseRepository(carpetaJson11).GuardarClases(new List<ClaseGimnasio> { ClaseModelo(1, "Antigua") });
string jsonValido11 = File.ReadAllText(rutaJson11);
foreach ((Func<string, string> alterar, string caso) in new (Func<string, string>, string)[] {
    (j => j.Replace("\"IdInstructor\": null", "\"IdInstructor\": 3"), "un instructor sin fecha de asignación"),
    (j => j.Replace("\"FechaAsignacionInstructor\": null", "\"FechaAsignacionInstructor\": \"2026-01-06T09:00:00\""),
        "una fecha de asignación sin instructor"),
    (j => j.Replace("\"IdInstructor\": null", "\"IdInstructor\": 0")
           .Replace("\"FechaAsignacionInstructor\": null", "\"FechaAsignacionInstructor\": \"2026-01-06T09:00:00\""),
        "un ID de instructor 0"),
    (j => j.Replace("\"IdInstructor\": null", "\"IdInstructor\": 3")
           .Replace("\"FechaAsignacionInstructor\": null", "\"FechaAsignacionInstructor\": \"2025-01-01T00:00:00\""),
        "una fecha de asignación anterior a la creación") })
{
    string alterado = alterar(jsonValido11);
    File.WriteAllText(rutaJson11, alterado);
    var repoAlterado11 = new ClaseRepository(carpetaJson11);
    Comprobar(alterado != jsonValido11 && repoAlterado11.CargarClases().Single().IdInstructor == null &&
              repoAlterado11.DatosRecuperadosDelRespaldo,
        $"Un JSON con {caso} se rechaza y se recupera el respaldo");
}

Console.WriteLine("64. Asignación válida");
ClaseGimnasio spinningAntes11 = clases11.ObtenerClasePorId(1)!;
DateTime antesAsignar11 = DateTime.Now;
ClaseGimnasio spinningAna11 = clases11.AsignarInstructor(1, 1);
DateTime despuesAsignar11 = DateTime.Now;
Comprobar(spinningAna11.IdInstructor == 1 && spinningAna11.FechaAsignacionInstructor >= antesAsignar11 &&
          spinningAna11.FechaAsignacionInstructor <= despuesAsignar11,
    "Se asignan el instructor y la fecha actual");
Comprobar(DescribirClase(spinningAna11) == DescribirClase(spinningAntes11),
    "Se conservan el ID, nombre, descripción, capacidad, fecha de creación, estado y todos los horarios");
Comprobar(clases11.ObtenerClasePorId(1) == spinningAna11, "La memoria contiene la clase actualizada");
InstructorAsignado asignadoAna11 = clases11.ObtenerInstructorAsignado(1);
Comprobar(asignadoAna11.Situacion == SituacionInstructor.Habilitado && asignadoAna11.IdInstructor == 1 &&
          asignadoAna11.FechaAsignacion == spinningAna11.FechaAsignacionInstructor &&
          asignadoAna11.Instructor?.NombreCompleto == "Ana Prueba" && asignadoAna11.Instructor.Tipo == TipoEntrenador.InstructorClasesGrupales,
    "ObtenerInstructorAsignado devuelve el instructor habilitado con sus datos públicos");
Comprobar(File.ReadAllText(rutaClases11).Contains("\"IdInstructor\": 1") &&
          new ClaseRepository(carpeta11).CargarClases().First(c => c.Id == 1).IdInstructor == 1,
    "La asignación se guarda en el JSON temporal");
Comprobar(!typeof(DatosInstructor).GetProperties().Any(p => p.Name.Contains("Contrasena")) &&
          !typeof(InstructorAsignado).GetProperties().Any(p => p.Name.Contains("Contrasena")),
    "Los datos devueltos del instructor no incluyen el hash ni la sal de la contraseña");
Comprobar(clases11.AsignarInstructor(5, 2).IdInstructor == 2,
    "Se permite el mismo horario que otra clase cuando el instructor es diferente");
Comprobar(clases11.AsignarInstructor(3, 1).IdInstructor == 1, "Se permiten horarios consecutivos del mismo instructor");
Comprobar(clases11.ObtenerClasePorId(4)!.IdInstructor == 1 && clases11.ObtenerClasePorId(4)!.Estado == EstadoClase.Inactiva,
    "Una clase inactiva del mismo instructor con el mismo horario no bloqueó la asignación");

Console.WriteLine("65. Validaciones de la asignación");
string huellaAntesRechazos11 = Huella(rutaClases11);
DebeFallar(() => clases11.AsignarInstructor(999, 1), "La clase seleccionada no existe", "Clase inexistente");
DebeFallar(() => clases11.AsignarInstructor(4, 2), "no está activa", "Clase inactiva");
DebeFallar(() => clases11.AsignarInstructor(9, null), "Debe seleccionar un instructor", "Instructor sin seleccionar");
DebeFallar(() => clases11.AsignarInstructor(9, 999), "El instructor seleccionado no existe", "Instructor inexistente");
DebeFallar(() => clases11.AsignarInstructor(9, 4), "Solo un instructor de clases grupales", "Entrenador personal");
DebeFallar(() => clases11.AsignarInstructor(9, 5), "no tiene la cuenta activa", "Instructor con la cuenta inactiva");
DebeFallar(() => clases11.AsignarInstructor(1, 1), "ya tiene asignado a este instructor", "El mismo instructor otra vez");
Comprobar(clases11.ObtenerClasePorId(1) == spinningAna11 && Huella(rutaClases11) == huellaAntesRechazos11,
    "Los rechazos no cambian la memoria, el archivo ni la fecha de asignación");

Console.WriteLine("66. Disponibilidad del instructor");
DebeFallar(() => clases11.AsignarInstructor(2, 1), "imparte la clase \"Spinning\"",
    "Se rechaza la superposición con el segundo horario de otra clase del instructor");
Comprobar(clases11.AsignarInstructor(6, 3).IdInstructor == 3, "Se asigna un instructor sin conflictos");
DebeFallar(() => clases11.AsignarInstructor(9, 3), "imparte la clase \"Crossfit\"",
    "Se verifican todos los horarios: el conflicto está en el segundo horario de la clase");
Comprobar(clases11.AsignarInstructor(2, 3).IdInstructor == 3,
    "Una clase que coincide con la de otro instructor se asigna a un instructor libre");

Console.WriteLine("67. Reasignación y retiro");
string huellaAntesReasignar11 = Huella(rutaClases11);
DebeFallar(() => clases11.AsignarInstructor(1, 2), "imparte la clase \"Funcional\"", "Reasignación con conflicto");
Comprobar(clases11.ObtenerClasePorId(1) == spinningAna11 && clases11.ObtenerClasePorId(1)!.IdInstructor == 1 &&
          Huella(rutaClases11) == huellaAntesReasignar11,
    "Una reasignación rechazada conserva el instructor y la fecha anteriores");
ClaseGimnasio funcionalAntes11 = clases11.ObtenerClasePorId(5)!;
ClaseGimnasio funcionalSin11 = clases11.RetirarInstructor(5);
Comprobar(funcionalSin11.IdInstructor == null && funcionalSin11.FechaAsignacionInstructor == null &&
          DescribirClase(funcionalSin11) == DescribirClase(funcionalAntes11) &&
          clases11.ObtenerInstructorAsignado(5).Situacion == SituacionInstructor.SinInstructor,
    "Retirar deja la clase sin instructor y conserva los demás datos");
ClaseGimnasio spinningBruno11 = clases11.AsignarInstructor(1, 2);
Comprobar(spinningBruno11.IdInstructor == 2 && spinningBruno11.FechaAsignacionInstructor >= spinningAna11.FechaAsignacionInstructor &&
          DescribirClase(spinningBruno11) == DescribirClase(spinningAntes11),
    "Retirar libera los horarios y la reasignación cambia el instructor y la fecha, conservando lo demás");
Comprobar(clases11.AsignarInstructor(5, 1).IdInstructor == 1,
    "Al reasignar, el instructor anterior queda libre en esos horarios y se puede asignar después de retirar");
DebeFallar(() => clases11.RetirarInstructor(9), "no tiene un instructor asignado", "Retirar de una clase sin instructor");
DebeFallar(() => clases11.RetirarInstructor(4), "no está activa", "Retirar de una clase inactiva");
DebeFallar(() => clases11.RetirarInstructor(999), "La clase seleccionada no existe", "Retirar de una clase inexistente");

Console.WriteLine("68. Consultas de instructores");
InstructorAsignado sinInstructor11 = clases11.ObtenerInstructorAsignado(9);
Comprobar(sinInstructor11.Situacion == SituacionInstructor.SinInstructor && sinInstructor11.IdInstructor == null &&
          sinInstructor11.FechaAsignacion == null && sinInstructor11.Instructor == null,
    "Clase sin instructor: SinInstructor y datos en null");
InstructorAsignado noRegistrado11 = clases11.ObtenerInstructorAsignado(7);
Comprobar(noRegistrado11.Situacion == SituacionInstructor.NoRegistrado && noRegistrado11.IdInstructor == 99 &&
          noRegistrado11.FechaAsignacion == fechaAsignacionModelo && noRegistrado11.Instructor == null,
    "Clase con un instructor inexistente: NoRegistrado, con el ID guardado");
InstructorAsignado inactivo11 = clases11.ObtenerInstructorAsignado(8);
Comprobar(inactivo11.Situacion == SituacionInstructor.NoCumpleRequisitos && inactivo11.Instructor?.Estado == EstadoCuenta.Inactivo,
    "Instructor asignado con la cuenta inactiva: NoCumpleRequisitos y se informa su estado");
Comprobar(clases11.ObtenerInstructorAsignado(4).Situacion == SituacionInstructor.Habilitado,
    "Se puede consultar el instructor de una clase inactiva");
DebeFallar(() => clases11.ObtenerInstructorAsignado(999), "La clase seleccionada no existe", "Consultar una clase inexistente");
clases11.AsignarInstructor(10, 6);
entrenadores11.ActualizarEntrenador(6, "Fabián", "Prueba", null, Fecha(1990, 1, 1), "instructor6@buddy.com", "instructor6",
    "8888-1234", TipoEntrenador.EntrenadorPersonal, EspecialidadEntrenador.Yoga, null, 3);
InstructorAsignado cambioTipo11 = clases11.ObtenerInstructorAsignado(10);
Comprobar(cambioTipo11.Situacion == SituacionInstructor.NoCumpleRequisitos && cambioTipo11.IdInstructor == 6 &&
          cambioTipo11.Instructor?.Tipo == TipoEntrenador.EntrenadorPersonal && clases11.ObtenerClasePorId(10)!.IdInstructor == 6,
    "Si el instructor cambia de tipo, la asignación se conserva y se informa NoCumpleRequisitos");
DebeFallar(() => clases11.AsignarInstructor(10, 6), "Solo un instructor de clases grupales",
    "Un instructor que cambió de tipo no se puede volver a asignar");
Comprobar(clases11.RetirarInstructor(10).IdInstructor == null, "Se puede retirar un instructor que ya no cumple los requisitos");
string huellaAntesConsultas11 = Huella(rutaClases11);
Comprobar(clases11.ObtenerInstructoresDisponibles(2).Select(i => i.NombreCompleto).SequenceEqual(new[] { "Ana Prueba" }),
    "Disponibles excluye al actual, a quien tiene conflicto, al entrenador personal, al inactivo y al que cambió de tipo");
Comprobar(clases11.ObtenerInstructoresDisponibles(9).Select(i => i.Id).SequenceEqual(new[] { 1, 2 }),
    "Los instructores disponibles se ordenan por nombre completo");
DebeFallar(() => clases11.ObtenerInstructoresDisponibles(4), "no está activa", "Disponibles de una clase inactiva");
DebeFallar(() => clases11.ObtenerInstructoresDisponibles(999), "La clase seleccionada no existe", "Disponibles de una clase inexistente");
Comprobar(SonIds(clases11.BuscarClases(idInstructor: 1), 5, 3) && SonIds(clases11.BuscarClases(incluirInactivas: true, idInstructor: 1), 5, 4, 3),
    "BuscarClases filtra por instructor, con y sin clases inactivas");
Comprobar(SonIds(clases11.BuscarClases(dia: DiaSemana.Lunes, desde: Hora(19), idInstructor: 1), 3),
    "El filtro por instructor se combina con los demás filtros");
Comprobar(clases11.BuscarClases(idInstructor: 999).Count == 0, "Un instructor sin clases devuelve una lista vacía");
DebeFallar(() => clases11.BuscarClases(idInstructor: 0), "instructor seleccionado no es válido", "Filtro por instructor 0");
DebeFallar(() => clases11.BuscarClases(idInstructor: -1), "instructor seleccionado no es válido", "Filtro por instructor negativo");
Comprobar(SonIds(clases11.BuscarClases("spin"), 1) && SonIds(clases11.BuscarClases("zum", DiaSemana.Miercoles), 2),
    "Las llamadas anteriores a BuscarClases siguen funcionando igual");
Comprobar(Huella(rutaClases11) == huellaAntesConsultas11 && clases11.ObtenerClasePorId(1) == spinningBruno11,
    "Las consultas de instructores no modifican la memoria ni el archivo");

Console.WriteLine("69. Persistencia, respaldos y errores de guardado");
var clases11Reiniciada = new ClaseController(new ClaseRepository(carpeta11), entrenadores11);
Comprobar(clases11Reiniciada.ObtenerClasePorId(1)!.IdInstructor == 2 &&
          clases11Reiniciada.ObtenerClasePorId(1)!.FechaAsignacionInstructor == spinningBruno11.FechaAsignacionInstructor &&
          clases11Reiniciada.ObtenerClasePorId(5)!.IdInstructor == 1 && clases11Reiniciada.ObtenerClasePorId(10)!.IdInstructor == null &&
          clases11Reiniciada.ObtenerInstructorAsignado(7).Situacion == SituacionInstructor.NoRegistrado,
    "Después de reiniciar se conservan las asignaciones, sus fechas y las situaciones");
string jsonAntesFallo11 = File.ReadAllText(rutaClases11);
ClaseGimnasio zumbaAntes11 = clases11Reiniciada.ObtenerClasePorId(2)!;
ClaseGimnasio spinningAntesFallo11 = clases11Reiniciada.ObtenerClasePorId(1)!;
File.SetAttributes(rutaClases11, FileAttributes.ReadOnly);
try
{
    foreach ((Action operacion, string caso) in new (Action, string)[] {
        (() => clases11Reiniciada.AsignarInstructor(9, 1), "una asignación"),
        (() => clases11Reiniciada.AsignarInstructor(2, 1), "una reasignación"),
        (() => clases11Reiniciada.RetirarInstructor(1), "un retiro") })
    {
        try
        {
            operacion();
            Comprobar(false, $"Se esperaba un error de escritura en {caso}");
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            Comprobar(clases11Reiniciada.ObtenerClasePorId(9)!.IdInstructor == null &&
                      clases11Reiniciada.ObtenerClasePorId(2) == zumbaAntes11 &&
                      clases11Reiniciada.ObtenerClasePorId(1) == spinningAntesFallo11 &&
                      File.ReadAllText(rutaClases11) == jsonAntesFallo11,
                $"Si falla el guardado en {caso}, se conservan el instructor y la fecha anteriores en memoria y en el JSON");
        }
    }
}
finally
{
    File.SetAttributes(rutaClases11, FileAttributes.Normal);
}
clases11Reiniciada.AsignarInstructor(9, 1);
Comprobar(new ClaseController(new ClaseRepository(carpeta11), entrenadores11).ObtenerClasePorId(9)?.IdInstructor == 1,
    "Después del error se puede reintentar y la asignación persiste");
File.WriteAllText(rutaClases11, "[ dañado");
var repoRespaldo11 = new ClaseRepository(carpeta11);
var clasesRespaldo11 = new ClaseController(repoRespaldo11, entrenadores11);
Comprobar(repoRespaldo11.DatosRecuperadosDelRespaldo && clasesRespaldo11.ObtenerInstructorAsignado(1).IdInstructor == 2 &&
          clasesRespaldo11.ObtenerInstructoresDisponibles(9).Count > 0 && SonIds(clasesRespaldo11.BuscarClases(idInstructor: 2), 1),
    "Con datos recuperados del respaldo las consultas de instructores funcionan");
foreach ((Action operacion, string caso) in new (Action, string)[] {
    (() => clasesRespaldo11.AsignarInstructor(9, 1), "asignar"),
    (() => clasesRespaldo11.RetirarInstructor(1), "retirar") })
{
    try
    {
        operacion();
        Comprobar(false, $"Se esperaba bloqueo de guardado al {caso} con datos del respaldo");
    }
    catch (InvalidOperationException)
    {
        Comprobar(clasesRespaldo11.ObtenerClasePorId(9)!.IdInstructor == null && clasesRespaldo11.ObtenerClasePorId(1)!.IdInstructor == 2 &&
                  File.ReadAllText(rutaClases11) == "[ dañado",
            $"Con datos del respaldo se bloquea {caso} y no cambia la memoria ni el archivo");
    }
}
Comprobar((File.Exists(rutaClasesReal) ? Huella(rutaClasesReal) : null) == huellaClasesReal,
    "La asignación de instructores no crea ni modifica clases_gimnasio.json en la carpeta real");

// Pruebas del PBI 1.5.1 con usuarios ficticios (usuariosPrueba) y una carpeta temporal propia.
string carpeta12 = Path.Combine(carpeta, "pbi-1-5-1");
string rutaMetas12 = Path.Combine(carpeta12, "metas_personales.json");
string rutaMetasReal = Path.Combine(rutaReal, "metas_personales.json");
DateTime creacionMeta12 = hoy.AddDays(-30).AddHours(9);
DateTime actualizacionMeta12 = creacionMeta12.AddDays(1);
// Metas construidas directamente para probar el modelo y sembrar el JSON con fechas pasadas.
MetaPersonal MetaModelo(decimal inicial = 2m, decimal objetivo = 10m, decimal? actual = null, DateTime? limite = null,
    DateTime? actualizacion = null, DateTime? cumplimiento = null, int id = 1, int usuario = 1, string descripcion = "Correr",
    string unidad = "km", DateTime? creacion = null) =>
    new MetaPersonal(id, usuario, descripcion, unidad, inicial, objetivo, actual ?? inicial, limite ?? hoy.AddDays(10),
        creacion ?? creacionMeta12, actualizacion, cumplimiento);
MetaPersonal MetaConValor(decimal inicial, decimal objetivo, decimal actual)
{
    bool alcanzada = MetaModelo(inicial, objetivo).AlcanzaObjetivo(actual);
    return MetaModelo(inicial, objetivo, actual, actualizacion: actualizacionMeta12,
        cumplimiento: alcanzada ? actualizacionMeta12 : null);
}
MetaController NuevoMetaController(string carpetaMetas) =>
    new MetaController(new MetaRepository(carpetaMetas), id => usuariosPrueba.GetValueOrDefault(id));
static bool SonMetas(IEnumerable<MetaPersonal> lista, params int[] ids) => lista.Select(m => m.Id).SequenceEqual(ids);

Console.WriteLine("70. Modelo y JSON de metas personales (PBI 1.5.1)");
var normalizada12 = MetaModelo(descripcion: "  Correr   10   km  ", unidad: " km ", limite: hoy.AddDays(10).AddHours(15));
Comprobar(normalizada12.Descripcion == "Correr 10 km" && normalizada12.UnidadMedida == "km",
    "La descripción y la unidad se guardan sin espacios sobrantes");
Comprobar(normalizada12.FechaLimite == hoy.AddDays(10), "La fecha límite se guarda sin componente de hora");
Comprobar(MetaModelo().Sentido == SentidoMeta.Ascendente && MetaModelo(80m, 70m).Sentido == SentidoMeta.Descendente,
    "El sentido se deduce comparando el objetivo con el valor inicial");
Comprobar(MetaModelo().Estado == EstadoMeta.EnProgreso && MetaModelo().PorcentajeCumplimiento == 0m,
    "Una meta sin actualizaciones está en progreso con 0 %");
DebeFallar(() => MetaModelo(usuario: 0), "pertenecer a un usuario", "Usuario 0 en el modelo");
DebeFallar(() => MetaModelo(descripcion: "   "), "descripción de la meta es obligatoria", "Descripción vacía en el modelo");
DebeFallar(() => MetaModelo(descripcion: new string('a', 201)), "no puede superar 200", "Descripción de 201 caracteres en el modelo");
DebeFallar(() => MetaModelo(unidad: ""), "unidad de medida es obligatoria", "Unidad vacía en el modelo");
DebeFallar(() => MetaModelo(unidad: new string('k', 21)), "no puede superar 20", "Unidad de 21 caracteres en el modelo");
DebeFallar(() => MetaModelo(inicial: -1m), "valor inicial debe estar entre 0 y 1000000", "Valor inicial negativo en el modelo");
DebeFallar(() => MetaModelo(objetivo: 1000000.01m), "valor objetivo debe estar entre", "Valor objetivo mayor al máximo en el modelo");
DebeFallar(() => MetaModelo(actual: 2.001m, actualizacion: actualizacionMeta12), "valor actual admite como máximo 2 decimales",
    "Valor actual con tres decimales en el modelo");
DebeFallar(() => MetaModelo(objetivo: 2m), "distinto del valor inicial", "Objetivo igual al valor inicial en el modelo");
DebeFallar(() => MetaModelo(creacion: default(DateTime)), "fecha de creación es obligatoria", "Fecha de creación sin definir");
DebeFallar(() => MetaModelo(limite: creacionMeta12.AddDays(-1)), "fecha límite no puede ser anterior",
    "Fecha límite anterior al día de creación");
Comprobar(MetaModelo(limite: creacionMeta12.Date).FechaLimite == creacionMeta12.Date,
    "Se acepta una fecha límite igual al día de creación");
DebeFallar(() => MetaModelo(actual: 5m), "conservar su valor inicial", "Valor actual distinto del inicial sin actualizaciones");
DebeFallar(() => MetaModelo(actual: 5m, actualizacion: creacionMeta12.AddMinutes(-1)), "actualización no puede ser anterior",
    "Actualización anterior a la creación");
DebeFallar(() => MetaModelo(actual: 5m, limite: hoy, actualizacion: hoy.AddDays(1)), "posterior a la fecha límite",
    "Actualización posterior al día de la fecha límite");
Comprobar(MetaModelo(actual: 5m, limite: hoy, actualizacion: hoy.AddHours(23).AddMinutes(59)).ValorActual == 5m,
    "Se acepta una actualización al final del día de la fecha límite");
DebeFallar(() => MetaModelo(actual: 10m, actualizacion: actualizacionMeta12), "no coincide con el valor alcanzado",
    "Objetivo alcanzado sin fecha de cumplimiento");
DebeFallar(() => MetaModelo(actual: 5m, actualizacion: actualizacionMeta12, cumplimiento: actualizacionMeta12),
    "no coincide con el valor alcanzado", "Fecha de cumplimiento sin alcanzar el objetivo");
DebeFallar(() => MetaModelo(actual: 10m, actualizacion: actualizacionMeta12, cumplimiento: actualizacionMeta12.AddHours(1)),
    "coincidir con la última actualización", "Fecha de cumplimiento distinta de la última actualización");
Comprobar(MetaModelo(0m, 1000000m).ValorObjetivo == 1000000m && MetaModelo(0.01m, 999999.99m).ValorInicial == 0.01m,
    "Se aceptan los valores límite y dos decimales");
string carpetaJson12 = Path.Combine(carpeta12, "json");
string rutaJson12 = Path.Combine(carpetaJson12, "metas_personales.json");
var metaJson12 = MetaModelo(1.5m, 10.25m, 4.75m, actualizacion: actualizacionMeta12);
new MetaRepository(carpetaJson12).GuardarMetas(new List<MetaPersonal> { metaJson12 });
new MetaRepository(carpetaJson12).GuardarMetas(new List<MetaPersonal> { metaJson12 });
string jsonValido12 = File.ReadAllText(rutaJson12);
Comprobar(!jsonValido12.Contains("Sentido") && !jsonValido12.Contains("Porcentaje") && !jsonValido12.Contains("\"Estado\"") &&
          jsonValido12.Contains("\"ValorActual\": 4.75"),
    "Las propiedades calculadas (sentido, porcentaje y estado) no se almacenan en el JSON");
MetaPersonal? leida12 = new MetaRepository(carpetaJson12).CargarMetas().FirstOrDefault();
Comprobar(leida12 != null && leida12.ValorInicial == 1.5m && leida12.ValorObjetivo == 10.25m && leida12.ValorActual == 4.75m &&
          leida12.FechaCreacion == creacionMeta12 && leida12.FechaUltimaActualizacion == actualizacionMeta12 &&
          leida12.PorcentajeCumplimiento == 37.1m,
    "El JSON conserva los valores decimales y las fechas");
foreach ((Func<string, string> alterar, string caso) in new (Func<string, string>, string)[] {
    (j => j.Replace("\"IdUsuario\": 1", "\"IdUsuario\": 0"), "un usuario 0"),
    (j => j.Replace("\"ValorObjetivo\": 10.25", "\"ValorObjetivo\": 1.5"), "el objetivo igual al valor inicial"),
    (j => j.Replace("\"ValorActual\": 4.75", "\"ValorActual\": 4.755"), "un valor con tres decimales"),
    (j => j.Replace("\"ValorObjetivo\": 10.25", "\"ValorObjetivo\": 1000001"), "un valor fuera de rango"),
    (j => ReemplazarRegex(j, "\"FechaUltimaActualizacion\": \"[^\"]+\"",
        "\"FechaUltimaActualizacion\": null"), "un valor actual distinto del inicial sin actualizaciones"),
    (j => ReemplazarRegex(j, "\"FechaUltimaActualizacion\": \"[^\"]+\"",
        $"\"FechaUltimaActualizacion\": \"{hoy.AddDays(11):s}\""), "una actualización posterior a la fecha límite"),
    (j => j.Replace("\"FechaCumplimiento\": null", $"\"FechaCumplimiento\": \"{actualizacionMeta12:s}\""),
        "una fecha de cumplimiento sin alcanzar el objetivo"),
    (j => j.Replace("\"ValorActual\": 4.75", "\"ValorActual\": 10.25"), "el objetivo alcanzado sin fecha de cumplimiento"),
    (j => j.Replace("\"ValorActual\": 4.75", "\"ValorActual\": 10.25")
           .Replace("\"FechaCumplimiento\": null", $"\"FechaCumplimiento\": \"{actualizacionMeta12.AddHours(1):s}\""),
        "una fecha de cumplimiento distinta de la última actualización") })
{
    string alterado12 = alterar(jsonValido12);
    File.WriteAllText(rutaJson12, alterado12);
    var repoAlterado12 = new MetaRepository(carpetaJson12);
    List<MetaPersonal> recuperadas12 = repoAlterado12.CargarMetas();
    Comprobar(alterado12 != jsonValido12 && repoAlterado12.DatosRecuperadosDelRespaldo &&
              recuperadas12.Count == 1 && recuperadas12[0].ValorActual == 4.75m,
        $"Un JSON con {caso} se rechaza y se recuperan las metas del respaldo");
}

Console.WriteLine("71. Registro válido de metas");
DebeFallar(() => new MetaController(null!, id => usuariosPrueba.GetValueOrDefault(id)), "repositorio",
    "El repositorio de metas es obligatorio");
DebeFallar(() => new MetaController(new MetaRepository(carpeta12), null!), "buscarUsuario",
    "La búsqueda de usuarios es obligatoria");
DebeFallar(() => new MetaController((UsuarioController)null!), "usuarioController",
    "El controlador de usuarios es obligatorio");
var metas12 = NuevoMetaController(carpeta12);
MetaPersonal correr12 = metas12.RegistrarMeta(1, "  Correr   10   km ", " km ", 2m, 10m, hoy.AddDays(30).AddHours(18));
Comprobar(correr12.Id == 1 && correr12.IdUsuario == 1 && correr12.Descripcion == "Correr 10 km" && correr12.UnidadMedida == "km",
    "La primera meta recibe el ID 1 con la descripción y la unidad normalizadas");
Comprobar(correr12.ValorActual == 2m && correr12.FechaUltimaActualizacion == null && correr12.FechaCumplimiento == null &&
          correr12.Estado == EstadoMeta.EnProgreso && correr12.PorcentajeCumplimiento == 0m,
    "Una meta nueva empieza en progreso, con el valor inicial y sin actualizaciones");
Comprobar(correr12.FechaLimite == hoy.AddDays(30) && correr12.FechaCreacion.Date == hoy,
    "La fecha límite se guarda sin hora y la fecha de creación es la actual");
MetaPersonal peso12 = metas12.RegistrarMeta(1, "Bajar de peso", "kg", 80m, 70m, hoy.AddDays(60));
Comprobar(peso12.Id == 2 && peso12.Sentido == SentidoMeta.Descendente, "Se registra una meta descendente con el ID siguiente");
MetaPersonal otroUsuario12 = metas12.RegistrarMeta(2, "correr 10 KM", "km", 0m, 10m, hoy.AddDays(1).AddHours(1));
Comprobar(otroUsuario12.Id == 3 && otroUsuario12.FechaLimite == hoy.AddDays(1),
    "Otro usuario puede registrar la misma descripción y la fecha límite de mañana es válida");
MetaPersonal plazoMaximo12 = metas12.RegistrarMeta(2, "Plancha", "segundos", 30m, 120m, hoy.AddYears(2).AddHours(23));
Comprobar(plazoMaximo12.FechaLimite == hoy.AddYears(2),
    "Se acepta una fecha límite exactamente 2 años después de hoy, sin importar la hora");
Comprobar(File.Exists(rutaMetas12), "Las metas se guardan en metas_personales.json de la carpeta temporal");
metas12 = NuevoMetaController(carpeta12);
MetaPersonal? correrReiniciada12 = metas12.ObtenerMetaPorId(1);
Comprobar(correrReiniciada12 != null && correrReiniciada12.Descripcion == correr12.Descripcion &&
          correrReiniciada12.ValorInicial == 2m && correrReiniciada12.ValorObjetivo == 10m &&
          correrReiniciada12.FechaLimite == correr12.FechaLimite && correrReiniciada12.FechaCreacion == correr12.FechaCreacion &&
          metas12.ObtenerMetaPorId(4)?.ValorInicial == 30m,
    "Después de reiniciar se conservan las metas registradas");
MetaPersonal abdominales12 = metas12.RegistrarMeta(1, "Abdominales", "repeticiones", 10m, 50m, hoy.AddDays(20));
Comprobar(abdominales12.Id == 5, "Después de reiniciar el ID continúa desde el mayor guardado");

Console.WriteLine("72. Validaciones del registro de metas");
MetaPersonal Registrar12(int? usuario = 1, string descripcion = "Nadar", string unidad = "m", decimal inicial = 0m,
    decimal objetivo = 500m, DateTime? limite = null) =>
    metas12.RegistrarMeta(usuario, descripcion, unidad, inicial, objetivo, limite ?? hoy.AddDays(20));
string huellaAntesRechazos12 = Huella(rutaMetas12);
DebeFallar(() => Registrar12(usuario: null), "Debe seleccionar un usuario", "Usuario sin seleccionar");
DebeFallar(() => Registrar12(usuario: 0), "usuario seleccionado no es válido", "Usuario con ID 0");
DebeFallar(() => Registrar12(usuario: -3), "usuario seleccionado no es válido", "Usuario con ID negativo");
DebeFallar(() => Registrar12(usuario: 99), "usuario seleccionado no existe", "Usuario inexistente");
DebeFallar(() => Registrar12(limite: hoy.AddHours(23).AddMinutes(59)), "posterior a hoy",
    "Fecha límite de hoy, aunque tenga una hora posterior");
DebeFallar(() => Registrar12(limite: hoy.AddDays(-1)), "posterior a hoy", "Fecha límite pasada");
DebeFallar(() => Registrar12(limite: hoy.AddYears(2).AddDays(1)), "no puede superar 2 años", "Fecha límite mayor a 2 años");
DebeFallar(() => Registrar12(descripcion: "   "), "descripción de la meta es obligatoria", "Descripción vacía");
DebeFallar(() => Registrar12(descripcion: null!), "descripción de la meta es obligatoria", "Descripción null");
DebeFallar(() => Registrar12(descripcion: new string('a', 201)), "no puede superar 200", "Descripción de 201 caracteres");
DebeFallar(() => Registrar12(unidad: " "), "unidad de medida es obligatoria", "Unidad vacía");
DebeFallar(() => Registrar12(unidad: new string('k', 21)), "no puede superar 20", "Unidad de 21 caracteres");
DebeFallar(() => Registrar12(inicial: -0.01m), "valor inicial debe estar entre", "Valor inicial negativo");
DebeFallar(() => Registrar12(objetivo: 1000000.01m), "valor objetivo debe estar entre", "Valor objetivo mayor al máximo");
DebeFallar(() => Registrar12(inicial: 1.234m), "valor inicial admite como máximo 2 decimales", "Valor inicial con tres decimales");
DebeFallar(() => Registrar12(inicial: 500m), "distinto del valor inicial", "Objetivo igual al valor inicial");
DebeFallar(() => Registrar12(descripcion: "  CORRER   10 km "), "ya tiene una meta en progreso",
    "Descripción duplicada con otras mayúsculas y espacios adicionales");
DebeFallar(() => Registrar12(usuario: null, descripcion: ""), "Debe seleccionar un usuario",
    "El usuario se valida antes que la descripción");
DebeFallar(() => Registrar12(descripcion: "", limite: hoy), "posterior a hoy", "La fecha límite se valida antes que la descripción");
DebeFallar(() => Registrar12(descripcion: "", inicial: -1m), "descripción de la meta es obligatoria",
    "La descripción se valida antes que los valores");
DebeFallar(() => Registrar12(descripcion: "Correr 10 km", inicial: -1m), "valor inicial",
    "Los valores se validan antes que el duplicado");
Comprobar(Huella(rutaMetas12) == huellaAntesRechazos12 && metas12.ObtenerMetasPorUsuario(1).Count == 3,
    "Los registros rechazados no modifican la memoria ni el archivo");
MetaPersonal tilde12 = Registrar12(descripcion: "Abdóminales");
Comprobar(tilde12.Id == 6, "Una descripción que solo difiere en las tildes se permite y los rechazos no consumen IDs");

Console.WriteLine("73. Porcentaje de cumplimiento");
Comprobar(MetaConValor(2m, 10m, 6m).PorcentajeCumplimiento == 50m, "Ascendente: de 2 a 10 km con 6 km da 50 %");
Comprobar(MetaConValor(80m, 70m, 75m).PorcentajeCumplimiento == 50m, "Descendente: de 80 a 70 kg con 75 kg da 50 %");
Comprobar(MetaConValor(5m, 10m, 3m).PorcentajeCumplimiento == 0m, "Un retroceso por debajo del inicial en una meta ascendente da 0 %");
Comprobar(MetaConValor(80m, 70m, 82m).PorcentajeCumplimiento == 0m, "Un retroceso por encima del inicial en una meta descendente da 0 %");
Comprobar(MetaConValor(0m, 3m, 1m).PorcentajeCumplimiento == 33.3m &&
          MetaConValor(1000000m, 0m, 999999.99m).PorcentajeCumplimiento == 0m,
    "El porcentaje se trunca a un decimal");
Comprobar(MetaConValor(0m, 10000m, 9999.99m).PorcentajeCumplimiento == 99.9m &&
          MetaConValor(100m, 0m, 0.01m).PorcentajeCumplimiento == 99.9m,
    "Una meta casi cumplida muestra 99,9 % y no 100 %");
MetaPersonal exactaAsc12 = MetaConValor(2m, 10m, 10m), exactaDesc12 = MetaConValor(80m, 70m, 70m);
Comprobar(exactaAsc12.PorcentajeCumplimiento == 100m && exactaDesc12.PorcentajeCumplimiento == 100m &&
          exactaAsc12.Estado == EstadoMeta.Cumplida && exactaDesc12.Estado == EstadoMeta.Cumplida,
    "Alcanzar exactamente el objetivo da 100 % en ambos sentidos");
MetaPersonal superadaAsc12 = MetaConValor(2m, 10m, 12m), superadaDesc12 = MetaConValor(80m, 70m, 68m);
Comprobar(superadaAsc12.PorcentajeCumplimiento == 100m && superadaAsc12.ValorActual == 12m &&
          superadaDesc12.PorcentajeCumplimiento == 100m && superadaDesc12.ValorActual == 68m,
    "Superar el objetivo conserva el valor real y limita el porcentaje a 100 %");

Console.WriteLine("74. Actualización del progreso y cumplimiento");
MetaPersonal avance12 = metas12.ActualizarProgreso(1, 6m);
Comprobar(avance12.ValorActual == 6m && avance12.PorcentajeCumplimiento == 50m && avance12.Estado == EstadoMeta.EnProgreso &&
          avance12.FechaUltimaActualizacion?.Date == hoy && avance12.FechaCumplimiento == null,
    "Un avance actualiza el valor, el porcentaje y la fecha de actualización");
MetaPersonal retroceso12 = metas12.ActualizarProgreso(1, 4m);
Comprobar(retroceso12.ValorActual == 4m && retroceso12.PorcentajeCumplimiento == 25m && retroceso12.Estado == EstadoMeta.EnProgreso,
    "Se permite un retroceso mientras la meta está en progreso");
MetaPersonal mismoValor12 = metas12.ActualizarProgreso(1, 4m);
Comprobar(mismoValor12.PorcentajeCumplimiento == retroceso12.PorcentajeCumplimiento &&
          mismoValor12.FechaUltimaActualizacion > retroceso12.FechaUltimaActualizacion,
    "Actualizar con el mismo valor conserva el porcentaje y actualiza la fecha");
Comprobar(mismoValor12.ValorInicial == 2m && mismoValor12.ValorObjetivo == 10m && mismoValor12.IdUsuario == 1 &&
          mismoValor12.Descripcion == correr12.Descripcion && mismoValor12.UnidadMedida == "km" &&
          mismoValor12.FechaLimite == correr12.FechaLimite && mismoValor12.FechaCreacion == correr12.FechaCreacion,
    "Las actualizaciones no cambian el valor inicial, el objetivo ni los demás datos");
string huellaAntesActualizar12 = Huella(rutaMetas12);
DebeFallar(() => metas12.ActualizarProgreso(0, 5m), "meta seleccionada no es válida", "Actualizar con ID 0");
DebeFallar(() => metas12.ActualizarProgreso(-1, 5m), "meta seleccionada no es válida", "Actualizar con ID negativo");
DebeFallar(() => metas12.ActualizarProgreso(999, 5m), "meta seleccionada no existe", "Actualizar una meta inexistente");
DebeFallar(() => metas12.ActualizarProgreso(1, -1m), "valor actual debe estar entre", "Valor actual negativo");
DebeFallar(() => metas12.ActualizarProgreso(1, 5.555m), "valor actual admite como máximo 2 decimales", "Valor actual con tres decimales");
Comprobar(metas12.ObtenerMetaPorId(1) == mismoValor12 && Huella(rutaMetas12) == huellaAntesActualizar12,
    "Las actualizaciones rechazadas no modifican la memoria ni el archivo");
MetaPersonal superada12 = metas12.ActualizarProgreso(1, 12m);
Comprobar(superada12.ValorActual == 12m && superada12.PorcentajeCumplimiento == 100m && superada12.Estado == EstadoMeta.Cumplida &&
          superada12.FechaCumplimiento != null && superada12.FechaCumplimiento == superada12.FechaUltimaActualizacion,
    "Superar el objetivo cumple la meta, conserva el valor real y la fecha de cumplimiento coincide con la actualización");
MetaPersonal pesoCumplido12 = metas12.ActualizarProgreso(2, 70m);
Comprobar(pesoCumplido12.Estado == EstadoMeta.Cumplida && pesoCumplido12.PorcentajeCumplimiento == 100m,
    "Una meta descendente se cumple al llegar exactamente al objetivo");
string huellaCumplida12 = Huella(rutaMetas12);
DebeFallar(() => metas12.ActualizarProgreso(1, 5m), "ya fue cumplida", "Una meta cumplida no admite retrocesos");
DebeFallar(() => metas12.ActualizarProgreso(1, 20m), "ya fue cumplida", "Una meta cumplida no admite avances");
DebeFallar(() => metas12.ActualizarProgreso(1, -1m), "ya fue cumplida", "El estado se valida antes que el valor");
Comprobar(metas12.ObtenerMetaPorId(1) == superada12 && Huella(rutaMetas12) == huellaCumplida12,
    "Los rechazos sobre una meta cumplida no modifican la memoria ni el archivo");
MetaPersonal? recargadaCumplida12 = NuevoMetaController(carpeta12).ObtenerMetaPorId(1);
Comprobar(recargadaCumplida12 != null && recargadaCumplida12.Estado == EstadoMeta.Cumplida && recargadaCumplida12.ValorActual == 12m &&
          recargadaCumplida12.FechaCumplimiento == superada12.FechaCumplimiento,
    "La meta cumplida persiste después de reiniciar");
MetaPersonal correrNueva12 = metas12.RegistrarMeta(1, "correr 10 km", "km", 4m, 15m, hoy.AddDays(40));
Comprobar(correrNueva12.Id == 7 && correrNueva12.Estado == EstadoMeta.EnProgreso,
    "Se puede registrar otra vez una descripción cuya meta anterior está cumplida");
DebeFallar(() => metas12.RegistrarMeta(1, "CORRER 10 KM", "km", 0m, 5m, hoy.AddDays(10)), "ya tiene una meta en progreso",
    "La nueva meta en progreso vuelve a bloquear la descripción");

Console.WriteLine("75. Vencimiento y fecha límite");
MetaPersonal venceHoy12 = MetaModelo(limite: hoy);
Comprobar(venceHoy12.CalcularEstado(hoy.AddDays(-1)) == EstadoMeta.EnProgreso &&
          venceHoy12.CalcularEstado(hoy.AddHours(23).AddMinutes(59)) == EstadoMeta.EnProgreso,
    "Antes y durante el día de la fecha límite la meta sigue en progreso");
Comprobar(venceHoy12.CalcularEstado(hoy.AddDays(1)) == EstadoMeta.Vencida, "Al día siguiente de la fecha límite la meta está vencida");
DateTime cumplimientoPasado12 = hoy.AddDays(-6).AddHours(8);
MetaPersonal cumplidaPasada12 = MetaModelo(0m, 10m, 10m, limite: hoy.AddDays(-5), actualizacion: cumplimientoPasado12,
    cumplimiento: cumplimientoPasado12, id: 4, descripcion: "Cumplida antes");
Comprobar(cumplidaPasada12.Estado == EstadoMeta.Cumplida && cumplidaPasada12.CalcularEstado(hoy.AddYears(1)) == EstadoMeta.Cumplida,
    "Una meta cumplida nunca pasa a vencida");
string carpetaVence12 = Path.Combine(carpeta12, "vencimiento");
string rutaVence12 = Path.Combine(carpetaVence12, "metas_personales.json");
new MetaRepository(carpetaVence12).GuardarMetas(new List<MetaPersonal> {
    MetaModelo(0m, 10m, id: 1, descripcion: "Vence hoy", limite: hoy),
    MetaModelo(0m, 10m, id: 2, descripcion: "Se cumple hoy", limite: hoy),
    MetaModelo(0m, 10m, 4m, id: 3, descripcion: "Vencida", limite: hoy.AddDays(-1), actualizacion: hoy.AddDays(-10)),
    cumplidaPasada12,
    MetaModelo(0m, 5m, id: 5, usuario: 2, descripcion: "Vencida", limite: hoy.AddDays(-1)) });
var vence12 = NuevoMetaController(carpetaVence12);
MetaPersonal ultimoDia12 = vence12.ActualizarProgreso(1, 5m);
Comprobar(ultimoDia12.ValorActual == 5m && ultimoDia12.Estado == EstadoMeta.EnProgreso && ultimoDia12.FechaUltimaActualizacion?.Date == hoy,
    "El mismo día de la fecha límite se puede actualizar el progreso");
MetaPersonal cumpleHoy12 = vence12.ActualizarProgreso(2, 10m);
Comprobar(cumpleHoy12.Estado == EstadoMeta.Cumplida && cumpleHoy12.FechaCumplimiento?.Date == hoy,
    "Alcanzar el objetivo el mismo día de la fecha límite cumple la meta");
MetaPersonal vencidaAntes12 = vence12.ObtenerMetaPorId(3)!;
DebeFallar(() => vence12.ActualizarProgreso(3, 6m), "ya venció", "Una meta vencida no admite actualizaciones");
DebeFallar(() => vence12.ActualizarProgreso(3, 10m), "ya venció", "Una meta vencida no se cumple aunque se alcance el objetivo");
Comprobar(vence12.ObtenerMetaPorId(3) == vencidaAntes12 && vencidaAntes12.Estado == EstadoMeta.Vencida && vencidaAntes12.ValorActual == 4m,
    "La meta vencida conserva su valor");
DebeFallar(() => vence12.ActualizarProgreso(4, 3m), "ya fue cumplida", "Una meta cumplida con la fecha límite pasada sigue cumplida");
MetaPersonal otraVez12 = vence12.RegistrarMeta(1, "VENCIDA", "km", 0m, 10m, hoy.AddDays(20));
Comprobar(otraVez12.Id == 6 && otraVez12.Descripcion == "VENCIDA",
    "Se puede registrar otra vez una descripción cuya meta anterior venció");
var vence12Reiniciado = NuevoMetaController(carpetaVence12);
Comprobar(vence12Reiniciado.ObtenerMetaPorId(1)?.ValorActual == 5m && vence12Reiniciado.ObtenerMetaPorId(2)?.Estado == EstadoMeta.Cumplida,
    "Las actualizaciones del último día persisten después de reiniciar");

Console.WriteLine("76. Consultas de metas");
string huellaAntesConsultas12 = Huella(rutaVence12);
Comprobar(SonMetas(vence12.ObtenerMetasPorUsuario(1), 4, 3, 1, 2, 6),
    "Las metas de un usuario se ordenan por fecha límite y luego por ID");
Comprobar(SonMetas(vence12.ObtenerMetasPorUsuario(1, EstadoMeta.EnProgreso), 1, 6), "Filtro de metas en progreso");
Comprobar(SonMetas(vence12.ObtenerMetasPorUsuario(1, EstadoMeta.Cumplida), 4, 2), "Filtro de metas cumplidas");
Comprobar(SonMetas(vence12.ObtenerMetasPorUsuario(1, EstadoMeta.Vencida), 3), "Filtro de metas vencidas");
Comprobar(SonMetas(vence12.ObtenerMetasPorUsuario(2), 5) && vence12.ObtenerMetasPorUsuario(2, EstadoMeta.Cumplida).Count == 0,
    "Cada usuario solo obtiene sus metas y un filtro sin coincidencias da una lista vacía");
Comprobar(vence12.ObtenerMetasPorUsuario(99).Count == 0, "Un usuario sin metas da una lista vacía");
DebeFallar(() => vence12.ObtenerMetasPorUsuario(0), "usuario seleccionado no es válido", "Consultar metas del usuario 0");
DebeFallar(() => vence12.ObtenerMetasPorUsuario(-2), "usuario seleccionado no es válido", "Consultar metas de un usuario negativo");
DebeFallar(() => vence12.ObtenerMetasPorUsuario(1, (EstadoMeta)99), "estado seleccionado no es válido",
    "Consultar con un estado no definido");
Comprobar(vence12.ObtenerMetaPorId(999) == null, "Una meta inexistente da null");
DebeFallar(() => vence12.ObtenerMetaPorId(0), "meta seleccionada no es válida", "Consultar la meta 0");
DebeFallar(() => vence12.ObtenerMetaPorId(-5), "meta seleccionada no es válida", "Consultar una meta con ID negativo");
List<MetaPersonal> copia12 = vence12.ObtenerMetasPorUsuario(1);
copia12.Clear();
Comprobar(vence12.ObtenerMetasPorUsuario(1).Count == 5 && Huella(rutaVence12) == huellaAntesConsultas12,
    "Modificar la lista devuelta no altera los datos y las consultas no modifican el archivo");

Console.WriteLine("77. Persistencia, respaldos y errores de guardado de metas");
MetaPersonal sentadillas12 = metas12.ActualizarProgreso(
    metas12.RegistrarMeta(2, "Sentadillas", "repeticiones", 0m, 100m, hoy.AddDays(15)).Id, 40m);
string jsonAntesFallo12 = File.ReadAllText(rutaMetas12);
File.SetAttributes(rutaMetas12, FileAttributes.ReadOnly);
try
{
    foreach ((Action operacion, string caso) in new (Action, string)[] {
        (() => metas12.RegistrarMeta(2, "Flexiones", "repeticiones", 0m, 50m, hoy.AddDays(15)), "un registro"),
        (() => metas12.ActualizarProgreso(sentadillas12.Id, 100m), "una actualización que alcanza el objetivo") })
    {
        try
        {
            operacion();
            Comprobar(false, $"Se esperaba un error de escritura en {caso}");
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            MetaPersonal? enMemoria12 = metas12.ObtenerMetaPorId(sentadillas12.Id);
            Comprobar(enMemoria12 != null && enMemoria12 == sentadillas12 && enMemoria12.ValorActual == 40m &&
                      enMemoria12.Estado == EstadoMeta.EnProgreso && enMemoria12.FechaCumplimiento == null &&
                      SonMetas(metas12.ObtenerMetasPorUsuario(2), 3, 8, 4) && File.ReadAllText(rutaMetas12) == jsonAntesFallo12,
                $"Si falla el guardado en {caso}, no cambian el valor, el estado ni la fecha de cumplimiento en memoria ni en el JSON");
        }
    }
}
finally
{
    File.SetAttributes(rutaMetas12, FileAttributes.Normal);
}
MetaPersonal flexiones12 = metas12.RegistrarMeta(2, "Flexiones", "repeticiones", 0m, 50m, hoy.AddDays(15));
MetaPersonal sentadillasCumplida12 = metas12.ActualizarProgreso(sentadillas12.Id, 100m);
var metas12Reiniciado = NuevoMetaController(carpeta12);
Comprobar(flexiones12.Id == 9 && metas12Reiniciado.ObtenerMetaPorId(9) != null &&
          metas12Reiniciado.ObtenerMetaPorId(8)?.Estado == EstadoMeta.Cumplida &&
          metas12Reiniciado.ObtenerMetaPorId(8)?.FechaCumplimiento == sentadillasCumplida12.FechaCumplimiento,
    "Después del error se puede reintentar, el ID no se consumió y los cambios persisten");
File.WriteAllText(rutaMetas12, "[ dañado");
var repoRespaldo12 = new MetaRepository(carpeta12);
var metasRespaldo12 = new MetaController(repoRespaldo12, id => usuariosPrueba.GetValueOrDefault(id));
Comprobar(repoRespaldo12.DatosRecuperadosDelRespaldo && metasRespaldo12.ObtenerMetaPorId(9) != null &&
          metasRespaldo12.ObtenerMetasPorUsuario(1).Count > 0,
    "Con datos recuperados del respaldo las consultas de metas funcionan");
int cantidadRespaldo12 = metasRespaldo12.ObtenerMetasPorUsuario(2).Count;
MetaPersonal sentadillasRespaldo12 = metasRespaldo12.ObtenerMetaPorId(sentadillas12.Id)!;
foreach ((Action operacion, string caso) in new (Action, string)[] {
    (() => metasRespaldo12.RegistrarMeta(2, "Burpees", "repeticiones", 0m, 30m, hoy.AddDays(10)), "registrar"),
    (() => metasRespaldo12.ActualizarProgreso(sentadillas12.Id, 100m), "actualizar") })
{
    try
    {
        operacion();
        Comprobar(false, $"Se esperaba bloqueo de guardado al {caso} con datos del respaldo");
    }
    catch (InvalidOperationException)
    {
        Comprobar(metasRespaldo12.ObtenerMetasPorUsuario(2).Count == cantidadRespaldo12 &&
                  metasRespaldo12.ObtenerMetaPorId(sentadillas12.Id) == sentadillasRespaldo12 &&
                  File.ReadAllText(rutaMetas12) == "[ dañado",
            $"Con datos del respaldo se bloquea {caso} y no cambia la memoria ni el archivo");
    }
}
Comprobar(!File.Exists(rutaMetasReal), "Las metas no crean metas_personales.json en la carpeta real");

// Pruebas del PBI 1.5.2: insignias por logros, con metas ficticias en una carpeta temporal propia.
string carpeta13 = Path.Combine(carpeta, "pbi-1-5-2");
DateTime logro13 = hoy.AddDays(-3).AddHours(10);
void DebeFallarOperacion(Action accion, string fragmentoMensaje, string descripcion)
{
    try
    {
        accion();
        Comprobar(false, $"{descripcion} (no lanzó excepción)");
    }
    catch (InvalidOperationException ex)
    {
        Comprobar(ex.Message.Contains(fragmentoMensaje, StringComparison.OrdinalIgnoreCase), $"{descripcion} -> \"{ex.Message}\"");
    }
}
static Insignia NuevaInsignia(int id = 9, string nombre = "Prueba", string descripcion = "Descripción", string mensaje = "Mensaje",
    TipoInsignia tipo = TipoInsignia.Logro, CondicionInsignia condicion = CondicionInsignia.MetasCumplidas, int umbral = 1) =>
    new Insignia(id, nombre, descripcion, mensaje, tipo, condicion, umbral);
static Insignia Catalogo13(int id) => CatalogoInsignias.ObtenerPorId(id)!;
// Meta cumplida construida directamente: la fecha de cumplimiento coincide con la última actualización.
static MetaPersonal MetaCumplida13(int id, DateTime creacion, DateTime cumplimiento, DateTime limite, decimal inicial = 0m,
    decimal objetivo = 10m, decimal? actual = null, int usuario = 1) =>
    new MetaPersonal(id, usuario, $"Meta {id}", "km", inicial, objetivo, actual ?? objetivo, limite, creacion,
        cumplimiento, cumplimiento);
// Diez metas cumplidas en el pasado: la 3 superó su objetivo y la 6 se cumplió en la primera mitad de su plazo.
// La 4 y la 6 se cumplieron en el mismo momento, así que el orden entre ellas lo decide el ID.
DateTime base13 = hoy.AddDays(-100).AddHours(9);
MetaPersonal Retro13(int id)
{
    DateTime creacion = base13.AddDays(3 * id);
    DateTime cumplimiento = creacion.Date.AddDays(id == 6 ? 2 : 8).AddHours(12);
    return MetaCumplida13(id, creacion, cumplimiento, creacion.Date.AddDays(10), actual: id == 3 ? 12m : null);
}

Console.WriteLine("78. Catálogo e insignias (PBI 1.5.2)");
Comprobar(CatalogoInsignias.ObtenerPorTipo(TipoInsignia.Logro).Select(i => i.Id).SequenceEqual(new[] { 1, 2, 3, 4, 5 }) &&
          new[] { CatalogoInsignias.PrimerLogro, CatalogoInsignias.Constancia, CatalogoInsignias.SuperacionPersonal,
              CatalogoInsignias.ObjetivoSuperado, CatalogoInsignias.AntesDeTiempo }.SequenceEqual(new[] { 1, 2, 3, 4, 5 }),
    "El catálogo tiene las cinco insignias por logros con los identificadores fijos del 1 al 5");
Comprobar(CatalogoInsignias.Todas.Select(i => i.Id).Distinct().Count() == CatalogoInsignias.Todas.Count,
    "Los identificadores del catálogo no se repiten");
Comprobar(CatalogoInsignias.ObtenerPorTipo(TipoInsignia.Logro).Select(i => (i.Condicion, i.Umbral)).SequenceEqual(new[] {
              (CondicionInsignia.MetasCumplidas, 1), (CondicionInsignia.MetasCumplidas, 5), (CondicionInsignia.MetasCumplidas, 10),
              (CondicionInsignia.ObjetivoSuperado, 1), (CondicionInsignia.CumplidaAntesDeTiempo, 1) }) &&
          CatalogoInsignias.ObtenerPorTipo(TipoInsignia.Logro).All(i => i.Tipo == TipoInsignia.Logro && i.Tipo == Insignia.ObtenerTipo(i.Condicion)),
    "Cada insignia por logro tiene la condición y el umbral previstos, y su tipo corresponde a su condición");
Comprobar(Catalogo13(4).Nombre == "Objetivo superado" && CatalogoInsignias.ObtenerPorId(9) == null &&
          CatalogoInsignias.ObtenerPorId(0) == null,
    "ObtenerPorId devuelve la insignia, o null si no existe");
foreach ((Action intento, string caso) in new (Action, string)[] {
    (() => ((IList<Insignia>)CatalogoInsignias.Todas).Add(Catalogo13(1)), "agregar"),
    (() => ((IList<Insignia>)CatalogoInsignias.Todas).Clear(), "quitar"),
    (() => ((IList<Insignia>)CatalogoInsignias.Todas)[0] = Catalogo13(2), "reemplazar") })
{
    bool bloqueado = false;
    try { intento(); } catch (NotSupportedException) { bloqueado = true; }
    Comprobar(bloqueado && CatalogoInsignias.Todas.Count == 8 && CatalogoInsignias.Todas[0].Id == 1,
        $"No se pueden {caso} elementos del catálogo, aunque se convierta a IList");
}
Comprobar(typeof(Insignia).GetProperties().All(p => p.SetMethod == null || !p.SetMethod.IsPublic),
    "Las propiedades de una insignia no pueden modificarse desde fuera");
Comprobar(NuevaInsignia(nombre: "  Prueba  ").Nombre == "Prueba", "Los textos se guardan sin espacios al inicio ni al final");
bool idInsigniaRechazado = false;
try { NuevaInsignia(id: 0); } catch (ArgumentOutOfRangeException) { idInsigniaRechazado = true; }
Comprobar(idInsigniaRechazado, "Una insignia con ID 0 se rechaza");
DebeFallar(() => NuevaInsignia(nombre: "   "), "nombre de la insignia es obligatorio", "Nombre compuesto solo por espacios");
DebeFallar(() => NuevaInsignia(nombre: null!), "nombre de la insignia es obligatorio", "Nombre null");
DebeFallar(() => NuevaInsignia(nombre: new string('n', 51)), "no puede superar 50", "Nombre de 51 caracteres");
DebeFallar(() => NuevaInsignia(descripcion: " "), "descripción de la insignia es obligatoria", "Descripción compuesta solo por espacios");
DebeFallar(() => NuevaInsignia(descripcion: new string('d', 201)), "no puede superar 200", "Descripción de 201 caracteres");
DebeFallar(() => NuevaInsignia(mensaje: "\t "), "mensaje de reconocimiento es obligatorio", "Mensaje compuesto solo por espacios");
DebeFallar(() => NuevaInsignia(condicion: (CondicionInsignia)99), "condición de la insignia no es válida", "Condición no definida");
DebeFallar(() => NuevaInsignia(tipo: (TipoInsignia)99), "tipo de la insignia no es válido", "Tipo no definido");
DebeFallar(() => NuevaInsignia(umbral: 0), "al menos 1", "Umbral 0");
DebeFallar(() => NuevaInsignia(condicion: CondicionInsignia.ObjetivoSuperado, umbral: 2), "Solo las insignias por cantidad",
    "Objetivo superado con umbral 2");
DebeFallar(() => NuevaInsignia(condicion: CondicionInsignia.CumplidaAntesDeTiempo, umbral: 3), "Solo las insignias por cantidad",
    "Antes de tiempo con umbral 3");

Console.WriteLine("79. Insignias de usuarios y JSON");
var asignada13 = new InsigniaUsuario(1, 1, CatalogoInsignias.PrimerLogro, 7, logro13);
Comprobar(asignada13.IdUsuario == 1 && asignada13.IdInsignia == 1 && asignada13.IdMetaOrigen == 7 && asignada13.FechaObtencion == logro13,
    "Una insignia obtenida conserva el usuario, la insignia, la meta de origen y la fecha");
bool idAsignacionRechazado = false;
try { _ = new InsigniaUsuario(0, 1, 1, 7, logro13); } catch (ArgumentOutOfRangeException) { idAsignacionRechazado = true; }
Comprobar(idAsignacionRechazado, "Una asignación con ID 0 se rechaza");
DebeFallar(() => new InsigniaUsuario(1, 0, 1, 7, logro13), "pertenecer a un usuario", "Insignia obtenida sin usuario");
DebeFallar(() => new InsigniaUsuario(1, 1, 99, 7, logro13), "no existe en el catálogo", "Insignia fuera del catálogo");
DebeFallar(() => new InsigniaUsuario(1, 1, 0, 7, logro13), "no existe en el catálogo", "Insignia 0");
DebeFallar(() => new InsigniaUsuario(1, 1, 1, 0, logro13), "meta que la originó", "Insignia sin meta de origen");
DebeFallar(() => new InsigniaUsuario(1, 1, 1, 7, default), "fecha de obtención es obligatoria", "Insignia sin fecha de obtención");
string carpetaJson13 = Path.Combine(carpeta13, "json");
string rutaJson13 = Path.Combine(carpetaJson13, "insignias_usuarios.json");
var guardadas13 = new List<InsigniaUsuario> { asignada13, new InsigniaUsuario(2, 2, CatalogoInsignias.PrimerLogro, 8, logro13) };
new InsigniaUsuarioRepository(carpetaJson13).GuardarInsignias(guardadas13);
new InsigniaUsuarioRepository(carpetaJson13).GuardarInsignias(guardadas13);
string jsonValido13 = File.ReadAllText(rutaJson13);
Comprobar(!jsonValido13.Contains("Nombre") && !jsonValido13.Contains("Tipo") && !jsonValido13.Contains("Condicion") &&
          jsonValido13.Contains("\"IdMetaOrigen\": 7"),
    "El JSON guarda solo la relación; el nombre, el tipo y la condición vienen del catálogo");
foreach ((Func<string, string> alterar, string caso) in new (Func<string, string>, string)[] {
    (j => j.Replace("\"Id\": 1,", "\"Id\": 0,"), "un ID de asignación 0"),
    (j => j.Replace("\"IdUsuario\": 1,", "\"IdUsuario\": 0,"), "un usuario 0"),
    (j => j.Replace("\"IdInsignia\": 1,", "\"IdInsignia\": 99,"), "una insignia fuera del catálogo"),
    (j => j.Replace("\"IdMetaOrigen\": 7,", "\"IdMetaOrigen\": 0,"), "una meta de origen 0") })
{
    string alterado13 = alterar(jsonValido13);
    File.WriteAllText(rutaJson13, alterado13);
    var repoAlterado13 = new InsigniaUsuarioRepository(carpetaJson13);
    Comprobar(alterado13 != jsonValido13 && repoAlterado13.CargarInsignias().Count == 2 && repoAlterado13.DatosRecuperadosDelRespaldo,
        $"Un JSON con {caso} se rechaza y se recuperan las insignias del respaldo");
}
var sinMetas13 = NuevoMetaController(Path.Combine(carpeta13, "sin-metas"));
File.WriteAllText(rutaJson13, jsonValido13);
Comprobar(new InsigniaController(new InsigniaUsuarioRepository(carpetaJson13), sinMetas13).ObtenerInsigniasUsuario(2).Count == 1,
    "Dos usuarios pueden tener la misma insignia sin que se considere un duplicado");
foreach ((string alterado13, string fragmento, string caso) in new[] {
    (jsonValido13.Replace("\"Id\": 2,", "\"Id\": 1,"), "identificadores de asignación repetidos", "un ID de asignación repetido"),
    (jsonValido13.Replace("\"IdUsuario\": 2,", "\"IdUsuario\": 1,"), "misma insignia repetida", "un par de usuario e insignia repetido") })
{
    File.WriteAllText(rutaJson13, alterado13);
    DebeFallarOperacion(() => new InsigniaController(new InsigniaUsuarioRepository(carpetaJson13), sinMetas13), fragmento,
        $"Un JSON con {caso} impide cargar las insignias aunque exista un respaldo válido");
    Comprobar(File.Exists(rutaJson13 + ".bak") && File.ReadAllText(rutaJson13) == alterado13,
        $"Al detectar {caso} no se modifica el archivo");
}

Console.WriteLine("80. Condiciones de las insignias");
List<MetaPersonal> Cumplidas13(int cantidad) => Enumerable.Range(1, cantidad)
    .Select(i => MetaCumplida13(i, base13, base13.AddDays(i), base13.Date.AddDays(40))).ToList();
Comprobar(Catalogo13(1).BuscarEvidencia(new List<MetaPersonal>()) == null, "Sin metas cumplidas no hay evidencia");
Comprobar(Catalogo13(1).BuscarEvidencia(Cumplidas13(1))?.Id == 1 && Catalogo13(2).BuscarEvidencia(Cumplidas13(1)) == null,
    "Con una meta cumplida se obtiene Primer logro pero no Constancia");
Comprobar(Catalogo13(2).BuscarEvidencia(Cumplidas13(4)) == null && Catalogo13(2).BuscarEvidencia(Cumplidas13(5))?.Id == 5,
    "Constancia requiere cinco metas y su evidencia es la quinta");
Comprobar(Catalogo13(3).BuscarEvidencia(Cumplidas13(9)) == null && Catalogo13(3).BuscarEvidencia(Cumplidas13(10))?.Id == 10,
    "Superación personal requiere diez metas y su evidencia es la décima");
var desordenadas13 = new List<MetaPersonal> {
    MetaCumplida13(1, base13, base13.AddDays(5), base13.Date.AddDays(40)),
    MetaCumplida13(3, base13, base13.AddDays(3), base13.Date.AddDays(40)),
    MetaCumplida13(2, base13, base13.AddDays(1), base13.Date.AddDays(40)) };
Comprobar(Catalogo13(1).BuscarEvidencia(desordenadas13)?.Id == 2 && NuevaInsignia(umbral: 2).BuscarEvidencia(desordenadas13)?.Id == 3,
    "La meta número N se elige por fecha de cumplimiento y no por ID");
var empatadas13 = new List<MetaPersonal> {
    MetaCumplida13(7, base13, base13.AddDays(2), base13.Date.AddDays(40)),
    MetaCumplida13(6, base13, base13.AddDays(2), base13.Date.AddDays(40)) };
Comprobar(Catalogo13(1).BuscarEvidencia(empatadas13)?.Id == 6, "Con la misma fecha de cumplimiento decide el ID menor");
DateTime limite13 = base13.Date.AddDays(40);
Comprobar(Catalogo13(4).BuscarEvidencia(new[] { MetaCumplida13(1, base13, base13.AddDays(2), limite13, actual: 10m) }) == null &&
          Catalogo13(4).BuscarEvidencia(new[] { MetaCumplida13(1, base13, base13.AddDays(2), limite13, 80m, 70m, 70m) }) == null,
    "Alcanzar exactamente el objetivo no es superarlo, en ambos sentidos");
Comprobar(Catalogo13(4).BuscarEvidencia(new[] { MetaCumplida13(1, base13, base13.AddDays(2), limite13, actual: 12m) })?.Id == 1 &&
          Catalogo13(4).BuscarEvidencia(new[] { MetaCumplida13(1, base13, base13.AddDays(2), limite13, 80m, 70m, 68m) })?.Id == 1,
    "Un valor más allá del objetivo cuenta como superado, en ambos sentidos");
Comprobar(Catalogo13(4).BuscarEvidencia(new[] {
              MetaCumplida13(5, base13, base13.AddDays(9), limite13, actual: 15m),
              MetaCumplida13(8, base13, base13.AddDays(4), limite13, actual: 11m),
              MetaCumplida13(2, base13, base13.AddDays(6), limite13) })?.Id == 8,
    "Objetivo superado toma la primera meta que lo cumple según el orden");
// Antes de tiempo: los días se cuentan solo con las fechas, sin horas.
DateTime noche13 = base13.Date.AddHours(23);
static bool AntesDeTiempo13(DateTime creacion, int diaCumplimiento, int diasPlazo, int hora = 12) =>
    Catalogo13(5).BuscarEvidencia(new[] { MetaCumplida13(1, creacion,
        creacion.Date.AddDays(diaCumplimiento).AddHours(diaCumplimiento == 0 ? 23.5 : hora), creacion.Date.AddDays(diasPlazo)) }) != null;
Comprobar(AntesDeTiempo13(base13, 5, 10) && !AntesDeTiempo13(base13, 6, 10),
    "Con un plazo de 10 días cuenta el día 5 y no el día 6");
Comprobar(AntesDeTiempo13(base13, 0, 1) && !AntesDeTiempo13(base13, 1, 1),
    "Con un plazo de 1 día cuenta el mismo día de creación y no el día de la fecha límite");
Comprobar(!AntesDeTiempo13(base13, 0, 0), "Una meta con plazo de cero días, cargada desde JSON, no es antes de tiempo");
Comprobar(AntesDeTiempo13(noche13, 1, 2, hora: 0) && !AntesDeTiempo13(noche13, 1, 1, hora: 0),
    "Solo cuentan las fechas: creada a las 23:00 y cumplida a la medianoche siguiente usó un día completo");
Comprobar(Catalogo13(5).BuscarEvidencia(new[] {
              MetaCumplida13(4, base13, base13.Date.AddDays(3), base13.Date.AddDays(10)),
              MetaCumplida13(9, base13, base13.Date.AddDays(1), base13.Date.AddDays(10)) })?.Id == 9,
    "Antes de tiempo toma la primera meta que lo cumple según el orden");
var sinCumplir13 = Enumerable.Range(1, 10).Select(i => i % 2 == 0
    ? MetaModelo(0m, 10m, 9.99m, actualizacion: actualizacionMeta12, id: i)
    : MetaModelo(0m, 10m, 9.99m, limite: hoy.AddDays(-1), actualizacion: actualizacionMeta12, id: i)).ToList();
Comprobar(sinCumplir13.Any(m => m.Estado == EstadoMeta.Vencida) && sinCumplir13.Any(m => m.Estado == EstadoMeta.EnProgreso) &&
          CatalogoInsignias.ObtenerPorTipo(TipoInsignia.Logro).All(i => i.BuscarEvidencia(sinCumplir13) == null),
    "Las metas en progreso y vencidas nunca generan insignias por logros");
DebeFallar(() => Catalogo13(1).BuscarEvidencia(null!), "metasUsuario", "La lista de metas es obligatoria");

Console.WriteLine("81. Evaluación y asignación de insignias");
string carpeta81 = Path.Combine(carpeta13, "evaluacion");
string rutaInsignias81 = Path.Combine(carpeta81, "insignias_usuarios.json");
var metas81 = NuevoMetaController(carpeta81);
var insignias81 = new InsigniaController(new InsigniaUsuarioRepository(carpeta81), metas81);
DebeFallar(() => new InsigniaController(null!, metas81), "repositorio", "El repositorio de insignias es obligatorio");
DebeFallar(() => new InsigniaController(new InsigniaUsuarioRepository(carpeta81), null!), "metaController",
    "El controlador de metas es obligatorio");
DebeFallar(() => new InsigniaController((MetaController)null!), "metaController",
    "El controlador de metas es obligatorio con el repositorio predeterminado");
DebeFallar(() => insignias81.EvaluarInsignias(0), "usuario seleccionado no es válido", "Evaluar al usuario 0");
DebeFallar(() => insignias81.EvaluarInsignias(-1), "usuario seleccionado no es válido", "Evaluar a un usuario negativo");
MetaPersonal meta81 = metas81.RegistrarMeta(1, "Correr 5 km", "km", 0m, 5m, hoy.AddDays(30));
Comprobar(insignias81.EvaluarInsignias(1).Count == 0 && !File.Exists(rutaInsignias81),
    "Sin metas cumplidas no se otorgan insignias ni se crea el archivo");
MetaPersonal cumplida81 = metas81.ActualizarProgreso(meta81.Id, 5m);
List<InsigniaObtenida> nuevas81 = insignias81.EvaluarInsignias(1);
Comprobar(nuevas81.Select(n => n.Insignia.Id).SequenceEqual(new[] { 1, 5 }),
    "Al cumplir la primera meta a tiempo se otorgan Primer logro y Antes de tiempo en una sola evaluación");
Comprobar(nuevas81[0].IdUsuario == 1 && nuevas81[0].IdMetaOrigen == meta81.Id && nuevas81[0].FechaObtencion == cumplida81.FechaCumplimiento,
    "La insignia registra la meta de origen y su fecha de cumplimiento como fecha de obtención");
Comprobar(nuevas81[0].Mensaje == "¡Felicidades! Obtuviste la insignia \"Primer logro\". Completaste tu primera meta personal.",
    "El mensaje de reconocimiento es independiente de la interfaz");
Comprobar(new InsigniaUsuarioRepository(carpeta81).CargarInsignias().Select(i => i.Id).SequenceEqual(new[] { 1, 2 }),
    "Las insignias nuevas se guardan con identificadores consecutivos");
MetaPersonal meta81b = metas81.RegistrarMeta(2, "Correr 5 km", "km", 0m, 6m, hoy.AddDays(30));
metas81.ActualizarProgreso(meta81b.Id, 7m);
Comprobar(insignias81.EvaluarInsignias(2).Select(n => n.Insignia.Id).SequenceEqual(new[] { 1, 4, 5 }),
    "Otro usuario obtiene las mismas insignias sin considerarse duplicado, además de Objetivo superado");

Console.WriteLine("82. Duplicados y reinicio");
string huella82 = Huella(rutaInsignias81), huellaBak82 = Huella(rutaInsignias81 + ".bak");
DateTime escritura82 = File.GetLastWriteTimeUtc(rutaInsignias81);
Comprobar(insignias81.EvaluarInsignias(1).Count == 0 && insignias81.EvaluarInsignias(2).Count == 0,
    "Reevaluar no otorga insignias repetidas");
Comprobar(Huella(rutaInsignias81) == huella82 && Huella(rutaInsignias81 + ".bak") == huellaBak82 &&
          File.GetLastWriteTimeUtc(rutaInsignias81) == escritura82,
    "Una evaluación sin insignias nuevas no escribe archivos ni modifica sus huellas");
var insignias81Reiniciado = new InsigniaController(new InsigniaUsuarioRepository(carpeta81), NuevoMetaController(carpeta81));
Comprobar(insignias81Reiniciado.ObtenerInsigniasUsuario(1).Count == 2 && insignias81Reiniciado.ObtenerInsigniasUsuario(2).Count == 3,
    "Las insignias persisten después de reiniciar");
Comprobar(insignias81Reiniciado.EvaluarInsignias(1).Count == 0 && Huella(rutaInsignias81) == huella82,
    "Después de reiniciar tampoco se otorgan insignias repetidas");
for (int i = 1; i <= 4; i++)
    metas81.ActualizarProgreso(metas81.RegistrarMeta(1, $"Meta extra {i}", "km", 0m, 1m, hoy.AddDays(30)).Id, 1m);
List<InsigniaObtenida> constancia82 = insignias81.EvaluarInsignias(1);
MetaPersonal quinta82 = metas81.ObtenerMetasPorUsuario(1, EstadoMeta.Cumplida)
    .OrderBy(m => m.FechaCumplimiento).ThenBy(m => m.Id).ElementAt(4);
Comprobar(constancia82.Select(n => n.Insignia.Id).SequenceEqual(new[] { 2 }) && constancia82[0].IdMetaOrigen == quinta82.Id,
    "Al llegar a cinco metas cumplidas solo se agrega Constancia, con la quinta meta como evidencia");

Console.WriteLine("83. Asignación retroactiva");
string carpeta83 = Path.Combine(carpeta13, "retroactiva");
string rutaInsignias83 = Path.Combine(carpeta83, "insignias_usuarios.json");
new MetaRepository(carpeta83).GuardarMetas(Enumerable.Range(1, 10).Select(Retro13).Concat(new[] {
    MetaModelo(0m, 10m, 5m, actualizacion: actualizacionMeta12, id: 11, usuario: 2),
    MetaModelo(0m, 10m, id: 12, usuario: 2, limite: hoy.AddDays(-1)) }).ToList());
var insignias83 = new InsigniaController(new InsigniaUsuarioRepository(carpeta83), NuevoMetaController(carpeta83));
List<InsigniaObtenida> retro83 = insignias83.EvaluarInsignias(1);
Comprobar(retro83.Select(n => n.Insignia.Id).SequenceEqual(new[] { 1, 2, 3, 4, 5 }),
    "Un usuario con metas cumplidas antes de existir las insignias recibe todas las que corresponden en una sola evaluación");
Comprobar(retro83.Select(n => n.IdMetaOrigen).SequenceEqual(new[] { 1, 6, 10, 3, 6 }),
    "La evidencia es la meta número N por fecha de cumplimiento y luego por ID, o la primera que cumple la condición");
Comprobar(retro83.All(n => n.FechaObtencion == Retro13(n.IdMetaOrigen).FechaCumplimiento),
    "La fecha de obtención es la fecha original del logro");
Comprobar(insignias83.EvaluarInsignias(2).Count == 0, "Un usuario con metas en progreso y vencidas no recibe insignias");
Comprobar(new InsigniaController(new InsigniaUsuarioRepository(carpeta83), NuevoMetaController(carpeta83))
              .ObtenerInsigniasUsuario(1).Count == 5,
    "Las insignias retroactivas persisten después de reiniciar");

Console.WriteLine("84. Consultas y mensajes de insignias");
string huella84 = Huella(rutaInsignias83);
Comprobar(insignias83.ObtenerInsigniasUsuario(1).Select(n => n.Insignia.Id).SequenceEqual(new[] { 1, 4, 2, 5, 3 }),
    "Las insignias se ordenan por fecha de obtención y luego por insignia");
Comprobar(insignias83.ObtenerInsigniasUsuario(2).Count == 0 && insignias83.ObtenerInsigniasUsuario(99).Count == 0,
    "Cada usuario solo obtiene sus insignias y sin insignias se obtiene una lista vacía");
Comprobar(InsigniaController.MensajeSinInsignias == "Aún no has obtenido insignias.",
    "Hay un mensaje para cuando el usuario no tiene insignias");
DebeFallar(() => insignias83.ObtenerInsigniasUsuario(0), "usuario seleccionado no es válido", "Consultar insignias del usuario 0");
DebeFallar(() => insignias83.ObtenerInsigniasUsuario(-4), "usuario seleccionado no es válido",
    "Consultar insignias de un usuario negativo");
List<InsigniaObtenida> copia84 = insignias83.ObtenerInsigniasUsuario(1);
copia84.Clear();
Comprobar(insignias83.ObtenerInsigniasUsuario(1).Count == 5 && Huella(rutaInsignias83) == huella84,
    "Modificar la lista devuelta no altera los datos y las consultas no modifican el archivo");
Comprobar(ReferenceEquals(insignias83.ObtenerCatalogo(), CatalogoInsignias.Todas),
    "ObtenerCatalogo devuelve el catálogo de solo lectura");
string carpetaSinEvaluar84 = Path.Combine(carpeta13, "sin-evaluar");
new MetaRepository(carpetaSinEvaluar84).GuardarMetas(new List<MetaPersonal> { Retro13(1) });
var sinEvaluar84 = new InsigniaController(new InsigniaUsuarioRepository(carpetaSinEvaluar84), NuevoMetaController(carpetaSinEvaluar84));
Comprobar(sinEvaluar84.ObtenerInsigniasUsuario(1).Count == 0 &&
          !File.Exists(Path.Combine(carpetaSinEvaluar84, "insignias_usuarios.json")),
    "Consultar no evalúa ni otorga insignias aunque el usuario cumpla las condiciones");

Console.WriteLine("85. Persistencia, respaldos y errores de guardado de insignias");
string carpeta85 = Path.Combine(carpeta13, "errores");
string rutaInsignias85 = Path.Combine(carpeta85, "insignias_usuarios.json");
string rutaMetas85 = Path.Combine(carpeta85, "metas_personales.json");
List<MetaPersonal> metasRetro85 = Enumerable.Range(1, 10).Select(Retro13).ToList();
new MetaRepository(carpeta85).GuardarMetas(metasRetro85);
new MetaRepository(carpeta85).GuardarMetas(metasRetro85);
new InsigniaUsuarioRepository(carpeta85).GuardarInsignias(
    new List<InsigniaUsuario> { new(1, 2, CatalogoInsignias.PrimerLogro, 50, logro13) });
var metas85 = NuevoMetaController(carpeta85);
var insignias85 = new InsigniaController(new InsigniaUsuarioRepository(carpeta85), metas85);
string jsonAntesFallo85 = File.ReadAllText(rutaInsignias85);
File.SetAttributes(rutaInsignias85, FileAttributes.ReadOnly);
try
{
    insignias85.EvaluarInsignias(1);
    Comprobar(false, "Se esperaba un error de escritura al otorgar varias insignias");
}
catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
{
    Comprobar(insignias85.ObtenerInsigniasUsuario(1).Count == 0 && File.ReadAllText(rutaInsignias85) == jsonAntesFallo85 &&
              metas85.ObtenerMetaPorId(1)?.Estado == EstadoMeta.Cumplida,
        "Si falla el guardado de varias insignias, ninguna queda en memoria ni en el JSON y las metas siguen cumplidas");
}
finally
{
    File.SetAttributes(rutaInsignias85, FileAttributes.Normal);
}
List<InsigniaObtenida> reintento85 = insignias85.EvaluarInsignias(1);
Comprobar(reintento85.Count == 5 &&
          new InsigniaUsuarioRepository(carpeta85).CargarInsignias().Select(i => i.Id).SequenceEqual(new[] { 1, 2, 3, 4, 5, 6 }),
    "El reintento otorga las insignias con los identificadores siguientes: el fallo no consumió ninguno");
File.WriteAllText(rutaInsignias85, "[ dañado");
var repoRespaldo85 = new InsigniaUsuarioRepository(carpeta85);
var insigniasRespaldo85 = new InsigniaController(repoRespaldo85, metas85);
Comprobar(repoRespaldo85.DatosRecuperadosDelRespaldo && insigniasRespaldo85.ObtenerInsigniasUsuario(2).Count == 1,
    "Con insignias recuperadas del respaldo las consultas funcionan");
try
{
    insigniasRespaldo85.EvaluarInsignias(1);
    Comprobar(false, "Se esperaba bloqueo de guardado al otorgar insignias con datos del respaldo");
}
catch (InvalidOperationException)
{
    Comprobar(insigniasRespaldo85.ObtenerInsigniasUsuario(1).Count == 0 && File.ReadAllText(rutaInsignias85) == "[ dañado",
        "Con insignias del respaldo se bloquea otorgar insignias nuevas sin cambiar la memoria ni el archivo");
}
Comprobar(insigniasRespaldo85.EvaluarInsignias(2).Count == 0,
    "Con insignias del respaldo, una evaluación sin novedades no lanza error");
Comprobar(!metas85.DatosRecuperadosDelRespaldo, "MetaController indica que sus datos no vienen del respaldo");
File.WriteAllText(rutaMetas85, "[ dañado");
var metasRespaldo85 = NuevoMetaController(carpeta85);
string carpetaLimpia85 = Path.Combine(carpeta85, "insignias-nuevas");
var insigniasMetasRespaldo85 = new InsigniaController(new InsigniaUsuarioRepository(carpetaLimpia85), metasRespaldo85);
DebeFallarOperacion(() => insigniasMetasRespaldo85.EvaluarInsignias(1), "copia de respaldo",
    "Con metas recuperadas del respaldo no se evalúan insignias");
Comprobar(metasRespaldo85.DatosRecuperadosDelRespaldo && metasRespaldo85.ObtenerMetasPorUsuario(1).Count == 10 &&
          insigniasMetasRespaldo85.ObtenerInsigniasUsuario(1).Count == 0 &&
          !File.Exists(Path.Combine(carpetaLimpia85, "insignias_usuarios.json")),
    "La evaluación bloqueada no escribe nada y las consultas siguen funcionando");
Comprobar(!File.Exists(Path.Combine(rutaReal, "insignias_usuarios.json")),
    "Las insignias no crean insignias_usuarios.json en la carpeta real");

// Pruebas del PBI 1.5.3: insignias por incumplimiento, con metas ficticias en una carpeta temporal propia.
string carpeta14 = Path.Combine(carpeta, "pbi-1-5-3");
Insignia pendiente14 = Catalogo13(6), mejora14 = Catalogo13(7), retomar14 = Catalogo13(8);
// Meta sin cumplir creada en base13; está vencida si su fecha límite ya pasó.
MetaPersonal MetaSinCumplir14(int id, DateTime limite, int usuario = 1) =>
    new MetaPersonal(id, usuario, $"Sin cumplir {id}", "km", 0m, 10m, 4m, limite, base13, base13.AddHours(1), null);
// Metas vencidas con fechas límite crecientes según su ID.
List<MetaPersonal> Vencidas14(int cantidad, int primerId = 1, int usuario = 1) => Enumerable.Range(primerId, cantidad)
    .Select(i => MetaSinCumplir14(i, base13.Date.AddDays(10 + i), usuario)).ToList();

Console.WriteLine("86. Catálogo de insignias por incumplimiento (PBI 1.5.3)");
Comprobar(CatalogoInsignias.Todas.Select(i => i.Id).SequenceEqual(Enumerable.Range(1, 8)) &&
          new[] { CatalogoInsignias.ObjetivoPendiente, CatalogoInsignias.OportunidadDeMejora, CatalogoInsignias.MomentoDeRetomar }
              .SequenceEqual(new[] { 6, 7, 8 }),
    "El catálogo tiene ocho insignias con identificadores fijos; las de incumplimiento son la 6, la 7 y la 8");
Comprobar(CatalogoInsignias.ObtenerPorTipo(TipoInsignia.Logro).Select(i => (i.Nombre, i.Condicion, i.Umbral, i.MensajeReconocimiento))
              .SequenceEqual(new[] {
                  ("Primer logro", CondicionInsignia.MetasCumplidas, 1, "Completaste tu primera meta personal."),
                  ("Constancia", CondicionInsignia.MetasCumplidas, 5, "Completaste cinco metas personales."),
                  ("Superación personal", CondicionInsignia.MetasCumplidas, 10, "Completaste diez metas personales."),
                  ("Objetivo superado", CondicionInsignia.ObjetivoSuperado, 1, "Superaste el valor objetivo de una meta personal."),
                  ("Antes de tiempo", CondicionInsignia.CumplidaAntesDeTiempo, 1, "Completaste una meta en la primera mitad de su plazo.") }),
    "Las cinco insignias por logros conservan su nombre, condición, umbral y mensaje de reconocimiento");
Comprobar(CatalogoInsignias.ObtenerPorTipo(TipoInsignia.Incumplimiento).Select(i => (i.Id, i.Nombre, i.Condicion, i.Umbral))
              .SequenceEqual(new[] {
                  (6, "Objetivo pendiente", CondicionInsignia.MetasVencidas, 1),
                  (7, "Oportunidad de mejora", CondicionInsignia.MetasVencidas, 3),
                  (8, "Momento de retomar", CondicionInsignia.MetasVencidas, 5) }),
    "Las insignias por incumplimiento usan metas vencidas con umbrales 1, 3 y 5");
Comprobar((int)TipoInsignia.Logro == 0 && (int)TipoInsignia.Incumplimiento == 1 && (int)CondicionInsignia.MetasCumplidas == 0 &&
          (int)CondicionInsignia.ObjetivoSuperado == 1 && (int)CondicionInsignia.CumplidaAntesDeTiempo == 2 &&
          (int)CondicionInsignia.MetasVencidas == 3,
    "Las enumeraciones conservan sus valores y los nuevos se agregaron al final");
foreach (TipoInsignia tipo14 in new[] { TipoInsignia.Logro, TipoInsignia.Incumplimiento })
{
    bool bloqueado14 = false;
    try { ((IList<Insignia>)CatalogoInsignias.ObtenerPorTipo(tipo14)).Add(Catalogo13(1)); }
    catch (NotSupportedException) { bloqueado14 = true; }
    Comprobar(bloqueado14 && CatalogoInsignias.Todas.Count == 8, $"El catálogo filtrado por {tipo14} es de solo lectura");
}
Comprobar(Insignia.ObtenerTipo(CondicionInsignia.MetasVencidas) == TipoInsignia.Incumplimiento,
    "La condición de metas vencidas corresponde al tipo incumplimiento");
DebeFallar(() => NuevaInsignia(tipo: TipoInsignia.Logro, condicion: CondicionInsignia.MetasVencidas), "no corresponde a su condición",
    "Una insignia por logro con condición de metas vencidas");
DebeFallar(() => NuevaInsignia(tipo: TipoInsignia.Incumplimiento, condicion: CondicionInsignia.MetasCumplidas),
    "no corresponde a su condición", "Una insignia por incumplimiento con condición de metas cumplidas");
Comprobar(NuevaInsignia(tipo: TipoInsignia.Incumplimiento, condicion: CondicionInsignia.MetasVencidas, umbral: 3).Umbral == 3,
    "Las insignias por cantidad de metas vencidas admiten un umbral mayor que 1");
DebeFallar(() => NuevaInsignia(condicion: CondicionInsignia.ObjetivoSuperado, umbral: 2), "Solo las insignias por cantidad de metas",
    "Objetivo superado sigue sin admitir un umbral mayor que 1");
MetaPersonal cumplidaPasada14 = MetaCumplida13(20, base13, base13.AddDays(3).AddHours(5), base13.Date.AddDays(10));
MetaPersonal vencida14 = MetaSinCumplir14(21, base13.Date.AddDays(12));
DateTime ahora14 = DateTime.Now;
Comprobar(Catalogo13(1).ObtenerFechaObtencion(cumplidaPasada14, ahora14) == cumplidaPasada14.FechaCumplimiento &&
          pendiente14.ObtenerFechaObtencion(vencida14, ahora14) == base13.Date.AddDays(13),
    "La fecha de obtención es la de cumplimiento en los logros y el día siguiente a la fecha límite en los incumplimientos");
DebeFallar(() => Catalogo13(1).ObtenerFechaObtencion(vencida14, ahora14), "debe ser una meta cumplida",
    "Una meta vencida no es evidencia de un logro");
DebeFallar(() => pendiente14.ObtenerFechaObtencion(cumplidaPasada14, ahora14), "debe ser una meta vencida",
    "Una meta cumplida con la fecha límite pasada no es evidencia de incumplimiento");
DebeFallar(() => pendiente14.ObtenerFechaObtencion(MetaModelo(), ahora14), "debe ser una meta vencida",
    "Una meta en progreso no es evidencia de incumplimiento");
DebeFallar(() => pendiente14.ObtenerFechaObtencion(null!, ahora14), "evidencia", "La evidencia es obligatoria");

Console.WriteLine("87. Condiciones de incumplimiento");
MetaPersonal venceHoy14 = MetaSinCumplir14(1, hoy);
Comprobar(pendiente14.BuscarEvidencia(new[] { venceHoy14 }, hoy.AddHours(23).AddMinutes(59)) == null &&
          pendiente14.BuscarEvidencia(new[] { venceHoy14 }, hoy.AddDays(1))?.Id == 1,
    "Una meta que vence hoy no cuenta hasta el día siguiente");
Comprobar(pendiente14.BuscarEvidencia(new[] { cumplidaPasada14 }, hoy.AddYears(1)) == null,
    "Una meta cumplida nunca genera una insignia por incumplimiento, aunque su fecha límite haya pasado");
Comprobar(pendiente14.BuscarEvidencia(new[] { MetaModelo(), MetaModelo(0m, 10m, 5m, actualizacion: actualizacionMeta12, id: 2) }, hoy) == null,
    "Las metas en progreso no generan insignias por incumplimiento");
Comprobar(pendiente14.BuscarEvidencia(Vencidas14(0), hoy) == null && pendiente14.BuscarEvidencia(Vencidas14(1), hoy)?.Id == 1 &&
          mejora14.BuscarEvidencia(Vencidas14(1), hoy) == null,
    "Con una meta vencida se obtiene Objetivo pendiente pero no Oportunidad de mejora");
Comprobar(mejora14.BuscarEvidencia(Vencidas14(2), hoy) == null && mejora14.BuscarEvidencia(Vencidas14(3), hoy)?.Id == 3,
    "Oportunidad de mejora requiere tres metas vencidas y su evidencia es la tercera");
Comprobar(retomar14.BuscarEvidencia(Vencidas14(4), hoy) == null && retomar14.BuscarEvidencia(Vencidas14(5), hoy)?.Id == 5,
    "Momento de retomar requiere cinco metas vencidas y su evidencia es la quinta");
var desordenadas14 = new List<MetaPersonal> {
    MetaSinCumplir14(1, base13.Date.AddDays(30)), MetaSinCumplir14(2, base13.Date.AddDays(10)), MetaSinCumplir14(3, base13.Date.AddDays(20)) };
Comprobar(pendiente14.BuscarEvidencia(desordenadas14, hoy)?.Id == 2 &&
          NuevaInsignia(tipo: TipoInsignia.Incumplimiento, condicion: CondicionInsignia.MetasVencidas, umbral: 2)
              .BuscarEvidencia(desordenadas14, hoy)?.Id == 3,
    "Las metas vencidas se ordenan por fecha límite y no por ID");
Comprobar(pendiente14.BuscarEvidencia(new[] {
              MetaSinCumplir14(9, base13.Date.AddDays(15)), MetaSinCumplir14(4, base13.Date.AddDays(15)) }, hoy)?.Id == 4,
    "Con la misma fecha límite decide el ID menor");
Comprobar(pendiente14.BuscarEvidencia(Vencidas14(1))?.Id == 1, "La versión sin fecha de referencia usa la fecha actual");
List<MetaPersonal> cumplidasPasadas14 = Enumerable.Range(1, 10).Select(Retro13).ToList();
Comprobar(CatalogoInsignias.ObtenerPorTipo(TipoInsignia.Incumplimiento).All(i => i.BuscarEvidencia(cumplidasPasadas14, hoy) == null) &&
          CatalogoInsignias.ObtenerPorTipo(TipoInsignia.Logro).All(i => i.BuscarEvidencia(Vencidas14(10), hoy) == null),
    "Las metas cumplidas no cuentan como incumplimientos y las vencidas no cuentan como logros");

Console.WriteLine("88. Evaluación de insignias por incumplimiento");
string carpeta88 = Path.Combine(carpeta14, "evaluacion");
string rutaInsignias88 = Path.Combine(carpeta88, "insignias_usuarios.json");
MetaPersonal cumplida88 = MetaCumplida13(6, base13, base13.Date.AddDays(8).AddHours(12), base13.Date.AddDays(10));
new MetaRepository(carpeta88).GuardarMetas(Vencidas14(4).Append(MetaSinCumplir14(5, hoy)).Append(cumplida88).ToList());
var insignias88 = new InsigniaController(new InsigniaUsuarioRepository(carpeta88), NuevoMetaController(carpeta88));
DebeFallar(() => insignias88.EvaluarInsigniasIncumplimiento(0), "usuario seleccionado no es válido",
    "Evaluar incumplimientos del usuario 0");
DebeFallar(() => insignias88.EvaluarInsigniasIncumplimiento(-2), "usuario seleccionado no es válido",
    "Evaluar incumplimientos de un usuario negativo");
Comprobar(insignias88.EvaluarInsigniasIncumplimiento(2).Count == 0 && !File.Exists(rutaInsignias88),
    "Un usuario sin metas vencidas no recibe insignias y no se crea el archivo");
List<InsigniaObtenida> logros88 = insignias88.EvaluarInsignias(1);
Comprobar(logros88.Select(n => n.Insignia.Id).SequenceEqual(new[] { 1 }),
    "EvaluarInsignias sigue evaluando exclusivamente los logros, aunque el usuario tenga metas vencidas");
List<InsigniaObtenida> incumplimientos88 = insignias88.EvaluarInsigniasIncumplimiento(1);
Comprobar(incumplimientos88.Select(n => n.Insignia.Id).SequenceEqual(new[] { 6, 7 }) &&
          incumplimientos88.All(n => n.Insignia.Tipo == TipoInsignia.Incumplimiento),
    "EvaluarInsigniasIncumplimiento otorga solo incumplimientos; cuatro vencidas y una que vence hoy no completan cinco");
Comprobar(incumplimientos88.Select(n => n.IdMetaOrigen).SequenceEqual(new[] { 1, 3 }) &&
          incumplimientos88.Select(n => n.FechaObtencion).SequenceEqual(new[] { base13.Date.AddDays(12), base13.Date.AddDays(14) }),
    "La evidencia es la meta vencida número N y la fecha de obtención es el día siguiente a su fecha límite");
Comprobar(incumplimientos88[0].Mensaje == "Recibiste la insignia \"Objetivo pendiente\". Una de tus metas venció sin alcanzar " +
              "el objetivo. Revisa si el plazo era realista y registra una nueva meta." &&
          logros88[0].Mensaje == "¡Felicidades! Obtuviste la insignia \"Primer logro\". Completaste tu primera meta personal.",
    "El mensaje de incumplimiento es informativo y el de logro no cambió");
Comprobar(new InsigniaUsuarioRepository(carpeta88).CargarInsignias().Select(i => (i.Id, i.IdInsignia))
              .SequenceEqual(new[] { (1, 1), (2, 6), (3, 7) }),
    "Los incumplimientos reciben los identificadores siguientes a los logros");

Console.WriteLine("89. Duplicados y reinicio de incumplimientos");
string huella89 = Huella(rutaInsignias88), huellaBak89 = Huella(rutaInsignias88 + ".bak");
DateTime escritura89 = File.GetLastWriteTimeUtc(rutaInsignias88);
Comprobar(insignias88.EvaluarInsigniasIncumplimiento(1).Count == 0 && insignias88.EvaluarInsignias(1).Count == 0,
    "Reevaluar no otorga insignias repetidas de ningún tipo");
Comprobar(Huella(rutaInsignias88) == huella89 && Huella(rutaInsignias88 + ".bak") == huellaBak89 &&
          File.GetLastWriteTimeUtc(rutaInsignias88) == escritura89,
    "Una reevaluación sin novedades no escribe archivos ni modifica sus huellas");
var insignias89 = new InsigniaController(new InsigniaUsuarioRepository(carpeta88), NuevoMetaController(carpeta88));
Comprobar(insignias89.ObtenerInsigniasUsuario(1, TipoInsignia.Incumplimiento).Count == 2 &&
          insignias89.EvaluarInsigniasIncumplimiento(1).Count == 0,
    "Después de reiniciar los incumplimientos persisten y no se duplican");
new MetaRepository(carpeta88).GuardarMetas(
    new MetaRepository(carpeta88).CargarMetas().Append(MetaSinCumplir14(7, base13.Date.AddDays(40))).ToList());
var insignias89Ampliado = new InsigniaController(new InsigniaUsuarioRepository(carpeta88), NuevoMetaController(carpeta88));
Comprobar(insignias89Ampliado.EvaluarInsigniasIncumplimiento(1).Select(n => (n.Insignia.Id, n.IdMetaOrigen)).SequenceEqual(new[] { (8, 7) }),
    "Al llegar a cinco metas vencidas solo se agrega Momento de retomar, con la quinta como evidencia");

Console.WriteLine("90. Asignación retroactiva y coexistencia con logros");
string carpeta90 = Path.Combine(carpeta14, "coexistencia");
string rutaInsignias90 = Path.Combine(carpeta90, "insignias_usuarios.json");
new MetaRepository(carpeta90).GuardarMetas(Enumerable.Range(1, 10).Select(Retro13)
    .Concat(Vencidas14(5, primerId: 11))
    .Append(MetaCumplida13(30, base13, base13.AddDays(2), base13.Date.AddDays(10), usuario: 2)).ToList());
var insignias90 = new InsigniaController(new InsigniaUsuarioRepository(carpeta90), NuevoMetaController(carpeta90));
List<InsigniaObtenida> incumplimientos90 = insignias90.EvaluarInsigniasIncumplimiento(1);
List<InsigniaObtenida> logros90 = insignias90.EvaluarInsignias(1);
Comprobar(incumplimientos90.Select(n => n.Insignia.Id).SequenceEqual(new[] { 6, 7, 8 }) &&
          logros90.Select(n => n.Insignia.Id).SequenceEqual(new[] { 1, 2, 3, 4, 5 }),
    "Un usuario con metas cumplidas y vencidas anteriores recibe ambos tipos de insignias, sin interferencias");
Comprobar(incumplimientos90.Select(n => n.IdMetaOrigen).SequenceEqual(new[] { 11, 13, 15 }) && logros90.All(n => n.IdMetaOrigen <= 10),
    "Las evidencias de incumplimiento son metas vencidas y las de logro, metas cumplidas");
Comprobar(incumplimientos90.All(n => n.FechaObtencion == base13.Date.AddDays(11 + n.IdMetaOrigen)),
    "Las insignias retroactivas conservan la fecha original de vencimiento");
Comprobar(new InsigniaUsuarioRepository(carpeta90).CargarInsignias().Select(i => i.Id).SequenceEqual(Enumerable.Range(1, 8)),
    "Los identificadores de ambos tipos son consecutivos y no se repiten");
Comprobar(insignias90.EvaluarInsigniasIncumplimiento(2).Count == 0,
    "Un usuario con una meta cumplida cuya fecha límite ya pasó no recibe incumplimientos");
var insignias90Reiniciado = new InsigniaController(new InsigniaUsuarioRepository(carpeta90), NuevoMetaController(carpeta90));
Comprobar(insignias90Reiniciado.ObtenerInsigniasUsuario(1).Count == 8 && insignias90Reiniciado.EvaluarInsignias(1).Count == 0 &&
          insignias90Reiniciado.EvaluarInsigniasIncumplimiento(1).Count == 0,
    "Después de reiniciar se conservan las ocho insignias sin duplicarse");

Console.WriteLine("91. Compatibilidad con JSON anteriores");
string carpeta91 = Path.Combine(carpeta14, "json-anterior");
string rutaInsignias91 = Path.Combine(carpeta91, "insignias_usuarios.json");
new MetaRepository(carpeta91).GuardarMetas(new List<MetaPersonal> { Retro13(1), MetaSinCumplir14(2, base13.Date.AddDays(50)) });
// Formato escrito por el PBI 1.5.2, antes de existir las insignias por incumplimiento.
File.WriteAllText(rutaInsignias91, "[\n  {\n    \"Id\": 1,\n    \"IdUsuario\": 1,\n    \"IdInsignia\": 1,\n    \"IdMetaOrigen\": 1,\n" +
    $"    \"FechaObtencion\": \"{Retro13(1).FechaCumplimiento:s}\"\n  }}\n]");
var repo91 = new InsigniaUsuarioRepository(carpeta91);
var insignias91 = new InsigniaController(repo91, NuevoMetaController(carpeta91));
Comprobar(!repo91.DatosRecuperadosDelRespaldo && insignias91.ObtenerInsigniasUsuario(1).Select(n => n.Insignia.Id).SequenceEqual(new[] { 1 }),
    "Un JSON creado antes de las insignias por incumplimiento se carga sin recurrir al respaldo");
Comprobar(insignias91.EvaluarInsignias(1).Count == 0, "Las insignias por logros ya asignadas no se duplican");
Comprobar(insignias91.EvaluarInsigniasIncumplimiento(1).Select(n => n.Insignia.Id).SequenceEqual(new[] { 6 }) &&
          new InsigniaUsuarioRepository(carpeta91).CargarInsignias().Select(i => i.Id).SequenceEqual(new[] { 1, 2 }),
    "Después se agregan las insignias por incumplimiento con el identificador siguiente");

Console.WriteLine("92. Consultas y filtros por tipo");
string huella92 = Huella(rutaInsignias90);
List<InsigniaObtenida> logrosConsulta92 = insignias90Reiniciado.ObtenerInsigniasUsuario(1, TipoInsignia.Logro);
List<InsigniaObtenida> incumplimientosConsulta92 = insignias90Reiniciado.ObtenerInsigniasUsuario(1, TipoInsignia.Incumplimiento);
Comprobar(logrosConsulta92.Count == 5 && logrosConsulta92.All(n => n.Insignia.Tipo == TipoInsignia.Logro) &&
          incumplimientosConsulta92.Count == 3 && incumplimientosConsulta92.All(n => n.Insignia.Tipo == TipoInsignia.Incumplimiento),
    "El filtro por tipo devuelve solo las insignias de ese tipo");
List<InsigniaObtenida> todas92 = insignias90Reiniciado.ObtenerInsigniasUsuario(1);
Comprobar(todas92.Count == 8 && todas92.Zip(todas92.Skip(1)).All(p => p.First.FechaObtencion <= p.Second.FechaObtencion),
    "Sin filtro se obtienen todas, ordenadas por fecha de obtención");
DebeFallar(() => insignias90Reiniciado.ObtenerInsigniasUsuario(1, (TipoInsignia)9), "tipo seleccionado no es válido",
    "Consultar insignias con un tipo no definido");
DebeFallar(() => insignias90Reiniciado.ObtenerCatalogo((TipoInsignia)9), "tipo seleccionado no es válido",
    "Consultar el catálogo con un tipo no definido");
IReadOnlyList<Insignia> catalogoIncumplimiento92 = insignias90Reiniciado.ObtenerCatalogo(TipoInsignia.Incumplimiento);
bool catalogoFiltradoBloqueado92 = false;
try { ((IList<Insignia>)catalogoIncumplimiento92).Clear(); } catch (NotSupportedException) { catalogoFiltradoBloqueado92 = true; }
Comprobar(catalogoIncumplimiento92.Select(i => i.Id).SequenceEqual(new[] { 6, 7, 8 }) && catalogoFiltradoBloqueado92 &&
          ReferenceEquals(insignias90Reiniciado.ObtenerCatalogo(), CatalogoInsignias.Todas),
    "El catálogo filtrado devuelve las insignias del tipo y es de solo lectura");
string carpetaSinEvaluar92 = Path.Combine(carpeta14, "sin-evaluar");
new MetaRepository(carpetaSinEvaluar92).GuardarMetas(Vencidas14(5));
var sinEvaluar92 = new InsigniaController(new InsigniaUsuarioRepository(carpetaSinEvaluar92), NuevoMetaController(carpetaSinEvaluar92));
Comprobar(sinEvaluar92.ObtenerInsigniasUsuario(1, TipoInsignia.Incumplimiento).Count == 0 && sinEvaluar92.ObtenerInsigniasUsuario(1).Count == 0 &&
          !File.Exists(Path.Combine(carpetaSinEvaluar92, "insignias_usuarios.json")) && Huella(rutaInsignias90) == huella92,
    "Las consultas no evalúan, no asignan insignias y no escriben archivos");

Console.WriteLine("93. Persistencia, respaldos y errores de incumplimientos");
string carpeta93 = Path.Combine(carpeta14, "errores");
string rutaInsignias93 = Path.Combine(carpeta93, "insignias_usuarios.json");
new MetaRepository(carpeta93).GuardarMetas(Vencidas14(5));
new InsigniaUsuarioRepository(carpeta93).GuardarInsignias(
    new List<InsigniaUsuario> { new(1, 2, CatalogoInsignias.PrimerLogro, 50, logro13) });
var metas93 = NuevoMetaController(carpeta93);
var insignias93 = new InsigniaController(new InsigniaUsuarioRepository(carpeta93), metas93);
string jsonAntesFallo93 = File.ReadAllText(rutaInsignias93);
File.SetAttributes(rutaInsignias93, FileAttributes.ReadOnly);
try
{
    insignias93.EvaluarInsigniasIncumplimiento(1);
    Comprobar(false, "Se esperaba un error de escritura al otorgar varios incumplimientos");
}
catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
{
    Comprobar(insignias93.ObtenerInsigniasUsuario(1).Count == 0 && File.ReadAllText(rutaInsignias93) == jsonAntesFallo93,
        "Si falla el guardado de varios incumplimientos, ninguno queda en memoria ni en el JSON");
}
finally
{
    File.SetAttributes(rutaInsignias93, FileAttributes.Normal);
}
Comprobar(insignias93.EvaluarInsigniasIncumplimiento(1).Count == 3 &&
          new InsigniaUsuarioRepository(carpeta93).CargarInsignias().Select(i => i.Id).SequenceEqual(new[] { 1, 2, 3, 4 }),
    "El reintento otorga los incumplimientos con los identificadores siguientes: el fallo no consumió ninguno");
File.WriteAllText(rutaInsignias93, "[ dañado");
var repoRespaldo93 = new InsigniaUsuarioRepository(carpeta93);
var insigniasRespaldo93 = new InsigniaController(repoRespaldo93, metas93);
Comprobar(repoRespaldo93.DatosRecuperadosDelRespaldo && insigniasRespaldo93.ObtenerInsigniasUsuario(2).Count == 1,
    "Con insignias recuperadas del respaldo las consultas funcionan");
try
{
    insigniasRespaldo93.EvaluarInsigniasIncumplimiento(1);
    Comprobar(false, "Se esperaba bloqueo de guardado al otorgar incumplimientos con datos del respaldo");
}
catch (InvalidOperationException)
{
    Comprobar(insigniasRespaldo93.ObtenerInsigniasUsuario(1).Count == 0 && File.ReadAllText(rutaInsignias93) == "[ dañado",
        "Con insignias del respaldo se bloquea otorgar incumplimientos sin cambiar la memoria ni el archivo");
}
// El respaldo es una versión anterior: la meta estaba sin cumplir en el .bak y se cumplió en el archivo principal.
string carpetaRiesgo93 = Path.Combine(carpeta93, "metas-respaldo");
string carpetaInsigniasRiesgo93 = Path.Combine(carpetaRiesgo93, "insignias");
DateTime ayer93 = hoy.AddDays(-1);
new MetaRepository(carpetaRiesgo93).GuardarMetas(new List<MetaPersonal> {
    new(1, 1, "Riesgo", "km", 0m, 10m, 0m, ayer93, base13, null, null) });
new MetaRepository(carpetaRiesgo93).GuardarMetas(new List<MetaPersonal> {
    new(1, 1, "Riesgo", "km", 0m, 10m, 10m, ayer93, base13, ayer93.AddHours(20), ayer93.AddHours(20)) });
File.WriteAllText(Path.Combine(carpetaRiesgo93, "metas_personales.json"), "[ dañado");
var metasRiesgo93 = NuevoMetaController(carpetaRiesgo93);
var insigniasRiesgo93 = new InsigniaController(new InsigniaUsuarioRepository(carpetaInsigniasRiesgo93), metasRiesgo93);
Comprobar(metasRiesgo93.DatosRecuperadosDelRespaldo && metasRiesgo93.ObtenerMetaPorId(1)?.Estado == EstadoMeta.Vencida,
    "En el respaldo, una meta cumplida en el archivo principal aparece vencida");
DebeFallarOperacion(() => insigniasRiesgo93.EvaluarInsigniasIncumplimiento(1), "copia de respaldo",
    "Con metas del respaldo no se evalúan incumplimientos");
DebeFallarOperacion(() => insigniasRiesgo93.EvaluarInsignias(1), "copia de respaldo",
    "Con metas del respaldo tampoco se evalúan logros");
Comprobar(insigniasRiesgo93.ObtenerInsigniasUsuario(1).Count == 0 &&
          !File.Exists(Path.Combine(carpetaInsigniasRiesgo93, "insignias_usuarios.json")),
    "La evaluación bloqueada no otorga una insignia falsa ni escribe archivos");
Comprobar(!File.Exists(Path.Combine(rutaReal, "insignias_usuarios.json")) && !File.Exists(Path.Combine(rutaReal, "metas_personales.json")),
    "Las pruebas no crean insignias_usuarios.json ni metas_personales.json en la carpeta real");

// ===================== PBI 1.6.1 =====================
string carpeta15 = Path.Combine(carpeta, "pbi-1-6-1");
DateTime evento15 = hoy.AddDays(-2).AddHours(9);
Notificacion NotificacionModelo(int id = 1, int usuario = 1, TipoNotificacion tipo = TipoNotificacion.RutinaAsignada,
    int origen = 1, string titulo = "Título", string mensaje = "Mensaje", DateTime? fecha = null, DateTime? lectura = null) =>
    new(id, usuario, tipo, origen, titulo, mensaje, fecha ?? evento15, lectura);
DatosNotificacion Datos15(int usuario = 1, int origen = 1, string titulo = "Título") =>
    new(usuario, TipoNotificacion.RutinaAsignada, origen, titulo, "Mensaje", evento15);
static NotificacionController NuevoNotificacionController(string ruta) => new(new NotificacionRepository(ruta));
static bool SonNotificaciones(IEnumerable<Notificacion> lista, params int[] ids) => lista.Select(n => n.Id).SequenceEqual(ids);
static string Marca(string ruta) => Huella(ruta) + File.GetLastWriteTimeUtc(ruta).Ticks;
static string Fecha15(DateTime fecha) => fecha.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);
static AsignacionRutina AsignacionModelo(int id, int usuario, int rutina, DateTime inicio, DateTime fin, int frecuencia = 2) =>
    new(id, usuario, 1, rutina, inicio, fin, frecuencia, null, inicio.AddDays(-1).AddHours(8));
// Rutinas 1 y 2 activas, y 3 eliminada lógicamente; los entrenadores son los de la sección 22.
(NotificadorRutinas Notificador, NotificacionController Notificaciones, AsignacionRutinaController Asignaciones, RutinaController Rutinas)
    Entorno15(string ruta)
{
    if (!File.Exists(Path.Combine(ruta, "rutinas.json")))
        new RutinaRepository(ruta).GuardarRutinas(new List<Rutina> {
            RutinaModelo(1, "Fuerza", EstadoRutina.Activa, DiaSemana.Lunes, DiaSemana.Miercoles),
            RutinaModelo(2, "Cardio", EstadoRutina.Activa, DiaSemana.Viernes),
            RutinaModelo(3, "Retirada", EstadoRutina.Eliminada, DiaSemana.Martes) });
    var rutinasEntorno = new RutinaController(new RutinaRepository(ruta), entrenadores5);
    var asignacionesEntorno = new AsignacionRutinaController(new AsignacionRutinaRepository(ruta),
        id => usuariosPrueba.GetValueOrDefault(id), entrenadores5, rutinasEntorno);
    var notificacionesEntorno = NuevoNotificacionController(ruta);
    return (new NotificadorRutinas(notificacionesEntorno, asignacionesEntorno, rutinasEntorno),
        notificacionesEntorno, asignacionesEntorno, rutinasEntorno);
}

Console.WriteLine("94. Modelo de notificaciones (PBI 1.6.1)");
Notificacion modelo94 = NotificacionModelo(titulo: "  Nueva rutina  ", mensaje: "  Detalle  ");
Comprobar(modelo94.Id == 1 && modelo94.IdUsuario == 1 && modelo94.Tipo == TipoNotificacion.RutinaAsignada &&
          modelo94.IdOrigen == 1 && modelo94.Fecha == evento15 && modelo94.FechaLectura == null && !modelo94.Leida,
    "Una notificación válida conserva sus datos y comienza sin leer");
Comprobar(modelo94.Titulo == "Nueva rutina" && modelo94.Mensaje == "Detalle", "El título y el mensaje se guardan sin espacios sobrantes");
Comprobar(NotificacionModelo(lectura: evento15).Leida && NotificacionModelo(lectura: evento15.AddHours(1)).Leida,
    "Leida se deduce de la fecha de lectura, que puede coincidir con la fecha de la notificación");
try
{
    NotificacionModelo(id: 0);
    Comprobar(false, "Identificador cero (no lanzó excepción)");
}
catch (ArgumentOutOfRangeException)
{
    Comprobar(true, "Identificador cero -> ArgumentOutOfRangeException");
}
DebeFallar(() => NotificacionModelo(usuario: 0), "pertenecer a un usuario", "Usuario cero");
DebeFallar(() => NotificacionModelo(tipo: (TipoNotificacion)99), "tipo de la notificación no es válido", "Tipo no definido");
DebeFallar(() => NotificacionModelo(origen: 0), "evento que la originó", "Origen cero");
foreach (string? vacio in new string?[] { null, "", "   " })
{
    DebeFallar(() => NotificacionModelo(titulo: vacio!), "título de la notificación es obligatorio", $"Título \"{vacio ?? "null"}\"");
    DebeFallar(() => NotificacionModelo(mensaje: vacio!), "mensaje de la notificación es obligatorio", $"Mensaje \"{vacio ?? "null"}\"");
}
Comprobar(NotificacionModelo(titulo: " " + new string('t', 100) + " ", mensaje: new string('m', 500)).Titulo.Length == 100,
    "Se aceptan 100 caracteres de título y 500 de mensaje, sin contar los espacios sobrantes");
DebeFallar(() => NotificacionModelo(titulo: new string('t', 101)), "no puede superar 100", "Título de 101 caracteres");
DebeFallar(() => NotificacionModelo(mensaje: new string('m', 501)), "no puede superar 500", "Mensaje de 501 caracteres");
DebeFallar(() => new Notificacion(1, 1, TipoNotificacion.RutinaAsignada, 1, "T", "M", default, null),
    "fecha de la notificación es obligatoria", "Fecha sin valor");
DebeFallar(() => NotificacionModelo(lectura: default(DateTime)), "fecha de lectura no es válida", "Fecha de lectura sin valor");
DebeFallar(() => NotificacionModelo(lectura: evento15.AddSeconds(-1)), "no puede ser anterior a la notificación",
    "Fecha de lectura anterior a la notificación");
Comprobar((int)TipoNotificacion.RutinaAsignada == 0 && (int)TipoNotificacion.MetaCumplida == 1 &&
          (int)TipoNotificacion.InsigniaLogro == 2 && (int)TipoNotificacion.MedicionRegistrada == 3 &&
          (int)TipoNotificacion.PagoRegistrado == 4 && (int)TipoNotificacion.MensualidadPorVencer == 5 &&
          (int)TipoNotificacion.MensualidadVencida == 6 && Enum.GetValues<TipoNotificacion>().Length == 7,
    "TipoNotificacion conserva los valores 0 a 3 y define exactamente PagoRegistrado = 4, MensualidadPorVencer = 5 y MensualidadVencida = 6");

Console.WriteLine("95. Registro de notificaciones y lotes");
string carpeta95 = Path.Combine(carpeta15, "registro");
string rutaNotificaciones95 = Path.Combine(carpeta95, "notificaciones.json");
var notificaciones95 = NuevoNotificacionController(carpeta95);
try
{
    _ = new NotificacionController(null!);
    Comprobar(false, "Repositorio null (no lanzó excepción)");
}
catch (ArgumentNullException)
{
    Comprobar(true, "El controlador rechaza un repositorio null");
}
try
{
    notificaciones95.Registrar(null!);
    Comprobar(false, "Lote null (no lanzó excepción)");
}
catch (ArgumentNullException)
{
    Comprobar(true, "Registrar rechaza un lote null");
}
Comprobar(notificaciones95.Registrar(new List<DatosNotificacion>()).Count == 0 && !File.Exists(rutaNotificaciones95),
    "Un lote vacío no registra nada ni crea el archivo");
DebeFallar(() => notificaciones95.Registrar(new[] { Datos15(), null! }), "notificaciones vacías", "Lote con un elemento null");
DebeFallar(() => notificaciones95.Registrar(new[] { Datos15(1, 1), Datos15(1, 1, "Otro título") }), "eventos repetidos",
    "Lote con el mismo evento dos veces");
DebeFallar(() => notificaciones95.Registrar(new[] { Datos15(1, 1), Datos15(1, 2, "") }), "obligatorio",
    "Lote con un elemento inválido después de uno válido");
Comprobar(notificaciones95.ObtenerNotificacionesUsuario(1).Count == 0 && !File.Exists(rutaNotificaciones95),
    "Un lote inválido no deja cambios parciales en memoria ni crea el archivo");
List<Notificacion> registradas95 = notificaciones95.Registrar(new[] { Datos15(1, 1), Datos15(1, 2), Datos15(2, 1) });
Comprobar(SonNotificaciones(registradas95, 1, 2, 3), "Los lotes inválidos no consumieron identificadores: el primer registro válido usa 1, 2 y 3");
Comprobar(registradas95[2].IdUsuario == 2 && registradas95[2].IdOrigen == 1,
    "El mismo evento puede notificarse a otro usuario");
Comprobar(SonNotificaciones(notificaciones95.Registrar(new[] { Datos15(1, 1), Datos15(1, 3) }), 4) &&
          new NotificacionRepository(carpeta95).CargarNotificaciones().Count == 4,
    "Un evento ya guardado se omite y solo se registra el nuevo");
string marca95 = Marca(rutaNotificaciones95);
Comprobar(notificaciones95.Registrar(new[] { Datos15(1, 1), Datos15(2, 1) }).Count == 0 && Marca(rutaNotificaciones95) == marca95,
    "Un lote solo con eventos ya guardados no registra nada ni escribe");
DebeFallar(() => notificaciones95.Registrar(new[] { Datos15(1, 1, "") }), "obligatorio",
    "Un evento ya guardado también pasa por las validaciones del modelo");
Comprobar(Marca(rutaNotificaciones95) == marca95 && notificaciones95.ObtenerNotificacionesUsuario(1).Count == 3,
    "Ese lote inválido no escribe ni cambia la memoria");
Comprobar(SonNotificaciones(notificaciones95.Registrar(new[] { Datos15(2, 9) }), 5),
    "Después de los lotes rechazados, el siguiente identificador continúa sin saltos");

Console.WriteLine("96. Generación de notificaciones al asignar rutinas");
foreach ((string nombre, Action crear) in new (string, Action)[] {
    ("notificaciones", () => new NotificadorRutinas(null!, asig, rutinas5)),
    ("asignaciones", () => new NotificadorRutinas(notificaciones95, null!, rutinas5)),
    ("rutinas", () => new NotificadorRutinas(notificaciones95, asig, null!)) })
{
    try
    {
        crear();
        Comprobar(false, $"Controlador de {nombre} null (no lanzó excepción)");
    }
    catch (ArgumentNullException)
    {
        Comprobar(true, $"El notificador rechaza un controlador de {nombre} null");
    }
}
string carpeta96 = Path.Combine(carpeta15, "asignar");
var entorno96 = Entorno15(carpeta96);
ResultadoAsignacion resultado96 = entorno96.Notificador.AsignarRutina(1, 1, 1, hoy, hoy.AddDays(27), 2, null);
Notificacion notificacion96 = entorno96.Notificaciones.ObtenerNotificacionesUsuario(1).Single();
Comprobar(!resultado96.NotificacionPendiente && new AsignacionRutinaRepository(carpeta96).CargarAsignaciones().Count == 1,
    "La asignación se guarda y la notificación no queda pendiente");
Comprobar(notificacion96.IdUsuario == 1 && notificacion96.Tipo == TipoNotificacion.RutinaAsignada &&
          notificacion96.IdOrigen == resultado96.Asignacion.Id && notificacion96.Fecha == resultado96.Asignacion.FechaCreacion &&
          !notificacion96.Leida,
    "La notificación corresponde al usuario y a la asignación, con la fecha del evento y sin leer");
Comprobar(notificacion96.Titulo == "Nueva rutina asignada" &&
          notificacion96.Mensaje == $"Se te asignó la rutina \"Fuerza\" del {Fecha15(hoy)} al {Fecha15(hoy.AddDays(27))}, " +
                                     "con una frecuencia de 2 días por semana.",
    $"Título y mensaje con fechas dd/MM/yyyy y \"N días\" -> \"{notificacion96.Mensaje}\"");
ResultadoAsignacion resultado96b = entorno96.Notificador.AsignarRutina(2, 1, 2, hoy.AddDays(3), hoy.AddDays(10), 1, null);
Comprobar(entorno96.Notificaciones.ObtenerNotificacionesUsuario(2).Single().Mensaje.EndsWith("con una frecuencia de 1 día por semana.") &&
          entorno96.Notificaciones.ObtenerNotificacionesUsuario(1).Count == 1 && !resultado96b.NotificacionPendiente,
    "Con frecuencia 1 se usa \"1 día\" y cada usuario recibe solo su notificación");
string marca96 = Marca(Path.Combine(carpeta96, "notificaciones.json"));
DebeFallar(() => entorno96.Notificador.AsignarRutina(1, 1, 1, hoy.AddDays(5), hoy.AddDays(8), 2, null), "no pueden coincidir",
    "Si las fechas coinciden, el error de la asignación se propaga sin cambios");
DebeFallar(() => entorno96.Notificador.AsignarRutina(1, 1, 3, hoy, hoy.AddDays(8), 2, null), "no está disponible para asignación",
    "Si la rutina está eliminada, el error de la asignación se propaga sin cambios");
DebeFallar(() => entorno96.Notificador.AsignarRutina(99, 1, 2, hoy, hoy.AddDays(8), 2, null), "no existe",
    "Si el usuario no existe, el error de la asignación se propaga sin cambios");
Comprobar(Marca(Path.Combine(carpeta96, "notificaciones.json")) == marca96 && entorno96.Asignaciones.ObtenerAsignaciones().Count == 2,
    "Una asignación fallida no genera notificaciones ni escribe archivos");

Console.WriteLine("97. Consultas, filtros y contador de no leídas");
string carpeta97 = Path.Combine(carpeta15, "consultas");
new NotificacionRepository(carpeta97).GuardarNotificaciones(new List<Notificacion> {
    NotificacionModelo(1, 1, origen: 1, fecha: evento15),
    NotificacionModelo(2, 1, origen: 2, fecha: evento15.AddHours(1), lectura: evento15.AddHours(2)),
    NotificacionModelo(3, 1, origen: 3, fecha: evento15.AddHours(1)),
    NotificacionModelo(4, 2, origen: 4, fecha: evento15.AddHours(3)) });
var notificaciones97 = NuevoNotificacionController(carpeta97);
Comprobar(SonNotificaciones(notificaciones97.ObtenerNotificacionesUsuario(1), 3, 2, 1),
    "Se ordenan de la más reciente a la más antigua y, a igual fecha, por identificador descendente");
Comprobar(SonNotificaciones(notificaciones97.ObtenerNotificacionesUsuario(1, leida: false), 3, 1) &&
          SonNotificaciones(notificaciones97.ObtenerNotificacionesUsuario(1, leida: true), 2) &&
          SonNotificaciones(notificaciones97.ObtenerNotificacionesUsuario(1, TipoNotificacion.RutinaAsignada), 3, 2, 1) &&
          SonNotificaciones(notificaciones97.ObtenerNotificacionesUsuario(1, TipoNotificacion.RutinaAsignada, false), 3, 1),
    "Filtros por estado de lectura y por tipo, solos y combinados");
Comprobar(notificaciones97.ContarNoLeidas(1) == 2 && notificaciones97.ContarNoLeidas(2) == 1 && notificaciones97.ContarNoLeidas(3) == 0,
    "El contador de no leídas considera solo las del usuario");
Comprobar(notificaciones97.ObtenerNotificacionesUsuario(3).Count == 0 &&
          NotificacionController.MensajeSinNotificaciones == "No tienes notificaciones.",
    "Un usuario sin notificaciones obtiene una lista vacía y existe un mensaje para mostrarlo");
DebeFallar(() => notificaciones97.ObtenerNotificacionesUsuario(0), "usuario seleccionado no es válido", "Consulta con usuario cero");
DebeFallar(() => notificaciones97.ContarNoLeidas(-1), "usuario seleccionado no es válido", "Contador con usuario negativo");
DebeFallar(() => notificaciones97.ObtenerNotificacionesUsuario(1, (TipoNotificacion)7), "tipo seleccionado no es válido",
    "Consulta con un tipo no definido");
List<Notificacion> consulta97 = notificaciones97.ObtenerNotificacionesUsuario(1);
consulta97.Clear();
Comprobar(notificaciones97.ObtenerNotificacionesUsuario(1).Count == 3, "Modificar la lista devuelta no cambia las notificaciones internas");
string carpetaSinNotificar97 = Path.Combine(carpeta97, "sin-notificar");
new AsignacionRutinaRepository(carpetaSinNotificar97).GuardarAsignaciones(new List<AsignacionRutina> {
    AsignacionModelo(1, 1, 1, hoy.AddDays(-30), hoy.AddDays(-5)) });
var entorno97 = Entorno15(carpetaSinNotificar97);
Comprobar(entorno97.Notificaciones.ObtenerNotificacionesUsuario(1).Count == 0 && entorno97.Notificaciones.ContarNoLeidas(1) == 0 &&
          !File.Exists(Path.Combine(carpetaSinNotificar97, "notificaciones.json")),
    "Las consultas no generan notificaciones ni escriben, aunque haya asignaciones sin notificar");

Console.WriteLine("98. Marcar notificaciones como leídas");
string carpeta98 = Path.Combine(carpeta15, "lectura");
string rutaNotificaciones98 = Path.Combine(carpeta98, "notificaciones.json");
new NotificacionRepository(carpeta98).GuardarNotificaciones(new List<Notificacion> {
    NotificacionModelo(1, 1, origen: 1),
    NotificacionModelo(2, 1, origen: 2, lectura: evento15.AddHours(1)),
    NotificacionModelo(3, 1, origen: 3),
    NotificacionModelo(4, 2, origen: 4),
    NotificacionModelo(5, 1, origen: 5) });
var notificaciones98 = NuevoNotificacionController(carpeta98);
DateTime antesLectura98 = DateTime.Now;
Notificacion leida98 = notificaciones98.MarcarComoLeida(1, 1);
Comprobar(leida98.Leida && leida98.FechaLectura >= antesLectura98 && leida98.FechaLectura <= DateTime.Now &&
          notificaciones98.ContarNoLeidas(1) == 2,
    "Marcar como leída registra la fecha de lectura y reduce el contador");
Comprobar(new NotificacionRepository(carpeta98).CargarNotificaciones().Single(n => n.Id == 1).FechaLectura == leida98.FechaLectura,
    "La lectura se guarda en el JSON");
string marca98 = Marca(rutaNotificaciones98);
Comprobar(notificaciones98.MarcarComoLeida(1, 1).FechaLectura == leida98.FechaLectura && Marca(rutaNotificaciones98) == marca98,
    "Marcar de nuevo una notificación leída conserva la fecha original y no escribe");
DebeFallar(() => notificaciones98.MarcarComoLeida(1, 4), "no existe", "No se puede marcar una notificación de otro usuario");
Comprobar(!notificaciones98.ObtenerNotificacionesUsuario(2).Single().Leida, "La notificación del otro usuario sigue sin leer");
DebeFallar(() => notificaciones98.MarcarComoLeida(1, 99), "no existe", "Notificación inexistente");
DebeFallar(() => notificaciones98.MarcarComoLeida(1, 0), "no es válida", "Notificación con identificador cero");
DebeFallar(() => notificaciones98.MarcarComoLeida(0, 1), "usuario seleccionado no es válido", "Marcar con usuario cero");
DebeFallar(() => notificaciones98.MarcarTodasComoLeidas(0), "usuario seleccionado no es válido", "Marcar todas con usuario cero");
Comprobar(notificaciones98.MarcarTodasComoLeidas(1) == 2 && notificaciones98.ContarNoLeidas(1) == 0 &&
          notificaciones98.ObtenerNotificacionesUsuario(1).Where(n => n.Id == 3 || n.Id == 5).Select(n => n.FechaLectura).Distinct().Count() == 1,
    "Marcar todas devuelve la cantidad marcada y usa una misma fecha de lectura");
Comprobar(notificaciones98.ContarNoLeidas(2) == 1 && notificaciones98.ObtenerNotificacionesUsuario(1).Single(n => n.Id == 2).FechaLectura == evento15.AddHours(1),
    "Marcar todas no afecta a otros usuarios ni cambia las ya leídas");
marca98 = Marca(rutaNotificaciones98);
Comprobar(notificaciones98.MarcarTodasComoLeidas(1) == 0 && Marca(rutaNotificaciones98) == marca98,
    "Si no hay notificaciones por marcar, no se escribe");
string carpetaFallo98 = Path.Combine(carpeta98, "fallo");
string rutaFallo98 = Path.Combine(carpetaFallo98, "notificaciones.json");
new NotificacionRepository(carpetaFallo98).GuardarNotificaciones(new List<Notificacion> {
    NotificacionModelo(1, 1, origen: 1), NotificacionModelo(2, 1, origen: 2) });
var notificacionesFallo98 = NuevoNotificacionController(carpetaFallo98);
string jsonAntesFallo98 = File.ReadAllText(rutaFallo98);
File.SetAttributes(rutaFallo98, FileAttributes.ReadOnly);
try
{
    foreach ((string descripcion, Action marcar) in new (string, Action)[] {
        ("una notificación", () => notificacionesFallo98.MarcarComoLeida(1, 1)),
        ("todas las notificaciones", () => notificacionesFallo98.MarcarTodasComoLeidas(1)) })
    {
        try
        {
            marcar();
            Comprobar(false, $"Se esperaba un error de escritura al marcar {descripcion}");
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            Comprobar(notificacionesFallo98.ContarNoLeidas(1) == 2 && File.ReadAllText(rutaFallo98) == jsonAntesFallo98,
                $"Si falla el guardado al marcar {descripcion}, la memoria y el JSON no cambian");
        }
    }
}
finally
{
    File.SetAttributes(rutaFallo98, FileAttributes.Normal);
}
// Una notificación con fecha futura produce una fecha de lectura anterior a la notificación.
string carpetaFutura98 = Path.Combine(carpeta98, "fecha-futura");
string rutaFutura98 = Path.Combine(carpetaFutura98, "notificaciones.json");
new NotificacionRepository(carpetaFutura98).GuardarNotificaciones(new List<Notificacion> {
    NotificacionModelo(1, 1, origen: 1), NotificacionModelo(2, 1, origen: 2, fecha: DateTime.Now.AddDays(1)) });
var notificacionesFutura98 = NuevoNotificacionController(carpetaFutura98);
string marcaFutura98 = Marca(rutaFutura98);
DebeFallar(() => notificacionesFutura98.MarcarComoLeida(1, 2), "no puede ser anterior", "Marcar con una fecha de lectura inválida");
DebeFallar(() => notificacionesFutura98.MarcarTodasComoLeidas(1), "no puede ser anterior",
    "Marcar todas cuando una de ellas tendría una fecha de lectura inválida");
Comprobar(notificacionesFutura98.ContarNoLeidas(1) == 2 && Marca(rutaFutura98) == marcaFutura98,
    "Una fecha de lectura inválida no produce cambios parciales ni escrituras");

Console.WriteLine("99. Persistencia y contenido de notificaciones.json");
var recargadas99 = NuevoNotificacionController(carpeta98);
Comprobar(notificaciones98.ObtenerNotificacionesUsuario(1).Concat(notificaciones98.ObtenerNotificacionesUsuario(2))
          .Zip(recargadas99.ObtenerNotificacionesUsuario(1).Concat(recargadas99.ObtenerNotificacionesUsuario(2)))
          .All(p => p.First.Id == p.Second.Id && p.First.IdUsuario == p.Second.IdUsuario && p.First.Tipo == p.Second.Tipo &&
                    p.First.IdOrigen == p.Second.IdOrigen && p.First.Titulo == p.Second.Titulo && p.First.Mensaje == p.Second.Mensaje &&
                    p.First.Fecha == p.Second.Fecha && p.First.FechaLectura == p.Second.FechaLectura) &&
          recargadas99.ObtenerNotificacionesUsuario(1).Count == 4,
    "Después de reiniciar se conservan todos los datos, incluida la fecha de lectura");
Comprobar(SonNotificaciones(recargadas99.Registrar(new[] { Datos15(1, 6) }), 6), "Después de reiniciar, el siguiente identificador continúa");
string json99 = File.ReadAllText(rutaNotificaciones98);
Comprobar(json99.Contains("\"Tipo\": \"RutinaAsignada\"") && json99.Contains("\"FechaLectura\": null") && !json99.Contains("Leida"),
    "El tipo se guarda como texto y Leida no se almacena en el JSON");
string carpetaDuplicados99 = Path.Combine(carpeta15, "duplicados");
new NotificacionRepository(carpetaDuplicados99).GuardarNotificaciones(new List<Notificacion> {
    NotificacionModelo(1, 1, origen: 1), NotificacionModelo(1, 1, origen: 2) });
DebeFallarOperacion(() => NuevoNotificacionController(carpetaDuplicados99), "identificadores repetidos",
    "Un archivo con identificadores repetidos no se carga");
new NotificacionRepository(carpetaDuplicados99).GuardarNotificaciones(new List<Notificacion> {
    NotificacionModelo(1, 1, origen: 1), NotificacionModelo(2, 1, origen: 1) });
DebeFallarOperacion(() => NuevoNotificacionController(carpetaDuplicados99), "más de una vez",
    "Un archivo con un mismo evento notificado dos veces no se carga");

Console.WriteLine("100. Recuperación desde respaldos");
string carpeta100 = Path.Combine(carpeta15, "respaldo");
string rutaNotificaciones100 = Path.Combine(carpeta100, "notificaciones.json");
new NotificacionRepository(carpeta100).GuardarNotificaciones(new List<Notificacion> { NotificacionModelo(1, 1, origen: 1) });
new NotificacionRepository(carpeta100).GuardarNotificaciones(new List<Notificacion> {
    NotificacionModelo(1, 1, origen: 1), NotificacionModelo(2, 1, origen: 2) });
File.WriteAllText(rutaNotificaciones100, "[ dañado");
var entorno100 = Entorno15(carpeta100);
Comprobar(entorno100.Notificaciones.DatosRecuperadosDelRespaldo && SonNotificaciones(entorno100.Notificaciones.ObtenerNotificacionesUsuario(1), 1) &&
          entorno100.Notificaciones.ContarNoLeidas(1) == 1,
    "Si el archivo está dañado se cargan las notificaciones del respaldo y las consultas funcionan");
DebeFallarOperacion(() => entorno100.Notificaciones.Registrar(new[] { Datos15(1, 9) }), "copia de respaldo",
    "Con notificaciones del respaldo no se registran nuevas");
DebeFallarOperacion(() => entorno100.Notificaciones.MarcarComoLeida(1, 1), "copia de respaldo",
    "Con notificaciones del respaldo no se marca una como leída");
DebeFallarOperacion(() => entorno100.Notificaciones.MarcarTodasComoLeidas(1), "copia de respaldo",
    "Con notificaciones del respaldo no se marcan todas como leídas");
Comprobar(entorno100.Notificaciones.ContarNoLeidas(1) == 1 && entorno100.Notificaciones.ObtenerNotificacionesUsuario(1).Count == 1 &&
          File.ReadAllText(rutaNotificaciones100) == "[ dañado",
    "Los bloqueos no cambian la memoria ni el archivo");
ResultadoAsignacion resultado100 = entorno100.Notificador.AsignarRutina(1, 1, 1, hoy, hoy.AddDays(6), 2, null);
Comprobar(resultado100.NotificacionPendiente && new AsignacionRutinaRepository(carpeta100).CargarAsignaciones().Count == 1 &&
          File.ReadAllText(rutaNotificaciones100) == "[ dañado" && entorno100.Notificaciones.ObtenerNotificacionesUsuario(1).Count == 1,
    "Con notificaciones del respaldo, la asignación se guarda y la notificación queda pendiente sin intentar escribirla");
string carpetaAsignacionesRespaldo100 = Path.Combine(carpeta100, "asignaciones-respaldo");
new AsignacionRutinaRepository(carpetaAsignacionesRespaldo100).GuardarAsignaciones(new List<AsignacionRutina> {
    AsignacionModelo(1, 1, 1, hoy.AddDays(-20), hoy.AddDays(-10)) });
new AsignacionRutinaRepository(carpetaAsignacionesRespaldo100).GuardarAsignaciones(new List<AsignacionRutina> {
    AsignacionModelo(1, 1, 1, hoy.AddDays(-20), hoy.AddDays(-10)), AsignacionModelo(2, 1, 2, hoy.AddDays(-9), hoy.AddDays(-1)) });
File.WriteAllText(Path.Combine(carpetaAsignacionesRespaldo100, "asignaciones_rutinas.json"), "[ dañado");
var entornoAsignaciones100 = Entorno15(carpetaAsignacionesRespaldo100);
List<Notificacion> sincronizadas100 = entornoAsignaciones100.Notificador.SincronizarNotificaciones(1);
Comprobar(entornoAsignaciones100.Asignaciones.ObtenerAsignaciones().Count == 1 && sincronizadas100.Count == 1 &&
          sincronizadas100[0].IdOrigen == 1,
    "Con asignaciones recuperadas del respaldo, la sincronización notifica las asignaciones disponibles");

Console.WriteLine("101. Fallos, reintentos y sincronización");
string carpeta101 = Path.Combine(carpeta15, "reintentos");
string rutaNotificaciones101 = Path.Combine(carpeta101, "notificaciones.json");
var entorno101 = Entorno15(carpeta101);
entorno101.Notificador.AsignarRutina(2, 1, 2, hoy, hoy.AddDays(6), 1, null);
string jsonAntesFallo101 = File.ReadAllText(rutaNotificaciones101);
ResultadoAsignacion pendiente101;
File.SetAttributes(rutaNotificaciones101, FileAttributes.ReadOnly);
try
{
    pendiente101 = entorno101.Notificador.AsignarRutina(1, 1, 1, hoy, hoy.AddDays(27), 2, null);
}
finally
{
    File.SetAttributes(rutaNotificaciones101, FileAttributes.Normal);
}
Comprobar(pendiente101.NotificacionPendiente && new AsignacionRutinaRepository(carpeta101).CargarAsignaciones().Count == 2,
    "Si falla el guardado de la notificación, la asignación queda guardada y la notificación pendiente");
Comprobar(entorno101.Notificaciones.ObtenerNotificacionesUsuario(1).Count == 0 && File.ReadAllText(rutaNotificaciones101) == jsonAntesFallo101,
    "La notificación fallida no queda en memoria ni en el JSON");
Comprobar(NotificadorRutinas.AvisoNotificacionPendiente ==
          "La rutina se asignó correctamente, pero no se pudo generar la notificación. Se generará más adelante.",
    "Existe un aviso para informar que la notificación quedó pendiente");
List<Notificacion> recuperadas101 = entorno101.Notificador.SincronizarNotificaciones(1);
Comprobar(recuperadas101.Count == 1 && recuperadas101[0].Id == 2 && recuperadas101[0].IdOrigen == pendiente101.Asignacion.Id &&
          recuperadas101[0].Fecha == pendiente101.Asignacion.FechaCreacion,
    "La sincronización genera exactamente la notificación pendiente, con la fecha original y sin saltar identificadores");
string marca101 = Marca(rutaNotificaciones101);
Comprobar(entorno101.Notificador.SincronizarNotificaciones(1).Count == 0 && Marca(rutaNotificaciones101) == marca101 &&
          entorno101.Asignaciones.ObtenerAsignaciones().Count == 2,
    "Repetir la sincronización no duplica notificaciones, no escribe y no crea asignaciones");
DebeFallar(() => entorno101.Notificador.SincronizarNotificaciones(0), "usuario seleccionado no es válido", "Sincronizar con usuario cero");
Notificacion leida101 = entorno101.Notificaciones.MarcarComoLeida(1, recuperadas101[0].Id);
Rutina fuerza101 = entorno101.Rutinas.ObtenerRutinaPorId(1)!;
Modificar(entorno101.Rutinas, 1, ConservarTodos(fuerza101), nombre: "Fuerza total");
Notificacion conservada101 = entorno101.Notificaciones.ObtenerNotificacionesUsuario(1).Single();
Comprobar(entorno101.Notificador.SincronizarNotificaciones(1).Count == 0 && conservada101.Mensaje == recuperadas101[0].Mensaje &&
          conservada101.Mensaje.Contains("\"Fuerza\"") && conservada101.Fecha == recuperadas101[0].Fecha &&
          conservada101.FechaLectura == leida101.FechaLectura,
    "Una notificación ya guardada conserva su mensaje, su fecha y su lectura aunque la rutina cambie de nombre");
File.SetAttributes(rutaNotificaciones101, FileAttributes.ReadOnly);
ResultadoAsignacion pendienteCardio101;
try
{
    pendienteCardio101 = entorno101.Notificador.AsignarRutina(1, 1, 2, hoy.AddDays(30), hoy.AddDays(40), 1, null);
}
finally
{
    File.SetAttributes(rutaNotificaciones101, FileAttributes.Normal);
}
Rutina cardio101 = entorno101.Rutinas.ObtenerRutinaPorId(2)!;
Modificar(entorno101.Rutinas, 2, ConservarTodos(cardio101), nombre: "Cardio intenso", dias: new[] { DiaSemana.Viernes });
List<Notificacion> renombrada101 = entorno101.Notificador.SincronizarNotificaciones(1);
Comprobar(pendienteCardio101.NotificacionPendiente && renombrada101.Count == 1 && renombrada101[0].Mensaje.Contains("\"Cardio intenso\""),
    "Si la rutina cambia de nombre antes de sincronizar, la notificación pendiente usa el nombre vigente");
string carpetaHistorial101 = Path.Combine(carpeta101, "historial");
new AsignacionRutinaRepository(carpetaHistorial101).GuardarAsignaciones(new List<AsignacionRutina> {
    AsignacionModelo(1, 1, 3, hoy.AddDays(-40), hoy.AddDays(-20)),
    AsignacionModelo(2, 1, 99, hoy.AddDays(-15), hoy.AddDays(-5), frecuencia: 1),
    AsignacionModelo(3, 2, 1, hoy.AddDays(-15), hoy.AddDays(-5)) });
var entornoHistorial101 = Entorno15(carpetaHistorial101);
List<Notificacion> historial101 = entornoHistorial101.Notificador.SincronizarNotificaciones(1);
List<AsignacionRutina> finalizadas101 = entornoHistorial101.Asignaciones.ObtenerAsignacionesPorUsuario(1);
Comprobar(finalizadas101.All(a => a.Estado == EstadoAsignacion.Finalizada) && SonNotificaciones(historial101, 1, 2) &&
          historial101.Select(n => n.IdOrigen).SequenceEqual(new[] { 1, 2 }) &&
          historial101.All(n => n.Fecha == finalizadas101.Single(a => a.Id == n.IdOrigen).FechaCreacion),
    "Las asignaciones finalizadas también se notifican, en orden y con su fecha original");
Comprobar(historial101[0].Mensaje == $"Se te asignó la rutina \"Retirada\" del {Fecha15(hoy.AddDays(-40))} al {Fecha15(hoy.AddDays(-20))}, " +
                                     "con una frecuencia de 2 días por semana.",
    "Una rutina eliminada lógicamente conserva su nombre en la notificación");
Comprobar(historial101[1].Mensaje == $"Se te asignó una rutina del {Fecha15(hoy.AddDays(-15))} al {Fecha15(hoy.AddDays(-5))}, " +
                                     "con una frecuencia de 1 día por semana.",
    "Si la rutina no existe, la notificación se genera sin inventar su nombre");
Comprobar(entornoHistorial101.Notificaciones.ObtenerNotificacionesUsuario(2).Count == 0,
    "La sincronización solo genera las notificaciones del usuario indicado");
// Un identificador máximo agota la numeración y provoca un error que no es de almacenamiento.
string carpetaInesperado101 = Path.Combine(carpeta101, "error-inesperado");
string rutaInesperado101 = Path.Combine(carpetaInesperado101, "notificaciones.json");
new NotificacionRepository(carpetaInesperado101).GuardarNotificaciones(new List<Notificacion> {
    NotificacionModelo(int.MaxValue, 2, origen: 50) });
var entornoInesperado101 = Entorno15(carpetaInesperado101);
string jsonInesperado101 = File.ReadAllText(rutaInesperado101);
try
{
    entornoInesperado101.Notificador.AsignarRutina(1, 1, 1, hoy, hoy.AddDays(6), 2, null);
    Comprobar(false, "Se esperaba un error inesperado al notificar");
}
catch (InvalidOperationException ex)
{
    Comprobar(ex.Message.Contains("se asignó correctamente") && ex.InnerException is ArgumentOutOfRangeException,
        $"Un error inesperado no se oculta: indica que la asignación se guardó y conserva la excepción original -> \"{ex.Message}\"");
    Comprobar(new AsignacionRutinaRepository(carpetaInesperado101).CargarAsignaciones().Count == 1 &&
              File.ReadAllText(rutaInesperado101) == jsonInesperado101,
        "Tras el error inesperado, la asignación sigue guardada y las notificaciones no cambian");
}
Comprobar(!File.Exists(Path.Combine(rutaReal, "notificaciones.json")),
    "Las pruebas no crean notificaciones.json en la carpeta real");

// ===================== PBI 1.6.2 =====================
string carpeta16 = Path.Combine(carpeta, "pbi-1-6-2");
DateTime limite16 = hoy.AddDays(30);
(NotificadorLogros Notificador, MetaController Metas, InsigniaController Insignias, NotificacionController Notificaciones)
    Entorno16(string ruta, NotificacionController? notificacionesCompartidas = null)
{
    var metasEntorno = NuevoMetaController(ruta);
    var insigniasEntorno = new InsigniaController(new InsigniaUsuarioRepository(ruta), metasEntorno);
    var notificacionesEntorno = notificacionesCompartidas ?? NuevoNotificacionController(ruta);
    return (new NotificadorLogros(metasEntorno, insigniasEntorno, notificacionesEntorno), metasEntorno, insigniasEntorno, notificacionesEntorno);
}
static string MensajeMeta16(string descripcion, string actual, string objetivo, string unidad) =>
    $"¡Felicidades! Cumpliste tu meta \"{descripcion}\": registraste {actual} {unidad} y tu objetivo era {objetivo} {unidad}. ¡Sigue así!";
// Proyección completa para comparar notificaciones antes y después de una operación.
static List<(int, int, TipoNotificacion, int, string, string, DateTime, DateTime?)> Instantanea16(NotificacionController c, int usuario) =>
    c.ObtenerNotificacionesUsuario(usuario).Select(n => (n.Id, n.IdUsuario, n.Tipo, n.IdOrigen, n.Titulo, n.Mensaje, n.Fecha, n.FechaLectura)).ToList();
static void ConArchivoBloqueado16(string ruta, Action accion)
{
    File.SetAttributes(ruta, FileAttributes.ReadOnly);
    try { accion(); }
    finally { File.SetAttributes(ruta, FileAttributes.Normal); }
}

Console.WriteLine("102. Tipos de notificación y compatibilidad (PBI 1.6.2)");
Comprobar(Enum.GetNames<TipoNotificacion>().SequenceEqual(new[] { "RutinaAsignada", "MetaCumplida", "InsigniaLogro", "MedicionRegistrada",
        "PagoRegistrado", "MensualidadPorVencer", "MensualidadVencida" }),
    "Los tipos nuevos se agregaron al final y RutinaAsignada conserva su posición");
string carpeta102 = Path.Combine(carpeta16, "compatibilidad");
var metas102 = NuevoMetaController(carpeta102);
var insignias102 = new InsigniaController(new InsigniaUsuarioRepository(carpeta102), metas102);
foreach ((string nombre, Action crear) in new (string, Action)[] {
    ("metas", () => new NotificadorLogros(null!, insignias102, notificaciones95)),
    ("insignias", () => new NotificadorLogros(metas102, null!, notificaciones95)),
    ("notificaciones", () => new NotificadorLogros(metas102, insignias102, null!)) })
{
    try
    {
        crear();
        Comprobar(false, $"Controlador de {nombre} null (no lanzó excepción)");
    }
    catch (ArgumentNullException)
    {
        Comprobar(true, $"El notificador de logros rechaza un controlador de {nombre} null");
    }
}
var rutinas102 = Entorno15(carpeta102);
rutinas102.Notificador.AsignarRutina(1, 1, 1, hoy, hoy.AddDays(6), 2, null);
rutinas102.Notificaciones.MarcarComoLeida(1, 1);
var logros102 = Entorno16(carpeta102, rutinas102.Notificaciones);
Comprobar(!logros102.Insignias.DatosRecuperadosDelRespaldo && !logros102.Metas.DatosRecuperadosDelRespaldo,
    "Con archivos válidos, los controladores indican que no hay datos recuperados del respaldo");
var rutina102Antes = Instantanea16(rutinas102.Notificaciones, 1);
MetaPersonal meta102 = logros102.Metas.RegistrarMeta(1, "Leer", "libros", 0m, 2m, limite16);
ResultadoProgreso progreso102 = logros102.Notificador.ActualizarProgreso(meta102.Id, 2m);
Comprobar(progreso102.Logros.NotificacionesGeneradas.Select(n => n.Id).SequenceEqual(new[] { 2, 3, 4 }) &&
          rutinas102.Notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.RutinaAsignada).Count == 1,
    "Las notificaciones de logros continúan la numeración del archivo existente de rutinas");
Comprobar(Instantanea16(rutinas102.Notificaciones, 1).Where(n => n.Item3 == TipoNotificacion.RutinaAsignada).SequenceEqual(
              rutina102Antes) && logros102.Notificador.SincronizarNotificaciones(1).NotificacionesGeneradas.Count == 0 &&
          Instantanea16(rutinas102.Notificaciones, 1).Where(n => n.Item3 == TipoNotificacion.RutinaAsignada).SequenceEqual(rutina102Antes),
    "Actualizar metas y sincronizar logros no modifica las notificaciones de rutinas ni su lectura");
ResultadoAsignacion cardio102 = rutinas102.Notificador.AsignarRutina(1, 1, 2, hoy, hoy.AddDays(6), 1, null);
Comprobar(!cardio102.NotificacionPendiente &&
          SonNotificaciones(rutinas102.Notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.RutinaAsignada), 5, 1),
    "Las notificaciones de rutinas siguen generándose junto a las de logros");
var recargadas102 = NuevoNotificacionController(carpeta102);
Comprobar(recargadas102.ObtenerNotificacionesUsuario(1).Select(n => n.Tipo).Distinct().OrderBy(t => t)
              .SequenceEqual(new[] { TipoNotificacion.RutinaAsignada, TipoNotificacion.MetaCumplida, TipoNotificacion.InsigniaLogro }),
    "Un mismo notificaciones.json guarda y recupera los tres tipos");

Console.WriteLine("103. Notificaciones de metas alcanzadas");
string carpeta103 = Path.Combine(carpeta16, "metas");
var entorno103 = Entorno16(carpeta103);
MetaPersonal correr103 = entorno103.Metas.RegistrarMeta(1, "Correr", "km", 0m, 10m, limite16);
ResultadoProgreso parcial103 = entorno103.Notificador.ActualizarProgreso(correr103.Id, 5m);
Comprobar(parcial103.Meta.ValorActual == 5m && parcial103.Meta.FechaCumplimiento == null && parcial103.Logros == ResultadoLogros.Vacio &&
          parcial103.Logros.InsigniasOtorgadas != null && parcial103.Logros.InsigniasOtorgadas.Count == 0 &&
          parcial103.Logros.NotificacionesGeneradas != null && parcial103.Logros.NotificacionesGeneradas.Count == 0,
    "Un avance que no cumple la meta devuelve un resultado vacío, sin colecciones null");
Comprobar(!File.Exists(Path.Combine(carpeta103, "insignias_usuarios.json")) && !File.Exists(Path.Combine(carpeta103, "notificaciones.json")),
    "Un avance que no cumple la meta no evalúa insignias ni genera notificaciones");
ResultadoProgreso cumplida103 = entorno103.Notificador.ActualizarProgreso(correr103.Id, 12.5m);
Notificacion notificacion103 = entorno103.Notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.MetaCumplida).Single();
Comprobar(cumplida103.Meta.FechaCumplimiento != null && !cumplida103.Logros.NotificacionesPendientes && !cumplida103.Logros.InsigniasPendientes &&
          new MetaRepository(carpeta103).CargarMetas().Single().FechaCumplimiento == cumplida103.Meta.FechaCumplimiento,
    "Al cumplir la meta se guarda y no quedan pendientes");
Comprobar(notificacion103.IdUsuario == 1 && notificacion103.IdOrigen == correr103.Id &&
          notificacion103.Fecha == cumplida103.Meta.FechaCumplimiento && notificacion103.Titulo == "¡Meta cumplida!" && !notificacion103.Leida,
    "La notificación corresponde al usuario y a la meta, con la fecha de cumplimiento y sin leer");
Comprobar(notificacion103.Mensaje == MensajeMeta16("Correr", "12,5", "10", "km") && notificacion103.Mensaje.EndsWith("así!"),
    $"Meta de incremento superada: muestra el valor real -> \"{notificacion103.Mensaje}\"");
MetaPersonal peso103 = entorno103.Metas.RegistrarMeta(1, "Bajar peso", "kg", 80m, 70m, limite16);
entorno103.Notificador.ActualizarProgreso(peso103.Id, 69.5m);
Comprobar(entorno103.Notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.MetaCumplida)
              .Single(n => n.IdOrigen == peso103.Id).Mensaje == MensajeMeta16("Bajar peso", "69,5", "70", "kg"),
    "Meta de disminución: el mensaje usa los mismos términos");
MetaPersonal tiempo103 = entorno103.Metas.RegistrarMeta(1, "Reducir tiempo", "min", 20m, 10m, limite16);
MetaPersonal minima103 = entorno103.Metas.RegistrarMeta(1, "Primer paso", "km", 0m, 0.01m, limite16);
entorno103.Notificador.ActualizarProgreso(tiempo103.Id, 9.99m);
entorno103.Notificador.ActualizarProgreso(minima103.Id, 0.01m);
List<Notificacion> metas103 = entorno103.Notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.MetaCumplida);
Comprobar(metas103.Single(n => n.IdOrigen == tiempo103.Id).Mensaje == MensajeMeta16("Reducir tiempo", "9,99", "10", "min") &&
          metas103.Single(n => n.IdOrigen == minima103.Id).Mensaje == MensajeMeta16("Primer paso", "0,01", "0,01", "km"),
    "Los valores se muestran exactos con su coma decimal, sin redondear 9,99 a 10");
string carpetaMaxima103 = Path.Combine(carpeta103, "longitud-maxima");
DateTime cumplimientoMaximo103 = hoy.AddDays(-5).AddHours(10);
new MetaRepository(carpetaMaxima103).GuardarMetas(new List<MetaPersonal> {
    new(1, 1, new string('d', MetaPersonal.LongitudMaximaDescripcion), new string('u', MetaPersonal.LongitudMaximaUnidad),
        0m, 999999.99m, MetaPersonal.ValorMaximo, hoy.AddDays(-1), hoy.AddDays(-10), cumplimientoMaximo103, cumplimientoMaximo103) });
Notificacion maxima103 = Entorno16(carpetaMaxima103).Notificador.SincronizarNotificaciones(1).NotificacionesGeneradas
    .Single(n => n.Tipo == TipoNotificacion.MetaCumplida);
Comprobar(maxima103.Mensaje.Length <= Notificacion.LongitudMaximaMensaje && maxima103.Mensaje.Contains("registraste 1000000 ") &&
          maxima103.Mensaje.Contains("era 999999,99 "),
    $"Con descripción, unidad y valores máximos el mensaje mide {maxima103.Mensaje.Length} de {Notificacion.LongitudMaximaMensaje} caracteres");
string marca103 = Marca(Path.Combine(carpeta103, "notificaciones.json"));
DebeFallar(() => entorno103.Notificador.ActualizarProgreso(correr103.Id, 15m), "ya fue cumplida",
    "Si la actualización falla, su error se propaga sin cambios");
DebeFallar(() => entorno103.Notificador.ActualizarProgreso(99, 15m), "no existe", "Meta inexistente");
Comprobar(Marca(Path.Combine(carpeta103, "notificaciones.json")) == marca103, "Una actualización fallida no genera notificaciones");

Console.WriteLine("104. Notificaciones de insignias por logros");
string carpeta104 = Path.Combine(carpeta16, "insignias");
var entorno104 = Entorno16(carpeta104);
MetaPersonal nadar104 = entorno104.Metas.RegistrarMeta(1, "Nadar", "m", 0m, 10m, limite16);
ResultadoLogros logros104 = entorno104.Notificador.ActualizarProgreso(nadar104.Id, 10m).Logros;
Comprobar(logros104.InsigniasOtorgadas.Select(i => i.Insignia.Id).SequenceEqual(new[] { CatalogoInsignias.PrimerLogro, CatalogoInsignias.AntesDeTiempo }),
    "Cumplir la primera meta el mismo día otorga Primer logro y Antes de tiempo");
Comprobar(logros104.NotificacionesGeneradas.Select(n => (n.Id, n.Tipo, n.IdOrigen)).SequenceEqual(new[] {
              (1, TipoNotificacion.MetaCumplida, nadar104.Id), (2, TipoNotificacion.InsigniaLogro, CatalogoInsignias.PrimerLogro),
              (3, TipoNotificacion.InsigniaLogro, CatalogoInsignias.AntesDeTiempo) }),
    "La meta y sus insignias se registran en un solo lote, primero la meta y con identificadores consecutivos");
InsigniaObtenida primerLogro104 = logros104.InsigniasOtorgadas[0];
Notificacion insignia104 = logros104.NotificacionesGeneradas[1];
Comprobar(insignia104.Titulo == "¡Nueva insignia!" && insignia104.Mensaje == primerLogro104.Mensaje &&
          insignia104.Fecha == primerLogro104.FechaObtencion && insignia104.IdUsuario == 1,
    $"La insignia reutiliza su mensaje y su fecha de obtención -> \"{insignia104.Mensaje}\"");
Comprobar(nadar104.Id == 1 && entorno104.Notificaciones.ObtenerNotificacionesUsuario(1).Count(n => n.IdOrigen == 1) == 2,
    "La meta 1 y la insignia 1 coexisten: son eventos de distinto tipo");
Comprobar(entorno104.Notificaciones.ObtenerNotificacionesUsuario(2).Count == 0, "Otro usuario no recibe estas notificaciones");
string carpetaVarias104 = Path.Combine(carpeta104, "varias");
new MetaRepository(carpetaVarias104).GuardarMetas(Enumerable.Range(1, 4).Select(Retro13).ToList());
var varias104 = Entorno16(carpetaVarias104);
varias104.Notificador.SincronizarNotificaciones(1);
MetaPersonal quinta104 = varias104.Metas.RegistrarMeta(1, "Quinta", "km", 0m, 5m, limite16);
ResultadoLogros quintaLogros104 = varias104.Notificador.ActualizarProgreso(quinta104.Id, 5m).Logros;
Comprobar(quintaLogros104.InsigniasOtorgadas.Select(i => i.Insignia.Id).SequenceEqual(new[] { CatalogoInsignias.Constancia, CatalogoInsignias.AntesDeTiempo }) &&
          quintaLogros104.NotificacionesGeneradas.Count == 3 &&
          quintaLogros104.NotificacionesGeneradas.Select(n => n.Id).SequenceEqual(Enumerable.Range(quintaLogros104.NotificacionesGeneradas[0].Id, 3)),
    "Una operación que otorga varias insignias las notifica junto con la meta, en un solo lote");
string carpetaIncumplimiento104 = Path.Combine(carpeta104, "incumplimiento");
new MetaRepository(carpetaIncumplimiento104).GuardarMetas(Vencidas14(5).Append(Retro13(6)).ToList());
var incumplimiento104 = Entorno16(carpetaIncumplimiento104);
ResultadoLogros sinIncumplimiento104 = incumplimiento104.Notificador.SincronizarNotificaciones(1);
Comprobar(incumplimiento104.Insignias.ObtenerInsigniasUsuario(1, TipoInsignia.Incumplimiento).Count == 0 &&
          sinIncumplimiento104.InsigniasOtorgadas.All(i => i.Insignia.Tipo == TipoInsignia.Logro) &&
          incumplimiento104.Notificaciones.ObtenerNotificacionesUsuario(1).All(n => n.Tipo != TipoNotificacion.RutinaAsignada) &&
          incumplimiento104.Notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.MetaCumplida).Single().IdOrigen == 6,
    "Las metas vencidas no se notifican ni se evalúan insignias por incumplimiento");

Console.WriteLine("105. Sincronización retroactiva y prevención de duplicados");
string carpeta105 = Path.Combine(carpeta16, "retroactiva");
string rutaNotificaciones105 = Path.Combine(carpeta105, "notificaciones.json");
new MetaRepository(carpeta105).GuardarMetas(Enumerable.Range(1, 10).Select(Retro13).ToList());
var entorno105 = Entorno16(carpeta105);
List<InsigniaObtenida> previas105 = entorno105.Insignias.EvaluarInsignias(1);
ResultadoLogros retro105 = entorno105.Notificador.SincronizarNotificaciones(1);
Comprobar(previas105.Count == 5 && retro105.InsigniasOtorgadas.Count == 0 && retro105.NotificacionesGeneradas.Count == 15,
    "Las insignias ya obtenidas solo se notifican: no figuran como otorgadas en la sincronización");
List<Notificacion> metasRetro105 = retro105.NotificacionesGeneradas.Where(n => n.Tipo == TipoNotificacion.MetaCumplida).ToList();
List<Notificacion> insigniasRetro105 = retro105.NotificacionesGeneradas.Where(n => n.Tipo == TipoNotificacion.InsigniaLogro).ToList();
Comprobar(metasRetro105.Select(n => n.IdOrigen).SequenceEqual(new[] { 1, 2, 3, 4, 6, 5, 7, 8, 9, 10 }) &&
          metasRetro105.All(n => n.Fecha == entorno105.Metas.ObtenerMetaPorId(n.IdOrigen)!.FechaCumplimiento),
    "Las metas se notifican por fecha de cumplimiento y luego por ID, con su fecha original");
List<InsigniaObtenida> guardadas105 = entorno105.Insignias.ObtenerInsigniasUsuario(1, TipoInsignia.Logro);
Comprobar(insigniasRetro105.Select(n => (n.IdOrigen, n.Fecha)).SequenceEqual(guardadas105.Select(i => (i.Insignia.Id, i.FechaObtencion))) &&
          retro105.NotificacionesGeneradas.Select(n => n.Id).SequenceEqual(Enumerable.Range(1, 15)),
    "Las insignias se notifican después de las metas, con su fecha de obtención y sin saltar identificadores");
string marca105 = Marca(rutaNotificaciones105);
ResultadoLogros repetida105 = entorno105.Notificador.SincronizarNotificaciones(1);
Comprobar(repetida105.InsigniasOtorgadas.Count == 0 && repetida105.NotificacionesGeneradas.Count == 0 && Marca(rutaNotificaciones105) == marca105,
    "Repetir la sincronización no duplica notificaciones ni escribe");
entorno105.Notificaciones.MarcarComoLeida(1, 1);
entorno105.Notificaciones.MarcarComoLeida(1, 15);
var antes105 = Instantanea16(entorno105.Notificaciones, 1);
entorno105.Notificador.SincronizarNotificaciones(1);
Comprobar(Instantanea16(entorno105.Notificaciones, 1).SequenceEqual(antes105) && entorno105.Notificaciones.ContarNoLeidas(1) == 13,
    "Las notificaciones existentes conservan su mensaje, su fecha y su estado de lectura");
DebeFallar(() => entorno105.Notificador.SincronizarNotificaciones(0), "usuario seleccionado no es válido", "Sincronizar con usuario cero");

Console.WriteLine("106. Consultas de notificaciones de logros");
Comprobar(entorno105.Notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.MetaCumplida).Count == 10 &&
          entorno105.Notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.InsigniaLogro).Count == 5 &&
          entorno105.Notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.RutinaAsignada).Count == 0,
    "El filtro por tipo separa metas cumplidas, insignias y rutinas");
Comprobar(SonNotificaciones(entorno105.Notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.InsigniaLogro, true), 15) &&
          entorno105.Notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.MetaCumplida, false).Count == 9,
    "Los filtros por tipo y estado de lectura se combinan");
Comprobar(entorno105.Notificaciones.ObtenerNotificacionesUsuario(1).Take(2).Select(n => n.Id).SequenceEqual(new[] { 15, 10 }),
    "Con la misma fecha, la insignia aparece encima de la meta que la originó");
string carpetaSinSincronizar106 = Path.Combine(carpeta16, "sin-sincronizar");
new MetaRepository(carpetaSinSincronizar106).GuardarMetas(Enumerable.Range(1, 3).Select(Retro13).ToList());
var sinSincronizar106 = Entorno16(carpetaSinSincronizar106);
Comprobar(sinSincronizar106.Notificaciones.ObtenerNotificacionesUsuario(1).Count == 0 && sinSincronizar106.Notificaciones.ContarNoLeidas(1) == 0 &&
          sinSincronizar106.Insignias.ObtenerInsigniasUsuario(1).Count == 0 &&
          !File.Exists(Path.Combine(carpetaSinSincronizar106, "notificaciones.json")) &&
          !File.Exists(Path.Combine(carpetaSinSincronizar106, "insignias_usuarios.json")),
    "Las consultas no evalúan insignias, no generan notificaciones y no escriben");
int cantidad106 = entorno105.Notificaciones.ObtenerNotificacionesUsuario(1).Count;
bool soloLectura106 = true;
foreach (Action modificar in new Action[] {
    () => ((IList<InsigniaObtenida>)quintaLogros104.InsigniasOtorgadas).Clear(),
    () => ((IList<Notificacion>)retro105.NotificacionesGeneradas).Clear(),
    () => ((IList<InsigniaObtenida>)ResultadoLogros.Vacio.InsigniasOtorgadas).Add(primerLogro104) })
{
    try { modificar(); soloLectura106 = false; }
    catch (NotSupportedException)
    {
        // Es lo esperado: la colección es de solo lectura.
    }
}
Comprobar(soloLectura106 && retro105.NotificacionesGeneradas.Count == 15 && entorno105.Notificaciones.ObtenerNotificacionesUsuario(1).Count == cantidad106,
    "Las colecciones de los resultados son de solo lectura y no exponen el estado interno");

Console.WriteLine("107. Persistencia y recuperación después de reiniciar");
var reiniciado107 = Entorno16(carpeta105);
Comprobar(Instantanea16(reiniciado107.Notificaciones, 1).SequenceEqual(Instantanea16(entorno105.Notificaciones, 1)) &&
          reiniciado107.Notificador.SincronizarNotificaciones(1).NotificacionesGeneradas.Count == 0,
    "Después de reiniciar se conservan las notificaciones y la sincronización no duplica");
string carpeta107 = Path.Combine(carpeta16, "reinicio");
string rutaNotificaciones107 = Path.Combine(carpeta107, "notificaciones.json");
new NotificacionRepository(carpeta107).GuardarNotificaciones(new List<Notificacion> { NotificacionModelo(1, 2, origen: 1) });
var antesReinicio107 = Entorno16(carpeta107);
MetaPersonal meta107 = antesReinicio107.Metas.RegistrarMeta(1, "Pedalear", "km", 0m, 20m, limite16);
ResultadoProgreso fallo107 = null!;
ConArchivoBloqueado16(rutaNotificaciones107, () => fallo107 = antesReinicio107.Notificador.ActualizarProgreso(meta107.Id, 20m));
Comprobar(fallo107.Logros.NotificacionesPendientes && fallo107.Logros.InsigniasOtorgadas.Count == 2 &&
          antesReinicio107.Notificaciones.ObtenerNotificacionesUsuario(1).Count == 0,
    "Con el archivo de notificaciones bloqueado, las notificaciones quedan pendientes");
var despuesReinicio107 = Entorno16(carpeta107);
ResultadoLogros recuperado107 = despuesReinicio107.Notificador.SincronizarNotificaciones(1);
Comprobar(despuesReinicio107.Metas.ObtenerMetaPorId(meta107.Id)!.FechaCumplimiento == fallo107.Meta.FechaCumplimiento &&
          recuperado107.InsigniasOtorgadas.Count == 0 && recuperado107.NotificacionesGeneradas.Select(n => n.Id).SequenceEqual(new[] { 2, 3, 4 }) &&
          recuperado107.NotificacionesGeneradas[0].Fecha == fallo107.Meta.FechaCumplimiento,
    "Después de reiniciar, la sincronización recupera las notificaciones pendientes con sus fechas originales");

Console.WriteLine("108. Fallos de almacenamiento y reintentos");
string carpeta108 = Path.Combine(carpeta16, "fallos");
string rutaNotificaciones108 = Path.Combine(carpeta108, "notificaciones.json");
new NotificacionRepository(carpeta108).GuardarNotificaciones(new List<Notificacion> { NotificacionModelo(1, 2, origen: 1) });
var entorno108 = Entorno16(carpeta108);
MetaPersonal meta108 = entorno108.Metas.RegistrarMeta(1, "Remar", "km", 0m, 8m, limite16);
string jsonAntes108 = File.ReadAllText(rutaNotificaciones108);
ResultadoProgreso pendiente108 = null!;
ConArchivoBloqueado16(rutaNotificaciones108, () => pendiente108 = entorno108.Notificador.ActualizarProgreso(meta108.Id, 8m));
Comprobar(pendiente108.Logros.NotificacionesPendientes && !pendiente108.Logros.InsigniasPendientes &&
          pendiente108.Logros.NotificacionesGeneradas.Count == 0 && File.ReadAllText(rutaNotificaciones108) == jsonAntes108,
    "Si falla el guardado de notificaciones, ninguna queda en memoria ni en el JSON");
Comprobar(new MetaRepository(carpeta108).CargarMetas().Single().FechaCumplimiento == pendiente108.Meta.FechaCumplimiento &&
          new InsigniaUsuarioRepository(carpeta108).CargarInsignias().Count == 2,
    "El fallo de las notificaciones no revierte la meta ni las insignias ya guardadas");
Comprobar(NotificadorLogros.AvisoLogrosPendientes.StartsWith("El progreso de la meta se guardó correctamente"),
    "Existe un aviso para informar que los logros quedaron pendientes");
ResultadoLogros reintento108 = entorno108.Notificador.SincronizarNotificaciones(1);
Comprobar(reintento108.InsigniasOtorgadas.Count == 0 && reintento108.NotificacionesGeneradas.Select(n => n.Id).SequenceEqual(new[] { 2, 3, 4 }) &&
          !reintento108.NotificacionesPendientes,
    "El reintento en la misma sesión genera las notificaciones sin saltar identificadores");
string carpetaInsignias108 = Path.Combine(carpeta108, "insignias");
string rutaInsignias108 = Path.Combine(carpetaInsignias108, "insignias_usuarios.json");
new InsigniaUsuarioRepository(carpetaInsignias108).GuardarInsignias(
    new List<InsigniaUsuario> { new(1, 2, CatalogoInsignias.PrimerLogro, 50, logro13) });
var insignias108 = Entorno16(carpetaInsignias108);
MetaPersonal metaInsignias108 = insignias108.Metas.RegistrarMeta(1, "Saltar", "veces", 0m, 30m, limite16);
ResultadoProgreso sinInsignias108 = null!;
ConArchivoBloqueado16(rutaInsignias108, () => sinInsignias108 = insignias108.Notificador.ActualizarProgreso(metaInsignias108.Id, 30m));
Comprobar(sinInsignias108.Logros.InsigniasPendientes && sinInsignias108.Logros.InsigniasOtorgadas.Count == 0 &&
          sinInsignias108.Logros.NotificacionesGeneradas.Single().Tipo == TipoNotificacion.MetaCumplida,
    "Si falla el guardado de insignias, la notificación de la meta cumplida sí se registra");
ResultadoLogros insigniasRecuperadas108 = insignias108.Notificador.SincronizarNotificaciones(1);
Comprobar(insigniasRecuperadas108.InsigniasOtorgadas.Count == 2 &&
          insigniasRecuperadas108.NotificacionesGeneradas.All(n => n.Tipo == TipoNotificacion.InsigniaLogro) &&
          insigniasRecuperadas108.NotificacionesGeneradas.Count == 2,
    "La sincronización evalúa y notifica después las insignias pendientes");
// Un identificador máximo agota la numeración y provoca un error que no es de almacenamiento.
string carpetaInesperado108 = Path.Combine(carpeta108, "error-inesperado");
string rutaInesperado108 = Path.Combine(carpetaInesperado108, "notificaciones.json");
new NotificacionRepository(carpetaInesperado108).GuardarNotificaciones(new List<Notificacion> { NotificacionModelo(int.MaxValue, 2, origen: 50) });
var inesperado108 = Entorno16(carpetaInesperado108);
MetaPersonal metaInesperada108 = inesperado108.Metas.RegistrarMeta(1, "Escalar", "m", 0m, 100m, limite16);
string jsonInesperado108 = File.ReadAllText(rutaInesperado108);
try
{
    inesperado108.Notificador.ActualizarProgreso(metaInesperada108.Id, 100m);
    Comprobar(false, "Se esperaba un error inesperado al procesar los logros");
}
catch (InvalidOperationException ex)
{
    Comprobar(ex.Message.Contains("se guardó correctamente") && ex.InnerException is ArgumentOutOfRangeException,
        $"Un error inesperado no se oculta: indica que la meta se guardó y conserva la excepción original -> \"{ex.Message}\"");
}
Comprobar(new MetaRepository(carpetaInesperado108).CargarMetas().Single().FechaCumplimiento != null &&
          new InsigniaUsuarioRepository(carpetaInesperado108).CargarInsignias().Count == 2 && File.ReadAllText(rutaInesperado108) == jsonInesperado108,
    "No hay transacción conjunta: la meta y las insignias quedaron guardadas y las notificaciones no cambiaron");
try
{
    inesperado108.Notificador.SincronizarNotificaciones(1);
    Comprobar(false, "Se esperaba un error inesperado al sincronizar");
}
catch (ArgumentOutOfRangeException)
{
    Comprobar(File.ReadAllText(rutaInesperado108) == jsonInesperado108,
        "En la sincronización, el error inesperado se propaga sin envolver y las notificaciones no cambian");
}

Console.WriteLine("109. Recuperación desde respaldos");
string carpeta109 = Path.Combine(carpeta16, "metas-respaldo");
MetaPersonal enProgreso109 = MetaModelo(0m, 10m, id: 3, descripcion: "En progreso", limite: limite16);
new MetaRepository(carpeta109).GuardarMetas(new List<MetaPersonal> { Retro13(1), enProgreso109 });
new MetaRepository(carpeta109).GuardarMetas(new List<MetaPersonal> { Retro13(1), Retro13(2), enProgreso109 });
File.WriteAllText(Path.Combine(carpeta109, "metas_personales.json"), "[ dañado");
var entorno109 = Entorno16(carpeta109);
DebeFallarOperacion(() => entorno109.Notificador.ActualizarProgreso(3, 10m), "copia de respaldo",
    "Con metas del respaldo la actualización se bloquea como antes");
Comprobar(!File.Exists(Path.Combine(carpeta109, "notificaciones.json")), "La actualización bloqueada no genera notificaciones");
ResultadoLogros metasRespaldo109 = entorno109.Notificador.SincronizarNotificaciones(1);
Comprobar(metasRespaldo109.InsigniasPendientes && metasRespaldo109.InsigniasOtorgadas.Count == 0 &&
          metasRespaldo109.NotificacionesGeneradas.Single().IdOrigen == 1 &&
          !File.Exists(Path.Combine(carpeta109, "insignias_usuarios.json")),
    "Con metas del respaldo se notifican sus metas cumplidas y no se evalúan insignias");
string carpetaInsignias109 = Path.Combine(carpeta16, "insignias-respaldo");
string rutaInsignias109 = Path.Combine(carpetaInsignias109, "insignias_usuarios.json");
new MetaRepository(carpetaInsignias109).GuardarMetas(new List<MetaPersonal> { Retro13(1), Retro13(2) });
InsigniaUsuario primerLogro109 = new(1, 1, CatalogoInsignias.PrimerLogro, 1, Retro13(1).FechaCumplimiento!.Value);
new InsigniaUsuarioRepository(carpetaInsignias109).GuardarInsignias(new List<InsigniaUsuario> { primerLogro109 });
new InsigniaUsuarioRepository(carpetaInsignias109).GuardarInsignias(
    new List<InsigniaUsuario> { primerLogro109, new(2, 2, CatalogoInsignias.PrimerLogro, 50, logro13) });
File.WriteAllText(rutaInsignias109, "[ dañado");
var insignias109 = Entorno16(carpetaInsignias109);
ResultadoLogros insigniasRespaldo109 = insignias109.Notificador.SincronizarNotificaciones(1);
Comprobar(insignias109.Insignias.DatosRecuperadosDelRespaldo && insigniasRespaldo109.InsigniasPendientes &&
          insigniasRespaldo109.NotificacionesGeneradas.Count == 3 &&
          insigniasRespaldo109.NotificacionesGeneradas.Count(n => n.Tipo == TipoNotificacion.InsigniaLogro) == 1 &&
          File.ReadAllText(rutaInsignias109) == "[ dañado",
    "Con insignias del respaldo se notifican las existentes, no se evalúan nuevas y el archivo no cambia");
string carpetaNotificaciones109 = Path.Combine(carpeta16, "notificaciones-respaldo");
string rutaNotificaciones109 = Path.Combine(carpetaNotificaciones109, "notificaciones.json");
new MetaRepository(carpetaNotificaciones109).GuardarMetas(new List<MetaPersonal> { Retro13(1) });
new NotificacionRepository(carpetaNotificaciones109).GuardarNotificaciones(new List<Notificacion> { NotificacionModelo(1, 2, origen: 1) });
new NotificacionRepository(carpetaNotificaciones109).GuardarNotificaciones(
    new List<Notificacion> { NotificacionModelo(1, 2, origen: 1), NotificacionModelo(2, 2, origen: 2) });
File.WriteAllText(rutaNotificaciones109, "[ dañado");
var notificaciones109 = Entorno16(carpetaNotificaciones109);
ResultadoLogros notificacionesRespaldo109 = notificaciones109.Notificador.SincronizarNotificaciones(1);
Comprobar(notificacionesRespaldo109.NotificacionesPendientes && notificacionesRespaldo109.NotificacionesGeneradas.Count == 0 &&
          notificacionesRespaldo109.InsigniasOtorgadas.Count == 1 && notificaciones109.Notificaciones.ObtenerNotificacionesUsuario(1).Count == 0 &&
          File.ReadAllText(rutaNotificaciones109) == "[ dañado",
    "Con notificaciones del respaldo quedan pendientes sin intentar escribir, aunque las insignias sí se otorgan");
Comprobar(new[] { "metas_personales.json", "insignias_usuarios.json", "notificaciones.json" }.All(a => !File.Exists(Path.Combine(rutaReal, a))),
    "Las pruebas no crean metas_personales.json, insignias_usuarios.json ni notificaciones.json en la carpeta real");

// ===================== PBI 1.6.3 =====================
string carpeta17 = Path.Combine(carpeta, "pbi-1-6-3");
DateTime dia17 = hoy.AddDays(-10);
// Usuario 1: la 1 es del día anterior y se leyó el día consultado; la 3 y la 7 empatan en fecha;
// la 4 está en el último instante del día y la 5 en el primero del siguiente. La 8 es del usuario 2.
List<Notificacion> Historial17() => new()
{
    NotificacionModelo(1, 1, TipoNotificacion.RutinaAsignada, 1, "Rutina anterior", "Mensaje 1", dia17.AddMinutes(-1), dia17.AddHours(7)),
    NotificacionModelo(2, 1, TipoNotificacion.MetaCumplida, 2, "Meta al iniciar el día", "Mensaje 2", dia17),
    NotificacionModelo(3, 1, TipoNotificacion.InsigniaLogro, 3, "Insignia leída después", "Mensaje 3", dia17.AddHours(12), dia17.AddDays(5)),
    NotificacionModelo(4, 1, TipoNotificacion.RutinaAsignada, 4, "Rutina al final del día", "Mensaje 4", dia17.AddDays(1).AddTicks(-1)),
    NotificacionModelo(5, 1, TipoNotificacion.MetaCumplida, 5, "Meta del día siguiente", "Mensaje 5", dia17.AddDays(1)),
    NotificacionModelo(6, 1, TipoNotificacion.InsigniaLogro, 6, "Insignia reciente", "Mensaje 6", dia17.AddDays(3).AddHours(9)),
    NotificacionModelo(7, 1, TipoNotificacion.RutinaAsignada, 7, "Rutina al mediodía", "Mensaje 7", dia17.AddHours(12)),
    NotificacionModelo(8, 2, TipoNotificacion.MetaCumplida, 8, "Meta de otro usuario", "Mensaje 8", dia17.AddHours(10))
};
// Se guarda dos veces para que también exista un respaldo que las consultas no deben modificar.
NotificacionController SembrarHistorial17(string ruta)
{
    new NotificacionRepository(ruta).GuardarNotificaciones(Historial17());
    new NotificacionRepository(ruta).GuardarNotificaciones(Historial17());
    return NuevoNotificacionController(ruta);
}
static string Archivos17(string ruta) => string.Join("|", Directory.GetFiles(ruta).Select(Path.GetFileName).OrderBy(n => n));
static string EstadoArchivos17(string ruta) =>
    Archivos17(ruta) + Marca(Path.Combine(ruta, "notificaciones.json")) + Marca(Path.Combine(ruta, "notificaciones.json.bak"));
static string MensajeDeError17(Action accion)
{
    try { accion(); return "(sin excepción)"; }
    catch (ArgumentException ex) { return ex.Message; }
}
string carpeta110 = Path.Combine(carpeta17, "historial");
var historial17 = SembrarHistorial17(carpeta110);
string estadoInicial17 = EstadoArchivos17(carpeta110);
int noLeidasIniciales17 = historial17.ContarNoLeidas(1);

Console.WriteLine("110. Historial completo de notificaciones (PBI 1.6.3)");
Comprobar(SonNotificaciones(historial17.ObtenerNotificacionesUsuario(1), 6, 5, 4, 7, 3, 2, 1),
    "El historial incluye leídas y no leídas, de la más reciente a la más antigua y con desempate por ID");
Comprobar(historial17.ObtenerNotificacionesUsuario(1, null, null, null, null).Select(n => n.Id)
              .SequenceEqual(historial17.ObtenerNotificacionesUsuario(1).Select(n => n.Id)) &&
          SonNotificaciones(historial17.ObtenerNotificacionesUsuario(1, TipoNotificacion.RutinaAsignada), 4, 7, 1) &&
          SonNotificaciones(historial17.ObtenerNotificacionesUsuario(1, leida: true), 3, 1),
    "Sin filtros de fecha, las llamadas anteriores conservan su resultado");
Comprobar(historial17.ObtenerNotificacionesUsuario(1).Select(n => n.Tipo).Distinct().Count() == 3,
    "El historial incluye los tres tipos de notificación existentes");
Comprobar(SonNotificaciones(historial17.ObtenerNotificacionesUsuario(2, desde: dia17, hasta: dia17), 8) &&
          historial17.ObtenerNotificacionesUsuario(1, desde: dia17, hasta: dia17).All(n => n.IdUsuario == 1),
    "Con filtros de fecha cada usuario ve solo sus notificaciones");
Comprobar(historial17.ObtenerNotificacionesUsuario(3).Count == 0 && historial17.ObtenerNotificacionesUsuario(3, desde: dia17).Count == 0,
    "Un usuario válido sin notificaciones obtiene una colección vacía");
List<Notificacion> modificable17 = historial17.ObtenerNotificacionesUsuario(1, desde: dia17);
modificable17.Clear();
Comprobar(historial17.ObtenerNotificacionesUsuario(1, desde: dia17).Count == 6,
    "Modificar la colección devuelta no afecta al estado interno");

Console.WriteLine("111. Filtro por rango de fechas");
Comprobar(SonNotificaciones(historial17.ObtenerNotificacionesUsuario(1, desde: dia17.AddDays(1)), 6, 5),
    "Solo con fecha inicial se incluye ese día completo y los posteriores");
Comprobar(SonNotificaciones(historial17.ObtenerNotificacionesUsuario(1, hasta: dia17), 4, 7, 3, 2, 1),
    "Solo con fecha final se incluye ese día completo y los anteriores");
Comprobar(SonNotificaciones(historial17.ObtenerNotificacionesUsuario(1, desde: dia17, hasta: dia17), 4, 7, 3, 2),
    "Un rango de un único día incluye las 00:00, el mediodía y el último instante representable del día");
Comprobar(SonNotificaciones(historial17.ObtenerNotificacionesUsuario(1, desde: dia17, hasta: dia17.AddDays(1)), 5, 4, 7, 3, 2),
    "Con ambos límites se incluyen los dos días completos");
Comprobar(SonNotificaciones(historial17.ObtenerNotificacionesUsuario(1, desde: dia17.AddHours(20), hasta: dia17.AddHours(8)), 4, 7, 3, 2),
    "Se ignora la hora de los parámetros: una fecha final a las 08:00 incluye la notificación de las 23:59:59");
Comprobar(SonNotificaciones(historial17.ObtenerNotificacionesUsuario(1, desde: dia17.AddDays(3), hasta: dia17.AddDays(3)), 6) &&
          historial17.ObtenerNotificacionesUsuario(1, desde: dia17.AddDays(5), hasta: dia17.AddDays(5)).Count == 0,
    "Se filtra por la fecha de la notificación: el día en que se leyó la 3 no la incluye");
Comprobar(!historial17.ObtenerNotificacionesUsuario(1, desde: dia17, hasta: dia17).Any(n => n.Id == 1),
    "La notificación leída el día consultado, pero registrada el día anterior, no se incluye");

Console.WriteLine("112. Rangos invertidos y fechas extremas");
DebeFallar(() => historial17.ObtenerNotificacionesUsuario(1, desde: dia17.AddDays(1), hasta: dia17),
    "La fecha inicial no puede ser posterior a la fecha final", "Rango invertido");
Comprobar(SonNotificaciones(historial17.ObtenerNotificacionesUsuario(1, desde: DateTime.MinValue, hasta: DateTime.MaxValue), 6, 5, 4, 7, 3, 2, 1) &&
          historial17.ObtenerNotificacionesUsuario(1, desde: DateTime.MinValue).Count == 7 &&
          historial17.ObtenerNotificacionesUsuario(1, hasta: DateTime.MaxValue).Count == 7,
    "Las fechas mínima y máxima incluyen todo el historial sin desbordamientos");
Comprobar(historial17.ObtenerNotificacionesUsuario(1, desde: DateTime.MaxValue).Count == 0 &&
          historial17.ObtenerNotificacionesUsuario(1, hasta: DateTime.MinValue).Count == 0 &&
          historial17.ObtenerNotificacionesUsuario(1, desde: DateTime.MaxValue, hasta: DateTime.MaxValue).Count == 0,
    "Un rango en los extremos sin coincidencias devuelve una lista vacía, sin excepción");

Console.WriteLine("113. Combinación de filtros");
Comprobar(SonNotificaciones(historial17.ObtenerNotificacionesUsuario(1, TipoNotificacion.RutinaAsignada, false, dia17, dia17), 4, 7) &&
          SonNotificaciones(historial17.ObtenerNotificacionesUsuario(1, TipoNotificacion.InsigniaLogro, true, dia17, dia17), 3) &&
          historial17.ObtenerNotificacionesUsuario(1, TipoNotificacion.InsigniaLogro, false, dia17, dia17).Count == 0,
    "Tipo, estado de lectura y rango de fechas se combinan");
Comprobar(SonNotificaciones(historial17.ObtenerNotificacionesUsuario(1, TipoNotificacion.MetaCumplida, desde: dia17, hasta: dia17.AddDays(1)), 5, 2) &&
          SonNotificaciones(historial17.ObtenerNotificacionesUsuario(1, leida: false, desde: dia17.AddDays(1)), 6, 5),
    "Las combinaciones parciales conservan el orden descendente");
DebeFallar(() => historial17.ObtenerNotificacionesUsuario(0, (TipoNotificacion)9, null, dia17.AddDays(1), dia17),
    "usuario seleccionado no es válido", "Con todos los filtros inválidos, primero se valida el usuario");
DebeFallar(() => historial17.ObtenerNotificacionesUsuario(1, (TipoNotificacion)9, null, dia17.AddDays(1), dia17),
    "tipo seleccionado no es válido", "Con tipo y rango inválidos, se valida el tipo antes que el rango");

Console.WriteLine("114. Consulta individual de una notificación");
Notificacion original114 = Historial17().Single(n => n.Id == 3);
Notificacion consultada114 = historial17.ObtenerNotificacion(1, 3);
Comprobar(consultada114.Id == original114.Id && consultada114.IdUsuario == original114.IdUsuario && consultada114.Tipo == original114.Tipo &&
          consultada114.IdOrigen == original114.IdOrigen && consultada114.Titulo == original114.Titulo &&
          consultada114.Mensaje == original114.Mensaje && consultada114.Fecha == original114.Fecha &&
          consultada114.FechaLectura == original114.FechaLectura,
    "La consulta individual devuelve todos los datos originales de la notificación");
Notificacion sinLeer114 = historial17.ObtenerNotificacion(1, 6);
Comprobar(!sinLeer114.Leida && sinLeer114.FechaLectura == null && !historial17.ObtenerNotificacion(1, 6).Leida &&
          historial17.ContarNoLeidas(1) == noLeidasIniciales17,
    "Consultar una notificación no la marca como leída ni cambia el contador");
string mensajeAjena114 = MensajeDeError17(() => historial17.ObtenerNotificacion(1, 8));
Comprobar(mensajeAjena114 == "La notificación seleccionada no existe." &&
          mensajeAjena114 == MensajeDeError17(() => historial17.ObtenerNotificacion(1, 99)),
    "Una notificación de otro usuario recibe exactamente el mismo mensaje que una inexistente");
DebeFallar(() => historial17.ObtenerNotificacion(1, 0), "La notificación seleccionada no es válida", "Consulta individual con ID cero");
DebeFallar(() => historial17.ObtenerNotificacion(0, 3), "usuario seleccionado no es válido", "Consulta individual con usuario cero");
var lectura114 = SembrarHistorial17(Path.Combine(carpeta17, "lectura"));
Comprobar(MensajeDeError17(() => lectura114.MarcarComoLeida(1, 8)) == "La notificación seleccionada no existe." &&
          MensajeDeError17(() => lectura114.MarcarComoLeida(1, 99)) == "La notificación seleccionada no existe." &&
          MensajeDeError17(() => lectura114.MarcarComoLeida(1, 0)) == "La notificación seleccionada no es válida." &&
          MensajeDeError17(() => lectura114.MarcarComoLeida(0, 3)) == "El usuario seleccionado no es válido.",
    "MarcarComoLeida conserva sus validaciones y mensajes después de extraer la búsqueda");
Notificacion marcada114 = lectura114.MarcarComoLeida(1, 6);
Comprobar(marcada114.Leida && lectura114.ObtenerNotificacion(1, 6).FechaLectura == marcada114.FechaLectura &&
          lectura114.MarcarComoLeida(1, 3).FechaLectura == original114.FechaLectura && !lectura114.ObtenerNotificacion(2, 8).Leida,
    "Marcar como leída sigue funcionando y la consulta individual refleja la lectura");

Console.WriteLine("115. Mensajes informativos y nombres de los tipos");
Comprobar(historial17.TieneNotificaciones(1) && historial17.TieneNotificaciones(2) && !historial17.TieneNotificaciones(3),
    "TieneNotificaciones indica si el usuario tiene alguna notificación");
Comprobar(historial17.TieneNotificaciones(1) && historial17.ObtenerNotificacionesUsuario(1, TipoNotificacion.InsigniaLogro, false, dia17, dia17).Count == 0,
    "Historial con notificaciones pero sin coincidencias: corresponde MensajeSinCoincidencias");
Comprobar(!historial17.TieneNotificaciones(3) && historial17.ObtenerNotificacionesUsuario(3).Count == 0,
    "Historial vacío: corresponde MensajeSinNotificaciones");
Comprobar(NotificacionController.MensajeSinNotificaciones == "No tienes notificaciones." &&
          NotificacionController.MensajeSinCoincidencias == "No hay notificaciones que coincidan con los filtros seleccionados.",
    "Los mensajes de historial vacío y búsqueda sin coincidencias son distintos");
DebeFallar(() => historial17.TieneNotificaciones(0), "usuario seleccionado no es válido", "TieneNotificaciones con usuario cero");
Comprobar(NotificacionController.NombreTipo(TipoNotificacion.RutinaAsignada) == "Rutina asignada" &&
          NotificacionController.NombreTipo(TipoNotificacion.MetaCumplida) == "Meta cumplida" &&
          NotificacionController.NombreTipo(TipoNotificacion.InsigniaLogro) == "Insignia por logro",
    "Nombres legibles de los tres tipos");
List<string> nombres115 = Enum.GetValues<TipoNotificacion>().Select(NotificacionController.NombreTipo).ToList();
Comprobar(nombres115.All(n => !string.IsNullOrWhiteSpace(n)) && nombres115.Distinct().Count() == nombres115.Count &&
          nombres115.Zip(Enum.GetNames<TipoNotificacion>()).All(p => p.First != p.Second),
    "Cada valor definido de TipoNotificacion tiene un nombre legible, distinto y diferente del nombre técnico");
try
{
    NotificacionController.NombreTipo((TipoNotificacion)99);
    Comprobar(false, "Tipo no definido en NombreTipo (no lanzó excepción)");
}
catch (ArgumentOutOfRangeException)
{
    Comprobar(true, "Un tipo no definido en NombreTipo -> ArgumentOutOfRangeException");
}

Console.WriteLine("116. Consultas desde respaldos y ausencia de escrituras");
string carpeta116 = Path.Combine(carpeta17, "respaldo");
SembrarHistorial17(carpeta116);
File.WriteAllText(Path.Combine(carpeta116, "notificaciones.json"), "[ dañado");
string estadoRespaldo116 = EstadoArchivos17(carpeta116);
var respaldo116 = NuevoNotificacionController(carpeta116);
Comprobar(respaldo116.DatosRecuperadosDelRespaldo &&
          SonNotificaciones(respaldo116.ObtenerNotificacionesUsuario(1, desde: dia17, hasta: dia17), 4, 7, 3, 2) &&
          respaldo116.ObtenerNotificacion(1, 3).Mensaje == "Mensaje 3" && respaldo116.TieneNotificaciones(1) &&
          respaldo116.ContarNoLeidas(1) == noLeidasIniciales17,
    "Con datos del respaldo funcionan el historial, el filtro de fechas, la consulta individual y los mensajes");
Comprobar(EstadoArchivos17(carpeta116) == estadoRespaldo116 && File.ReadAllText(Path.Combine(carpeta116, "notificaciones.json")) == "[ dañado",
    "Las consultas sobre el respaldo no modifican el archivo principal ni el respaldo");
DebeFallarOperacion(() => respaldo116.MarcarComoLeida(1, 6), "copia de respaldo", "Con datos del respaldo la escritura sigue bloqueada");
Comprobar(EstadoArchivos17(carpeta110) == estadoInicial17 && historial17.ContarNoLeidas(1) == noLeidasIniciales17 &&
          historial17.ObtenerNotificacionesUsuario(1).Count == 7 && historial17.ObtenerNotificacionesUsuario(2).Count == 1,
    "Todas las consultas de las secciones 110 a 115 no escribieron, no crearon archivos ni cambiaron la lectura");
Comprobar(Archivos17(carpeta110) == "notificaciones.json|notificaciones.json.bak",
    "Las consultas no generan notificaciones, no evalúan insignias ni crean archivos temporales");

// ===================== PBI 1.7.1 =====================
// Las visitas pasadas, abiertas o futuras se siembran, porque la entrada siempre usa la hora actual.
// Ninguna prueba depende de que transcurra un tiempo mínimo entre dos llamadas a DateTime.Now.
string carpeta18 = Path.Combine(carpeta, "pbi-1-7-1");
DateTime dia18 = hoy.AddDays(-10);
VisitaController NuevoVisitaController(string ruta, Func<int, Usuario?>? buscar = null) =>
    new(new VisitaRepository(ruta), buscar ?? (id => usuariosPrueba.GetValueOrDefault(id)));
// Se guarda dos veces para que también exista un respaldo.
VisitaController SembrarVisitas18(string ruta, params Visita[] lista)
{
    new VisitaRepository(ruta).GuardarVisitas(lista.ToList());
    new VisitaRepository(ruta).GuardarVisitas(lista.ToList());
    return NuevoVisitaController(ruta);
}
static bool SonVisitas(IEnumerable<Visita> lista, params int[] ids) => lista.Select(v => v.Id).SequenceEqual(ids);
static List<(int, int, DateTime, DateTime?)> Instantanea18(VisitaController c) =>
    c.ObtenerVisitas().Select(v => (v.Id, v.IdUsuario, v.FechaHoraEntrada, v.FechaHoraSalida)).ToList();
static string EstadoVisitas18(string ruta) =>
    Archivos17(ruta) + Marca(Path.Combine(ruta, "visitas.json")) + Marca(Path.Combine(ruta, "visitas.json.bak"));
static string FechaHora18(DateTime fecha) => fecha.ToString("dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture);
static bool LanzaNulo18(Action accion)
{
    try { accion(); return false; }
    catch (ArgumentNullException) { return true; }
}
static bool FallaAlmacenamiento18(Action accion)
{
    try { accion(); return false; }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return true; }
}
// Historial: la 2 y la 3 son consecutivas con límites iguales; la 2 y la 4 empatan en la entrada (usuarios distintos);
// la 5 entra en el último instante del día y sale al día siguiente; la 7 sigue en curso;
// la 8 es de un usuario no registrado y entra el día anterior, aunque sale durante el día consultado.
Visita[] Historial18() => new[]
{
    new Visita(1, 1, dia18, dia18.AddHours(1)),
    new Visita(2, 1, dia18.AddHours(9), dia18.AddHours(10)),
    new Visita(3, 1, dia18.AddHours(10), dia18.AddHours(11)),
    new Visita(4, 2, dia18.AddHours(9), dia18.AddHours(12)),
    new Visita(5, 1, dia18.AddDays(1).AddTicks(-1), dia18.AddDays(1).AddHours(2)),
    new Visita(6, 1, dia18.AddDays(1).AddHours(8), dia18.AddDays(1).AddHours(9)),
    new Visita(7, 2, dia18.AddDays(3).AddHours(18), null),
    new Visita(8, 3, dia18.AddHours(-2), dia18.AddHours(1))
};

Console.WriteLine("117. Modelo Visita (PBI 1.7.1)");
Visita abierta117 = new Visita(1, 2, dia18.AddHours(8), null);
Comprobar(abierta117.Id == 1 && abierta117.IdUsuario == 2 && abierta117.FechaHoraEntrada == dia18.AddHours(8) &&
          abierta117.FechaHoraSalida == null && abierta117.EnCurso && abierta117.Duracion == null && abierta117.Fecha == dia18,
    "Una visita sin salida está en curso, sin duración, y su fecha es el día de entrada");
Visita cerrada117 = new Visita(2, 2, dia18.AddHours(8), dia18.AddHours(9).AddMinutes(30));
Comprobar(!cerrada117.EnCurso && cerrada117.Duracion == TimeSpan.FromMinutes(90),
    "Una visita con salida está finalizada y calcula su duración");
Visita medianoche117 = new Visita(3, 2, dia18.AddHours(22), dia18.AddDays(1).AddHours(1));
Comprobar(medianoche117.Fecha == dia18 && medianoche117.Duracion == TimeSpan.FromHours(3),
    "Una visita que cruza la medianoche es válida, pertenece al día de entrada y dura 3 horas");
DateTime futuro117 = DateTime.Now.AddYears(1);
Comprobar(new Visita(4, 2, futuro117, futuro117.AddHours(1)).Duracion == TimeSpan.FromHours(1),
    "El constructor no depende del reloj: acepta fechas futuras para poder validar los datos cargados");
string carpeta117 = Path.Combine(carpeta18, "modelo");
new VisitaRepository(carpeta117).GuardarVisitas(new List<Visita> { abierta117, cerrada117 });
string json117 = File.ReadAllText(Path.Combine(carpeta117, "visitas.json"));
List<Visita> leidas117 = new VisitaRepository(carpeta117).CargarVisitas();
Comprobar(!json117.Contains("EnCurso") && !json117.Contains("Duracion") && !json117.Contains("\"Fecha\"") &&
          json117.Contains("\"FechaHoraSalida\": null"),
    "Las propiedades calculadas (fecha, estado y duración) no se almacenan en el JSON");
Comprobar(leidas117.Count == 2 && leidas117[0].EnCurso && leidas117[1].FechaHoraEntrada == cerrada117.FechaHoraEntrada &&
          leidas117[1].FechaHoraSalida == cerrada117.FechaHoraSalida,
    "El JSON conserva la entrada, la salida y la visita en curso");
try
{
    _ = new Visita(0, 1, dia18, null);
    Comprobar(false, "Visita con ID cero (no lanzó excepción)");
}
catch (ArgumentOutOfRangeException)
{
    Comprobar(true, "Visita con ID cero -> ArgumentOutOfRangeException");
}
DebeFallar(() => new Visita(1, 0, dia18, null), "La visita debe pertenecer a un usuario", "Visita sin usuario");
DebeFallar(() => new Visita(1, 1, default, null), "La fecha y hora de entrada es obligatoria", "Visita sin entrada");
DebeFallar(() => new Visita(1, 1, dia18, default(DateTime)), "La fecha y hora de salida no es válida", "Visita con salida vacía");
DebeFallar(() => new Visita(1, 1, dia18.AddHours(9), dia18.AddHours(9)),
    "La hora de salida debe ser posterior a la hora de entrada", "Salida igual a la entrada");
DebeFallar(() => new Visita(1, 1, dia18.AddHours(9), dia18.AddHours(8)),
    "La hora de salida debe ser posterior a la hora de entrada", "Salida anterior a la entrada");

Console.WriteLine("118. Registro de entradas");
Comprobar(LanzaNulo18(() => new VisitaController((UsuarioController)null!)) &&
          LanzaNulo18(() => new VisitaController(null!, id => null)) &&
          LanzaNulo18(() => new VisitaController(new VisitaRepository(Path.Combine(carpeta18, "nulos")), null!)),
    "Ambos constructores rechazan dependencias nulas");
string carpeta118 = Path.Combine(carpeta18, "entrada");
var visitas118 = NuevoVisitaController(carpeta118);
DateTime antes118 = DateTime.Now;
Visita entrada118 = visitas118.RegistrarEntrada(1);
DateTime despues118 = DateTime.Now;
Comprobar(entrada118.Id == 1 && entrada118.IdUsuario == 1 && entrada118.EnCurso &&
          entrada118.FechaHoraEntrada >= antes118 && entrada118.FechaHoraEntrada <= despues118,
    "La entrada se registra en curso, con el primer ID y la fecha y hora actuales");
Comprobar(SonVisitas(NuevoVisitaController(carpeta118).ObtenerVisitas(), 1), "La entrada queda guardada en visitas.json");
string archivo118 = Path.Combine(carpeta118, "visitas.json");
string marca118 = Marca(archivo118);
DebeFallar(() => visitas118.RegistrarEntrada(null), "Debe seleccionar un usuario", "Entrada sin usuario");
DebeFallar(() => visitas118.RegistrarEntrada(0), "El usuario seleccionado no es válido", "Entrada con usuario cero");
DebeFallar(() => visitas118.RegistrarEntrada(-1), "El usuario seleccionado no es válido", "Entrada con usuario negativo");
DebeFallar(() => visitas118.RegistrarEntrada(99), "El usuario seleccionado no existe", "Entrada de un usuario inexistente");
Comprobar(MensajeDeError17(() => visitas118.RegistrarEntrada(1)) ==
          $"El usuario ya tiene una visita en curso desde el {FechaHora18(entrada118.FechaHoraEntrada)}.",
    "Un usuario con una visita en curso no puede registrar otra entrada");
Comprobar(Marca(archivo118) == marca118 && visitas118.ObtenerVisitas().Count == 1,
    "Las entradas rechazadas no escriben ni agregan visitas");
Visita simultanea118 = visitas118.RegistrarEntrada(2);
Comprobar(simultanea118.Id == 2 && visitas118.ObtenerVisitaEnCurso(1)?.Id == 1 && visitas118.ObtenerVisitaEnCurso(2)?.Id == 2,
    "Usuarios diferentes pueden tener visitas simultáneas y los rechazos no consumen identificadores");
DateTime ahora118 = DateTime.Now;
var futura118 = SembrarVisitas18(Path.Combine(carpeta18, "futura"),
    new Visita(1, 1, ahora118.AddHours(-1), ahora118.AddHours(1)),
    new Visita(2, 2, ahora118.AddDays(1), ahora118.AddDays(1).AddHours(1)),
    new Visita(3, 3, ahora118.AddHours(-1), ahora118.AddHours(1)));
DebeFallar(() => futura118.RegistrarEntrada(1), "se superpone con una visita registrada",
    "Entrada que se superpone con una visita cargada que termina en el futuro");
DebeFallar(() => futura118.RegistrarEntrada(2), "se superpone con una visita registrada",
    "Entrada anterior a una visita cargada con fecha futura (reloj retrasado)");
var pasada118 = SembrarVisitas18(Path.Combine(carpeta18, "pasada"), new Visita(1, 1, ahora118.AddHours(-2), ahora118.AddMinutes(-1)));
Comprobar(pasada118.RegistrarEntrada(1).Id == 2 && pasada118.ObtenerVisitas(1, enCurso: false).Count == 1,
    "Una visita finalizada antes de la hora actual no impide una nueva entrada");

Console.WriteLine("119. Registro de salidas");
string carpeta119 = Path.Combine(carpeta18, "salida");
DateTime ahora119 = DateTime.Now;
var visitas119 = SembrarVisitas18(carpeta119,
    new Visita(1, 1, ahora119.AddHours(-2), null),
    new Visita(2, 2, dia18.AddHours(22), null),
    new Visita(3, 3, ahora119.AddHours(-3), null),
    new Visita(4, 1, dia18.AddHours(8), dia18.AddHours(9)));
DateTime antes119 = DateTime.Now;
Visita salida119 = visitas119.RegistrarSalida(1);
DateTime despues119 = DateTime.Now;
Comprobar(salida119.Id == 1 && salida119.IdUsuario == 1 && salida119.FechaHoraEntrada == ahora119.AddHours(-2) && !salida119.EnCurso &&
          salida119.FechaHoraSalida >= antes119 && salida119.FechaHoraSalida <= despues119 &&
          salida119.Duracion == salida119.FechaHoraSalida - salida119.FechaHoraEntrada,
    "Sin hora indicada, la salida usa la hora actual y conserva el ID, el usuario y la entrada");
Comprobar(NuevoVisitaController(carpeta119).ObtenerVisitaPorId(1)?.FechaHoraSalida == salida119.FechaHoraSalida,
    "La salida queda guardada en visitas.json");
DebeFallar(() => visitas119.RegistrarSalida(1), "La visita ya tiene registrada su salida", "Cerrar dos veces la misma visita");
DebeFallar(() => visitas119.RegistrarSalida(4, dia18.AddHours(10)), "La visita ya tiene registrada su salida",
    "Una visita finalizada no puede modificarse con otra hora de salida");
DebeFallar(() => visitas119.RegistrarSalida(0), "La visita seleccionada no es válida", "Salida con ID cero");
DebeFallar(() => visitas119.RegistrarSalida(99), "La visita seleccionada no existe", "Salida de una visita inexistente");
string marca119 = Marca(Path.Combine(carpeta119, "visitas.json"));
DebeFallar(() => visitas119.RegistrarSalida(2, dia18.AddHours(22)), "posterior a la hora de entrada", "Salida igual a la entrada");
DebeFallar(() => visitas119.RegistrarSalida(2, dia18.AddHours(21)), "posterior a la hora de entrada", "Salida anterior a la entrada");
DebeFallar(() => visitas119.RegistrarSalida(2, DateTime.Now.AddMinutes(5)), "no puede ser posterior a la hora actual", "Salida futura");
DebeFallar(() => visitas119.RegistrarSalida(2, default(DateTime)), "La fecha y hora de salida no es válida", "Salida con fecha vacía");
Comprobar(visitas119.ObtenerVisitaPorId(2)!.EnCurso && Marca(Path.Combine(carpeta119, "visitas.json")) == marca119,
    "Las salidas rechazadas no escriben y la visita sigue en curso");
Visita medianoche119 = visitas119.RegistrarSalida(2, dia18.AddDays(1).AddHours(1));
Comprobar(medianoche119.Fecha == dia18 && medianoche119.Duracion == TimeSpan.FromHours(3) && !medianoche119.EnCurso,
    "Una salida manual anterior permite cerrar una visita olvidada que cruzó la medianoche");
Comprobar(!visitas119.RegistrarSalida(3).EnCurso,
    "La salida se registra aunque la búsqueda de usuarios ya no encuentre al usuario");
Visita nueva119 = visitas119.RegistrarEntrada(1);
Comprobar(nueva119.Id == 5 && nueva119.FechaHoraEntrada >= salida119.FechaHoraSalida && visitas119.ObtenerVisitas(1).Count == 3,
    "Después de salir, el usuario puede volver a entrar y el ID continúa");

Console.WriteLine("120. Consulta del historial de visitas");
string carpeta120 = Path.Combine(carpeta18, "historial");
var historial120 = SembrarVisitas18(carpeta120, Historial18());
string estado120 = EstadoVisitas18(carpeta120);
Comprobar(SonVisitas(historial120.ObtenerVisitas(), 7, 6, 5, 3, 4, 2, 1, 8),
    "El historial completo va de la entrada más reciente a la más antigua, con desempate por ID");
Comprobar(SonVisitas(historial120.ObtenerVisitas(1), 6, 5, 3, 2, 1) && SonVisitas(historial120.ObtenerVisitas(2), 7, 4),
    "El historial de un usuario solo contiene sus visitas");
Comprobar(SonVisitas(historial120.ObtenerVisitas(3), 8), "Se consulta el historial de un usuario que ya no está registrado");
Comprobar(SonVisitas(historial120.ObtenerVisitas(desde: dia18, hasta: dia18), 5, 3, 4, 2, 1),
    "Un único día incluye las 00:00 y el último instante, y se filtra por el día de entrada");
Comprobar(!historial120.ObtenerVisitas(desde: dia18.AddDays(1), hasta: dia18.AddDays(1)).Any(v => v.Id == 5) &&
          !historial120.ObtenerVisitas(desde: dia18, hasta: dia18).Any(v => v.Id == 8),
    "Una visita que cruza la medianoche solo cuenta en el día de su entrada");
Comprobar(SonVisitas(historial120.ObtenerVisitas(desde: dia18.AddDays(1)), 7, 6) &&
          SonVisitas(historial120.ObtenerVisitas(hasta: dia18), 5, 3, 4, 2, 1, 8),
    "Los límites son independientes e incluyen su día completo");
Comprobar(SonVisitas(historial120.ObtenerVisitas(desde: dia18.AddHours(20), hasta: dia18.AddHours(8)), 5, 3, 4, 2, 1),
    "Se ignora la hora de los parámetros");
Comprobar(SonVisitas(historial120.ObtenerVisitas(enCurso: true), 7) &&
          SonVisitas(historial120.ObtenerVisitas(enCurso: false), 6, 5, 3, 4, 2, 1, 8),
    "Se filtran las visitas en curso y las finalizadas");
Comprobar(SonVisitas(historial120.ObtenerVisitas(1, dia18, dia18, false), 5, 3, 2, 1) &&
          SonVisitas(historial120.ObtenerVisitas(2, dia18.AddDays(1), null, true), 7) &&
          historial120.ObtenerVisitas(2, dia18, dia18, true).Count == 0,
    "Usuario, fechas y estado se combinan; un usuario tiene varias visitas finalizadas el mismo día");
Comprobar(historial120.ObtenerVisitas(desde: DateTime.MinValue, hasta: DateTime.MaxValue).Count == 8 &&
          historial120.ObtenerVisitas(desde: DateTime.MaxValue).Count == 0 && historial120.ObtenerVisitas(hasta: DateTime.MinValue).Count == 0,
    "Las fechas extremas no producen desbordamientos");
DebeFallar(() => historial120.ObtenerVisitas(desde: dia18.AddDays(1), hasta: dia18),
    "La fecha inicial no puede ser posterior a la fecha final", "Rango invertido");
DebeFallar(() => historial120.ObtenerVisitas(0, dia18.AddDays(1), dia18), "El usuario seleccionado no es válido",
    "Con usuario y rango inválidos, primero se valida el usuario");
Visita original120 = Historial18()[4];
Visita? porId120 = historial120.ObtenerVisitaPorId(5);
Comprobar(porId120 != null && porId120.IdUsuario == original120.IdUsuario && porId120.FechaHoraEntrada == original120.FechaHoraEntrada &&
          porId120.FechaHoraSalida == original120.FechaHoraSalida && historial120.ObtenerVisitaPorId(99) == null,
    "La consulta por ID devuelve todos los datos, o null si la visita no existe");
DebeFallar(() => historial120.ObtenerVisitaPorId(0), "La visita seleccionada no es válida", "Consulta por ID cero");
Comprobar(historial120.ObtenerVisitaEnCurso(2)?.Id == 7 && historial120.ObtenerVisitaEnCurso(1) == null &&
          historial120.ObtenerVisitaEnCurso(9) == null,
    "ObtenerVisitaEnCurso indica si el usuario tiene una visita abierta");
DebeFallar(() => historial120.ObtenerVisitaEnCurso(0), "El usuario seleccionado no es válido", "Visita en curso de un usuario cero");
Comprobar(historial120.HayVisitasRegistradas() && historial120.HayVisitasRegistradas(3) && !historial120.HayVisitasRegistradas(9) &&
          !NuevoVisitaController(Path.Combine(carpeta18, "vacia")).HayVisitasRegistradas(),
    "HayVisitasRegistradas distingue un historial vacío de una búsqueda sin coincidencias");
DebeFallar(() => historial120.HayVisitasRegistradas(0), "El usuario seleccionado no es válido", "HayVisitasRegistradas con usuario cero");
Comprobar(VisitaController.MensajeSinVisitas == "No hay visitas registradas." &&
          VisitaController.MensajeSinCoincidencias == "No hay visitas que coincidan con los filtros seleccionados.",
    "Los mensajes de historial vacío y búsqueda sin coincidencias son distintos");
List<Visita> modificable120 = historial120.ObtenerVisitas(1);
modificable120.Clear();
Comprobar(historial120.ObtenerVisitas(1).Count == 5 && historial120.ObtenerVisitas().Count == 8,
    "Modificar la colección devuelta no afecta al estado interno");

Console.WriteLine("121. Persistencia después de reiniciar");
string carpeta121 = Path.Combine(carpeta18, "reinicio");
var antes121 = SembrarVisitas18(carpeta121,
    new Visita(1, 2, dia18.AddHours(8), dia18.AddHours(9)), new Visita(2, 1, DateTime.Now.AddHours(-1), null));
antes121.RegistrarSalida(2);
antes121.RegistrarEntrada(2);
var despues121 = NuevoVisitaController(carpeta121);
Comprobar(Instantanea18(despues121).SequenceEqual(Instantanea18(antes121)),
    "Después de reiniciar se conservan todas las visitas con sus fechas");
DebeFallar(() => despues121.RegistrarEntrada(2), "ya tiene una visita en curso",
    "Una visita abierta sigue bloqueando nuevas entradas después de reiniciar");
Comprobar(despues121.RegistrarEntrada(1).Id == 4, "El siguiente identificador continúa después de reiniciar");

Console.WriteLine("122. Registros inválidos y datos inconsistentes");
string carpeta122 = Path.Combine(carpeta18, "invalidos");
Visita valida122 = new Visita(1, 1, dia18.AddHours(9), dia18.AddHours(10));
string rutaJson122 = Path.Combine(carpeta122, "visitas.json");
new VisitaRepository(carpeta122).GuardarVisitas(new List<Visita> { valida122 });
new VisitaRepository(carpeta122).GuardarVisitas(new List<Visita> { valida122 });
string jsonValido122 = File.ReadAllText(rutaJson122);
foreach ((Func<string, string> alterar, string caso) in new (Func<string, string>, string)[] {
    (j => j.Replace("\"Id\": 1", "\"Id\": 0"), "un ID cero"),
    (j => j.Replace("\"IdUsuario\": 1", "\"IdUsuario\": 0"), "un usuario cero"),
    (j => ReemplazarRegex(j, "\"FechaHoraEntrada\": \"[^\"]+\"",
        "\"FechaHoraEntrada\": \"0001-01-01T00:00:00\""), "una entrada vacía"),
    (j => ReemplazarRegex(j, "\"FechaHoraSalida\": \"[^\"]+\"",
        $"\"FechaHoraSalida\": \"{valida122.FechaHoraEntrada:s}\""), "una salida igual a la entrada") })
{
    string alterado122 = alterar(jsonValido122);
    File.WriteAllText(rutaJson122, alterado122);
    var repo122 = new VisitaRepository(carpeta122);
    List<Visita> recuperadas122 = repo122.CargarVisitas();
    Comprobar(alterado122 != jsonValido122 && repo122.DatosRecuperadosDelRespaldo && recuperadas122.Count == 1 &&
              recuperadas122[0].FechaHoraSalida == valida122.FechaHoraSalida,
        $"Un registro con {caso} se rechaza al cargar y se recupera el respaldo");
}
void Inconsistente122(string caso, string fragmento, params Visita[] lista)
{
    string ruta = Path.Combine(carpeta18, "inconsistente-" + caso);
    new VisitaRepository(ruta).GuardarVisitas(lista.ToList());
    DebeFallarOperacion(() => NuevoVisitaController(ruta), fragmento, $"Visitas con {caso}");
}
Inconsistente122("ids-repetidos", "identificadores repetidos",
    new Visita(1, 1, dia18.AddHours(8), dia18.AddHours(9)), new Visita(1, 2, dia18.AddHours(8), dia18.AddHours(9)));
Inconsistente122("dos-abiertas", "superpuestas del usuario 1",
    new Visita(1, 1, dia18.AddHours(8), null), new Visita(2, 1, dia18.AddHours(10), null));
Inconsistente122("abierta-seguida", "superpuestas del usuario 1",
    new Visita(1, 1, dia18.AddHours(8), null), new Visita(2, 1, dia18.AddHours(10), dia18.AddHours(11)));
Inconsistente122("intervalos-cruzados", "superpuestas del usuario 2",
    new Visita(1, 2, dia18.AddHours(8), dia18.AddHours(10)), new Visita(2, 2, dia18.AddHours(9), dia18.AddHours(11)));
Inconsistente122("misma-entrada", "superpuestas del usuario 2",
    new Visita(1, 2, dia18.AddHours(8), dia18.AddHours(9)), new Visita(2, 2, dia18.AddHours(8), dia18.AddHours(10)));
Inconsistente122("visita-contenida", "superpuestas del usuario 1",
    new Visita(1, 1, dia18.AddHours(8), dia18.AddHours(12)), new Visita(2, 1, dia18.AddHours(9), dia18.AddHours(10)),
    new Visita(3, 1, dia18.AddHours(13), dia18.AddHours(14)));
Comprobar(NuevoVisitaController(carpeta120).ObtenerVisitas().Count == 8,
    "Se aceptan visitas consecutivas con límites iguales y visitas superpuestas de usuarios diferentes");
string carpetaSinRecuperar122 = Path.Combine(carpeta18, "sin-recuperacion");
new VisitaRepository(carpetaSinRecuperar122).GuardarVisitas(new List<Visita> { valida122 });
new VisitaRepository(carpetaSinRecuperar122).GuardarVisitas(new List<Visita> { valida122, new Visita(2, 1, dia18.AddHours(9), null) });
DebeFallarOperacion(() => NuevoVisitaController(carpetaSinRecuperar122), "superpuestas",
    "Una inconsistencia entre registros no provoca la recuperación automática del respaldo válido");
string carpetaRespaldo122 = Path.Combine(carpeta18, "respaldo-inconsistente");
var inconsistentes122 = new List<Visita> { valida122, new Visita(2, 1, dia18.AddHours(9), null) };
new VisitaRepository(carpetaRespaldo122).GuardarVisitas(inconsistentes122);
new VisitaRepository(carpetaRespaldo122).GuardarVisitas(inconsistentes122);
File.WriteAllText(Path.Combine(carpetaRespaldo122, "visitas.json"), "[ dañado");
DebeFallarOperacion(() => NuevoVisitaController(carpetaRespaldo122), "superpuestas",
    "La consistencia también se verifica en las visitas recuperadas del respaldo");

Console.WriteLine("123. Fallos de almacenamiento");
string carpeta123 = Path.Combine(carpeta18, "fallos");
string rutaJson123 = Path.Combine(carpeta123, "visitas.json");
var visitas123 = SembrarVisitas18(carpeta123, new Visita(1, 2, DateTime.Now.AddHours(-1), null));
string estado123 = EstadoVisitas18(carpeta123);
bool falloEntrada123 = false;
ConArchivoBloqueado16(rutaJson123, () => falloEntrada123 = FallaAlmacenamiento18(() => visitas123.RegistrarEntrada(1)));
Comprobar(falloEntrada123 && visitas123.ObtenerVisitaEnCurso(1) == null && visitas123.ObtenerVisitas().Count == 1 &&
          EstadoVisitas18(carpeta123) == estado123,
    "Si falla el guardado de una entrada, no queda en memoria, el archivo no cambia y no quedan temporales");
Comprobar(visitas123.RegistrarEntrada(1).Id == 2, "El reintento de la entrada usa el identificador que no se consumió");
bool falloSalida123 = false;
ConArchivoBloqueado16(rutaJson123, () => falloSalida123 = FallaAlmacenamiento18(() => visitas123.RegistrarSalida(1)));
Comprobar(falloSalida123 && visitas123.ObtenerVisitaPorId(1)!.EnCurso && NuevoVisitaController(carpeta123).ObtenerVisitaPorId(1)!.EnCurso,
    "Si falla el guardado de una salida, la visita sigue en curso en memoria y en el archivo");
Comprobar(!visitas123.RegistrarSalida(1).EnCurso && !NuevoVisitaController(carpeta123).ObtenerVisitaPorId(1)!.EnCurso,
    "El reintento de la salida cierra la visita");

Console.WriteLine("124. Respaldos y ausencia de escrituras");
string carpeta124 = Path.Combine(carpeta18, "respaldo");
SembrarVisitas18(carpeta124, Historial18());
File.WriteAllText(Path.Combine(carpeta124, "visitas.json"), "[ dañado");
string estado124 = EstadoVisitas18(carpeta124);
var respaldo124 = NuevoVisitaController(carpeta124);
Comprobar(respaldo124.DatosRecuperadosDelRespaldo && SonVisitas(respaldo124.ObtenerVisitas(1, dia18, dia18), 5, 3, 2, 1) && respaldo124.ObtenerVisitaPorId(5) != null &&
          respaldo124.ObtenerVisitaEnCurso(2)?.Id == 7 && respaldo124.HayVisitasRegistradas(1),
    "Con datos válidos del respaldo funcionan el historial, los filtros y las consultas individuales");
DebeFallarOperacion(() => respaldo124.RegistrarEntrada(1), "copia de respaldo", "Con datos del respaldo la entrada está bloqueada");
DebeFallarOperacion(() => respaldo124.RegistrarSalida(7), "copia de respaldo", "Con datos del respaldo la salida está bloqueada");
Comprobar(respaldo124.ObtenerVisitaEnCurso(1) == null && respaldo124.ObtenerVisitaPorId(7)!.EnCurso &&
          respaldo124.ObtenerVisitas().Count == 8 && EstadoVisitas18(carpeta124) == estado124,
    "Las escrituras bloqueadas no cambian la memoria, el archivo principal ni el respaldo");
Comprobar(EstadoVisitas18(carpeta120) == estado120 && Archivos17(carpeta120) == "visitas.json|visitas.json.bak",
    "Las consultas de la sección 120 no modificaron archivos, respaldos ni fechas de modificación, ni crearon otros archivos");
Comprobar(!File.Exists(Path.Combine(rutaReal, "visitas.json")),
    "Las pruebas no crean visitas.json en la carpeta real");

// ===================== PBI 1.7.2 =====================
// Las asignaciones se siembran con fechas de asignación controladas, porque AsignarRutina no acepta fechas pasadas.
string carpeta19 = Path.Combine(carpeta, "pbi-1-7-2");
DateTime dia19 = hoy.AddDays(-20);
DateTime creacionRutinas19 = dia19.AddDays(-30);
static Entrenador Entrenador19(int id, string nombre, string apellido, TipoEntrenador tipo, EstadoCuenta estado) =>
    new(id, $"ID-{id}", nombre, apellido, null, Fecha(1990, 1, 1), $"entrenador{id}@buddy.com", $"entrenador{id}",
        "88881234", "hash", "sal", tipo, EspecialidadEntrenador.EntrenamientoFuerza, null, 2, Entrenador.RolEntrenador, estado, DateTime.Now);
// Se entregan desordenados para comprobar que la rutina los ordena por día y orden.
static List<EjercicioRutina> Ejercicios19() => new()
{
    new(3, "Peso muerto", "Descripción", DiaSemana.Jueves, 1, 3, 8, 120, null, null),
    new(2, "Press de banca", "Descripción", DiaSemana.Lunes, 2, 3, 12, 60, null, null),
    new(1, "Sentadilla", "Descripción", DiaSemana.Lunes, 1, 4, 10, 90, 40m, "Espalda recta")
};
// Todas las rutinas las creó el entrenador 2, que no es quien realiza las asignaciones del usuario 1.
Rutina Rutina19(int id, string nombre, DateTime? modificacion = null, EstadoRutina estado = EstadoRutina.Activa,
    DateTime? eliminacion = null) =>
    new(id, nombre, ObjetivoRutina.AcondicionamientoGeneral, NivelDificultad.Principiante, "Descripción", 45,
        new[] { DiaSemana.Lunes, DiaSemana.Jueves }, Ejercicios19(), 2, creacionRutinas19, estado, modificacion, 0, eliminacion);
static List<Entrenador> Entrenadores19() => new()
{
    Entrenador19(1, "Laura", "Rojas", TipoEntrenador.EntrenadorPersonal, EstadoCuenta.Activo),
    Entrenador19(2, "Mario", "Vega", TipoEntrenador.EntrenadorPersonal, EstadoCuenta.Inactivo),
    Entrenador19(3, "Sofía", "Mora", TipoEntrenador.InstructorClasesGrupales, EstadoCuenta.Activo)
};
// La 1 nunca se modificó, la 2 se modificó antes de asignarse, la 3 después, la 4 está eliminada
// y la 5 se modificó exactamente en el instante de su asignación. La rutina 9 y el entrenador 4 no existen.
List<Rutina> Rutinas19(DateTime? modificacionMovilidad = null) => new()
{
    Rutina19(1, "Fuerza"),
    Rutina19(2, "Cardio", dia19.AddDays(-5)),
    Rutina19(3, "Movilidad", modificacionMovilidad),
    Rutina19(4, "Retirada", null, EstadoRutina.Eliminada, dia19.AddDays(4)),
    Rutina19(5, "Igual", dia19.AddDays(1))
};
// La 2 y la 3 se asignaron en la misma fecha y hora; la 4 en el último instante del día y la 6 en el primero del siguiente.
List<AsignacionRutina> Asignaciones19() => new()
{
    new(1, 1, 1, 1, dia19.AddDays(1), dia19.AddDays(10), 2, "Calentar antes", dia19.AddHours(8)),
    new(2, 1, 2, 3, dia19.AddDays(3), hoy.AddDays(5), 3, null, dia19.AddHours(17).AddMinutes(30)),
    new(3, 1, 3, 2, hoy.AddDays(3), hoy.AddDays(10), 1, null, dia19.AddHours(17).AddMinutes(30)),
    new(4, 1, 4, 9, dia19.AddDays(1), dia19.AddDays(2), 2, null, dia19.AddDays(1).AddTicks(-1)),
    new(5, 1, 1, 4, dia19.AddDays(-2), dia19.AddDays(-1), 2, null, dia19.AddDays(-3).AddHours(10)),
    new(6, 1, 1, 5, dia19.AddDays(5), dia19.AddDays(6), 2, null, dia19.AddDays(1)),
    new(7, 2, 1, 1, hoy, hoy.AddDays(7), 2, null, dia19.AddHours(12)),
    new(8, 3, 1, 1, dia19.AddDays(-9), dia19.AddDays(-8), 2, null, dia19.AddDays(-10).AddHours(9))
};
// Cada archivo se guarda dos veces para que también exista su respaldo.
void Sembrar19(string ruta, List<Rutina>? rutinasRespaldo = null)
{
    for (int i = 0; i < 2; i++)
    {
        new EntrenadorRepository(ruta).GuardarEntrenadores(Entrenadores19());
        new RutinaRepository(ruta).GuardarRutinas(i == 0 && rutinasRespaldo != null ? rutinasRespaldo : Rutinas19(dia19.AddDays(2)));
        new AsignacionRutinaRepository(ruta).GuardarAsignaciones(Asignaciones19());
    }
}
(HistorialRutinasController Historial, AsignacionRutinaController Asignaciones, RutinaController Rutinas, EntrenadorController Entrenadores)
    Entorno19(string ruta)
{
    var entrenadores = new EntrenadorController(new EntrenadorRepository(ruta), usuariosFicticios);
    var rutinas = new RutinaController(new RutinaRepository(ruta), entrenadores);
    var asignaciones = new AsignacionRutinaController(new AsignacionRutinaRepository(ruta),
        id => usuariosPrueba.GetValueOrDefault(id), entrenadores, rutinas);
    return (new HistorialRutinasController(asignaciones, rutinas, entrenadores), asignaciones, rutinas, entrenadores);
}
static bool SonAsignaciones(IEnumerable<EntradaHistorialRutina> lista, params int[] ids) => lista.Select(e => e.IdAsignacion).SequenceEqual(ids);
static string ArchivosRutinas19(string ruta) => Archivos17(ruta) + string.Concat(
    new[] { "entrenadores.json", "rutinas.json", "asignaciones_rutinas.json" }
        .SelectMany(n => new[] { n, n + ".bak" }).Select(n => Marca(Path.Combine(ruta, n))));
string carpeta125 = Path.Combine(carpeta19, "historial");
Sembrar19(carpeta125);
string estado125 = ArchivosRutinas19(carpeta125);
var entorno125 = Entorno19(carpeta125);
var historial125 = entorno125.Historial;

Console.WriteLine("125. Historial de rutinas de un usuario (PBI 1.7.2)");
Comprobar(LanzaNulo18(() => new HistorialRutinasController(null!, entorno125.Rutinas, entorno125.Entrenadores)) &&
          LanzaNulo18(() => new HistorialRutinasController(entorno125.Asignaciones, null!, entorno125.Entrenadores)) &&
          LanzaNulo18(() => new HistorialRutinasController(entorno125.Asignaciones, entorno125.Rutinas, null!)),
    "El constructor rechaza cada una de las tres dependencias nulas");
Comprobar(SonAsignaciones(historial125.ObtenerHistorial(1), 6, 4, 3, 2, 1, 5),
    "El historial va de la fecha de asignación más reciente a la más antigua, incluidas horas distintas del mismo día");
Comprobar(historial125.ObtenerHistorial(1)[2].FechaAsignacion == historial125.ObtenerHistorial(1)[3].FechaAsignacion,
    "Con la misma fecha y hora de asignación se desempata por ID descendente");
Comprobar(SonAsignaciones(historial125.ObtenerHistorial(2), 7) && SonAsignaciones(historial125.ObtenerHistorial(3), 8),
    "Cada usuario ve solo sus asignaciones, también un usuario que ya no está registrado");
Comprobar(historial125.ObtenerHistorial(9).Count == 0, "Un usuario sin asignaciones obtiene una lista vacía");
DebeFallar(() => historial125.ObtenerHistorial(0), "El usuario seleccionado no es válido", "Historial de un usuario cero");
DebeFallar(() => historial125.ObtenerHistorial(-1), "El usuario seleccionado no es válido", "Historial de un usuario negativo");
EntradaHistorialRutina primera125 = historial125.ObtenerHistorial(1).Single(e => e.IdAsignacion == 1);
Comprobar(primera125.IdUsuario == 1 && primera125.IdRutina == 1 && primera125.NombreRutina == "Fuerza" &&
          primera125.EstadoRutina == EstadoRutina.Activa && primera125.FrecuenciaSemanal == 2 && primera125.Indicaciones == "Calentar antes",
    "La entrada muestra el nombre de la rutina, su estado, la frecuencia y las indicaciones");
Comprobar(primera125.IdEntrenador == 1 && primera125.NombreEntrenador == "Laura Rojas",
    "Se muestra el entrenador de la asignación, no el entrenador creador de la rutina");
Comprobar(primera125.FechaAsignacion == dia19.AddHours(8) && primera125.FechaInicio == dia19.AddDays(1) &&
          primera125.FechaFin == dia19.AddDays(10) && primera125.FechaAsignacion.Date != primera125.FechaInicio,
    "La fecha de asignación conserva su hora y es distinta de la fecha de inicio");
Comprobar(historial125.ObtenerHistorial(1).Single(e => e.IdAsignacion == 3).Estado == EstadoAsignacion.Programada &&
          historial125.ObtenerHistorial(1).Single(e => e.IdAsignacion == 2).Estado == EstadoAsignacion.Activa &&
          primera125.Estado == EstadoAsignacion.Finalizada,
    "Se incluyen las asignaciones programadas, activas y finalizadas");
List<EntradaHistorialRutina> modificable125 = historial125.ObtenerHistorial(1);
modificable125.Clear();
Comprobar(historial125.ObtenerHistorial(1).Count == 6 && entorno125.Asignaciones.ObtenerAsignaciones().Count == 8,
    "Modificar la colección devuelta no afecta al estado interno de los controladores");

Console.WriteLine("126. Filtro por fecha de asignación");
Comprobar(SonAsignaciones(historial125.ObtenerHistorial(1, dia19, dia19), 4, 3, 2, 1),
    "Un único día incluye las asignaciones de distintas horas y la del último instante representable");
Comprobar(SonAsignaciones(historial125.ObtenerHistorial(1, dia19.AddDays(1), dia19.AddDays(1)), 6),
    "Se filtra por fecha de asignación: las de ese día de inicio, pero asignadas antes, no se incluyen");
Comprobar(SonAsignaciones(historial125.ObtenerHistorial(1, desde: dia19.AddDays(1)), 6) &&
          SonAsignaciones(historial125.ObtenerHistorial(1, hasta: dia19), 4, 3, 2, 1, 5),
    "Los límites son independientes e incluyen su día completo");
Comprobar(SonAsignaciones(historial125.ObtenerHistorial(1, dia19.AddHours(20), dia19.AddHours(7)), 4, 3, 2, 1),
    "Se ignora la hora de los parámetros");
DebeFallar(() => historial125.ObtenerHistorial(1, dia19.AddDays(1), dia19),
    "La fecha inicial no puede ser posterior a la fecha final", "Rango invertido");
Comprobar(historial125.ObtenerHistorial(1, DateTime.MinValue, DateTime.MaxValue).Count == 6 &&
          historial125.ObtenerHistorial(1, desde: DateTime.MaxValue).Count == 0 && historial125.ObtenerHistorial(1, hasta: DateTime.MinValue).Count == 0,
    "Las fechas extremas no producen desbordamientos");

Console.WriteLine("127. Filtro por estado, combinación y consulta general");
Comprobar(SonAsignaciones(historial125.ObtenerHistorial(1, estado: EstadoAsignacion.Finalizada), 6, 4, 1, 5) &&
          SonAsignaciones(historial125.ObtenerHistorial(1, estado: EstadoAsignacion.Activa), 2) &&
          SonAsignaciones(historial125.ObtenerHistorial(1, estado: EstadoAsignacion.Programada), 3),
    "Se filtra por estado del período");
Comprobar(SonAsignaciones(historial125.ObtenerHistorial(1, dia19, dia19, EstadoAsignacion.Finalizada), 4, 1) &&
          historial125.ObtenerHistorial(2, dia19, dia19, EstadoAsignacion.Programada).Count == 0,
    "Usuario, fechas y estado se combinan");
Comprobar(SonAsignaciones(historial125.ObtenerHistorial(), 6, 4, 3, 2, 7, 1, 5, 8) &&
          SonAsignaciones(historial125.ObtenerHistorial(null, dia19, dia19), 4, 3, 2, 7, 1),
    "La consulta general incluye a todos los usuarios con el mismo orden y filtros");
DebeFallar(() => historial125.ObtenerHistorial(1, estado: (EstadoAsignacion)9), "El estado seleccionado no es válido", "Estado no definido");
DebeFallar(() => historial125.ObtenerHistorial(0, dia19.AddDays(1), dia19, (EstadoAsignacion)9), "El usuario seleccionado no es válido",
    "Con todos los filtros inválidos, primero se valida el usuario");
DebeFallar(() => historial125.ObtenerHistorial(1, dia19.AddDays(1), dia19, (EstadoAsignacion)9), "El estado seleccionado no es válido",
    "Con estado y rango inválidos, se valida el estado antes que el rango");

Console.WriteLine("128. Consulta individual y propiedad de la asignación");
Comprobar(historial125.ObtenerEntrada(1, 1) == primera125, "La consulta individual devuelve la misma entrada que el historial");
Comprobar(historial125.ObtenerEntrada(2, 7).NombreRutina == "Fuerza", "Cada usuario consulta sus propias asignaciones");
foreach ((int usuario, int asignacion, string esperado, string caso) in new[] {
    (1, 7, "La asignación seleccionada no existe.", "de otro usuario"),
    (1, 99, "La asignación seleccionada no existe.", "inexistente"),
    (1, 0, "La asignación seleccionada no es válida.", "con ID cero"),
    (0, 1, "El usuario seleccionado no es válido.", "con usuario cero") })
    Comprobar(MensajeDeError17(() => historial125.ObtenerEntrada(usuario, asignacion)) == esperado &&
              MensajeDeError17(() => historial125.ObtenerEjercicios(usuario, asignacion)) == esperado,
        $"Entrada y ejercicios de una asignación {caso} -> \"{esperado}\"");

Console.WriteLine("129. Ejercicios de una asignación");
IReadOnlyList<EjercicioRutina> ejercicios129 = historial125.ObtenerEjercicios(1, 1);
Comprobar(ejercicios129.Select(e => (e.Dia, e.Orden, e.Nombre)).SequenceEqual(new[] {
              (DiaSemana.Lunes, 1, "Sentadilla"), (DiaSemana.Lunes, 2, "Press de banca"), (DiaSemana.Jueves, 1, "Peso muerto") }),
    "Los ejercicios se ordenan por día y orden");
EjercicioRutina sentadilla129 = ejercicios129[0];
Comprobar(sentadilla129.Id == 1 && sentadilla129.Series == 4 && sentadilla129.Repeticiones == 10 && sentadilla129.DescansoSegundos == 90 &&
          sentadilla129.PesoRecomendadoKg == 40m && sentadilla129.Indicaciones == "Espalda recta" && sentadilla129.Descripcion == "Descripción",
    "Se conservan las series, repeticiones, descanso, peso, indicaciones y descripción");
bool soloLectura129;
try { ((IList<EjercicioRutina>)ejercicios129).Add(sentadilla129); soloLectura129 = false; }
catch (NotSupportedException) { soloLectura129 = true; }
Comprobar(soloLectura129 && historial125.ObtenerEjercicios(1, 1).Count == 3 && entorno125.Rutinas.ObtenerRutinaPorId(1)!.Ejercicios.Count == 3,
    "La colección de ejercicios no permite modificar la rutina");
Comprobar(historial125.ObtenerEjercicios(1, 5).Count == 3, "Se consultan los ejercicios de una rutina eliminada");
IReadOnlyList<EjercicioRutina> sinRutina129 = historial125.ObtenerEjercicios(1, 4);
Comprobar(sinRutina129 != null && sinRutina129.Count == 0, "Si la rutina no existe se devuelve una colección vacía, nunca null");

Console.WriteLine("130. Rutinas modificadas, eliminadas y referencias inexistentes");
EntradaHistorialRutina Entrada130(int id) => historial125.ObtenerEntrada(1, id);
Comprobar(!Entrada130(1).RutinaModificadaDespuesDeAsignar, "Una rutina sin fecha de modificación no se marca como modificada");
Comprobar(!Entrada130(3).RutinaModificadaDespuesDeAsignar, "Una rutina modificada antes de la asignación no se marca");
Comprobar(!Entrada130(6).RutinaModificadaDespuesDeAsignar, "Una modificación en el mismo instante de la asignación no se marca");
Comprobar(Entrada130(2).RutinaModificadaDespuesDeAsignar, "Una rutina modificada después de la asignación se marca");
Comprobar(Entrada130(5).EstadoRutina == EstadoRutina.Eliminada && Entrada130(5).NombreRutina == "Retirada" &&
          !Entrada130(5).RutinaModificadaDespuesDeAsignar,
    "Una rutina eliminada conserva su nombre y la eliminación no cuenta como modificación");
EntradaHistorialRutina inexistente130 = Entrada130(4);
Comprobar(inexistente130.NombreRutina == null && inexistente130.EstadoRutina == null && !inexistente130.RutinaModificadaDespuesDeAsignar &&
          inexistente130.NombreEntrenador == null && inexistente130.IdRutina == 9 && inexistente130.IdEntrenador == 4,
    "Una rutina y un entrenador inexistentes quedan en null y conservan sus identificadores");
Comprobar(Entrada130(2).NombreEntrenador == "Mario Vega" && Entrada130(3).NombreEntrenador == "Sofía Mora",
    "Se muestran el entrenador inactivo y el entrenador que cambió de tipo");
Comprobar(historial125.ObtenerHistorial().Count == entorno125.Asignaciones.ObtenerAsignaciones().Count,
    "Ninguna asignación queda oculta por referencias inexistentes");
Comprobar(HistorialRutinasController.MensajeRutinaNoDisponible == "La información de la rutina de esta asignación no está disponible." &&
          HistorialRutinasController.MensajeRutinaEliminada == "Esta rutina fue eliminada; se conserva para el historial." &&
          HistorialRutinasController.MensajeRutinaModificada ==
              "La rutina se modificó después de esta asignación; los ejercicios corresponden a su versión actual.",
    "Mensajes para rutinas no disponibles, eliminadas y modificadas");

Console.WriteLine("131. Mensajes, privacidad y reinicio");
Comprobar(historial125.HayAsignaciones() && historial125.HayAsignaciones(1) && historial125.HayAsignaciones(3) &&
          !historial125.HayAsignaciones(9) && !Entorno19(Path.Combine(carpeta19, "vacio")).Historial.HayAsignaciones(),
    "HayAsignaciones distingue un historial vacío de una búsqueda sin coincidencias");
Comprobar(historial125.HayAsignaciones(2) && historial125.ObtenerHistorial(2, estado: EstadoAsignacion.Programada).Count == 0,
    "Historial con asignaciones pero sin coincidencias: corresponde MensajeSinCoincidencias");
DebeFallar(() => historial125.HayAsignaciones(0), "El usuario seleccionado no es válido", "HayAsignaciones con usuario cero");
Comprobar(HistorialRutinasController.MensajeSinHistorial == "No hay rutinas asignadas en el historial." &&
          HistorialRutinasController.MensajeSinCoincidencias == "No hay rutinas asignadas que coincidan con los filtros seleccionados.",
    "Los mensajes de historial vacío y búsqueda sin coincidencias son distintos");
var propiedades131 = typeof(EntradaHistorialRutina).GetProperties();
string[] sensibles131 = { "Contrasena", "Hash", "Salt", "Correo", "Telefono", "Identificacion" };
Type[] modelos131 = { typeof(Entrenador), typeof(Usuario), typeof(Rutina), typeof(AsignacionRutina), typeof(EjercicioRutina) };
Comprobar(propiedades131.Length == 14 && !propiedades131.Any(p => sensibles131.Any(s => p.Name.Contains(s, StringComparison.OrdinalIgnoreCase))) &&
          !propiedades131.Any(p => modelos131.Contains(p.PropertyType) ||
                                   (p.PropertyType != typeof(string) && typeof(System.Collections.IEnumerable).IsAssignableFrom(p.PropertyType))),
    "La proyección no expone datos sensibles, modelos completos ni colecciones");
Comprobar(Entorno19(carpeta125).Historial.ObtenerHistorial().SequenceEqual(historial125.ObtenerHistorial()),
    "Después de reiniciar los controladores el historial es idéntico");

Console.WriteLine("132. Respaldos y ausencia de escrituras");
Comprobar(!historial125.DatosRecuperadosDelRespaldo, "Sin respaldos, el indicador combinado es false");
foreach ((string archivo, Func<(HistorialRutinasController Historial, AsignacionRutinaController Asignaciones, RutinaController Rutinas,
    EntrenadorController Entrenadores), bool> propio) in new (string, Func<(HistorialRutinasController, AsignacionRutinaController,
    RutinaController, EntrenadorController), bool>)[] {
    ("asignaciones_rutinas.json", e => e.Item2.DatosRecuperadosDelRespaldo && !e.Item3.DatosRecuperadosDelRespaldo && !e.Item4.DatosRecuperadosDelRespaldo),
    ("rutinas.json", e => e.Item3.DatosRecuperadosDelRespaldo && !e.Item2.DatosRecuperadosDelRespaldo && !e.Item4.DatosRecuperadosDelRespaldo),
    ("entrenadores.json", e => e.Item4.DatosRecuperadosDelRespaldo && !e.Item2.DatosRecuperadosDelRespaldo && !e.Item3.DatosRecuperadosDelRespaldo) })
{
    string ruta132 = Path.Combine(carpeta19, "respaldo-" + Path.GetFileNameWithoutExtension(archivo));
    Sembrar19(ruta132);
    File.WriteAllText(Path.Combine(ruta132, archivo), "[ dañado");
    string estadoRespaldo132 = ArchivosRutinas19(ruta132);
    var respaldo132 = Entorno19(ruta132);
    Comprobar(propio(respaldo132) && respaldo132.Historial.DatosRecuperadosDelRespaldo &&
              respaldo132.Historial.ObtenerHistorial().SequenceEqual(historial125.ObtenerHistorial()) &&
              respaldo132.Historial.ObtenerEjercicios(1, 1).Count == 3 && ArchivosRutinas19(ruta132) == estadoRespaldo132,
        $"Con {archivo} recuperado del respaldo se activa su indicador y el combinado, y las consultas funcionan sin escribir");
}
var bloqueado132 = Entorno19(Path.Combine(carpeta19, "respaldo-asignaciones_rutinas"));
DebeFallarOperacion(() => bloqueado132.Asignaciones.AsignarRutina(1, 1, 1, hoy.AddDays(30), hoy.AddDays(40), 2, null),
    "copia de respaldo", "Con asignaciones del respaldo la escritura sigue bloqueada");
string carpetaAntigua132 = Path.Combine(carpeta19, "respaldo-antiguo");
Sembrar19(carpetaAntigua132, rutinasRespaldo: Rutinas19());
File.WriteAllText(Path.Combine(carpetaAntigua132, "rutinas.json"), "[ dañado");
var antiguo132 = Entorno19(carpetaAntigua132).Historial;
Comprobar(antiguo132.DatosRecuperadosDelRespaldo && !antiguo132.ObtenerEntrada(1, 2).RutinaModificadaDespuesDeAsignar,
    "Con un respaldo antiguo, el indicador de modificación solo refleja las fechas disponibles en el respaldo");
Rutina movilidad132 = entorno125.Rutinas.ObtenerRutinaPorId(3)!;
Rutina retirada132 = entorno125.Rutinas.ObtenerRutinaPorId(4)!;
Comprobar(ArchivosRutinas19(carpeta125) == estado125 && movilidad132.FechaModificacion == dia19.AddDays(2) &&
          retirada132.FechaEliminacion == dia19.AddDays(4) && retirada132.Estado == EstadoRutina.Eliminada,
    "Las consultas de las secciones 125 a 131 no modificaron archivos, respaldos, fechas de modificación ni rutinas");
Comprobar(Archivos17(carpeta125) == "asignaciones_rutinas.json|asignaciones_rutinas.json.bak|entrenadores.json|entrenadores.json.bak|" +
          "rutinas.json|rutinas.json.bak",
    "Las consultas no crean archivos JSON adicionales, temporales ni notificaciones");
Comprobar(entorno125.Asignaciones.AsignarRutina(1, 1, 1, hoy.AddDays(30), hoy.AddDays(40), 2, null).Id == 9,
    "Las consultas no alteran el contador de identificadores de las asignaciones");

// ===================== PBI 1.7.3 =====================
// Las mediciones con fechas de registro controladas se siembran, porque el registro siempre usa la hora actual.
// Ninguna prueba depende de que transcurra un tiempo mínimo entre dos llamadas a DateTime.Now.
string carpeta20 = Path.Combine(carpeta, "pbi-1-7-3");
DateTime dia20 = hoy.AddDays(-15);
MedicionController NuevoMedicionController(string ruta) =>
    new(new MedicionRepository(ruta), id => usuariosPrueba.GetValueOrDefault(id));
MedicionFisica Modelo20(decimal peso = 70m, decimal estatura = 175m, decimal? cintura = null, decimal? pecho = null,
    decimal? cadera = null, decimal? brazo = null, decimal? muslo = null, decimal? grasa = null, int id = 1, int usuario = 1,
    DateTime? medicion = null, DateTime? registro = null) =>
    new(id, usuario, medicion ?? dia20.AddHours(7), registro ?? dia20.AddHours(7), peso, estatura, cintura, pecho, cadera, brazo, muslo, grasa);
static MedicionFisica Medicion20(int id, int usuario, DateTime medicion, DateTime? registro = null, decimal peso = 70.5m) =>
    new(id, usuario, medicion, registro ?? medicion.AddMinutes(5), peso, 170m, 80m, null, null, null, null, 20.5m);
// Se guarda dos veces para que también exista un respaldo.
MedicionController SembrarMediciones20(string ruta, params MedicionFisica[] lista)
{
    new MedicionRepository(ruta).GuardarMediciones(lista.ToList());
    new MedicionRepository(ruta).GuardarMediciones(lista.ToList());
    return NuevoMedicionController(ruta);
}
static bool SonMediciones(IEnumerable<MedicionFisica> lista, params int[] ids) => lista.Select(m => m.Id).SequenceEqual(ids);
static List<(int, int, DateTime, DateTime, decimal, decimal, decimal?, decimal?, decimal?, decimal?, decimal?, decimal?)> Instantanea20(
    MedicionController c) => c.ObtenerMediciones().Select(m => (m.Id, m.IdUsuario, m.FechaMedicion, m.FechaRegistro, m.PesoKg,
        m.EstaturaCm, m.CinturaCm, m.PechoCm, m.CaderaCm, m.BrazoCm, m.MusloCm, m.PorcentajeGrasa)).ToList();
static string EstadoMediciones20(string ruta) => Archivos17(ruta) +
    Marca(Path.Combine(ruta, "mediciones_fisicas.json")) + Marca(Path.Combine(ruta, "mediciones_fisicas.json.bak"));
(NotificadorMediciones Notificador, MedicionController Mediciones, NotificacionController Notificaciones) Entorno20(string ruta)
{
    var mediciones = NuevoMedicionController(ruta);
    var notificaciones = NuevoNotificacionController(ruta);
    return (new NotificadorMediciones(notificaciones, mediciones), mediciones, notificaciones);
}
// Historial: la 3 se midió al inicio del día, pero se registró después que todas; la 2 y la 4 comparten fecha y hora
// (usuarios distintos); la 5 es del último instante del día y la 6 del primero del siguiente; la 7 es de un usuario no registrado.
MedicionFisica[] Historial20() => new[]
{
    Medicion20(1, 1, dia20.AddHours(8)),
    Medicion20(2, 1, dia20.AddHours(18)),
    Medicion20(3, 1, dia20, dia20.AddDays(3)),
    Medicion20(4, 2, dia20.AddHours(18)),
    Medicion20(5, 1, dia20.AddDays(1).AddTicks(-1)),
    Medicion20(6, 1, dia20.AddDays(1)),
    Medicion20(7, 3, dia20.AddDays(-1))
};

Console.WriteLine("133. Modelo MedicionFisica (PBI 1.7.3)");
DateTime medida133 = dia20.AddHours(7);
DateTime registro133 = dia20.AddDays(2).AddHours(10);
var completa133 = new MedicionFisica(1, 2, medida133, registro133, 82.5m, 181.25m, 90.75m, 104m, 99.5m, 35.25m, 58m, 23.45m);
Comprobar(completa133.Id == 1 && completa133.IdUsuario == 2 && completa133.PesoKg == 82.5m && completa133.EstaturaCm == 181.25m &&
          completa133.CinturaCm == 90.75m && completa133.PechoCm == 104m && completa133.CaderaCm == 99.5m &&
          completa133.BrazoCm == 35.25m && completa133.MusloCm == 58m && completa133.PorcentajeGrasa == 23.45m,
    "Una medición completa conserva el peso, la estatura y todas las medidas opcionales");
Comprobar(completa133.FechaMedicion == medida133 && completa133.FechaRegistro == registro133,
    "La fecha de medición y la fecha de registro se conservan por separado y con su hora");
var minima133 = Modelo20(id: 2);
Comprobar(minima133.CinturaCm == null && minima133.PechoCm == null && minima133.CaderaCm == null && minima133.BrazoCm == null &&
          minima133.MusloCm == null && minima133.PorcentajeGrasa == null && minima133.FechaMedicion == minima133.FechaRegistro,
    "Con solo los valores obligatorios las medidas opcionales quedan en null, y la medición puede coincidir con su registro");
Comprobar(minima133.Imc == 22.86m &&
          minima133.Imc == new Usuario(9, "Prueba Imc", "pimc", Fecha(1990, 1, 1), 70m, 1.75m, "imc@correo.com").IMC,
    "El IMC convierte la estatura a metros y redondea a dos decimales como Usuario.IMC");
Comprobar(Modelo20(700m, 0.01m).Imc == 70000000000m && Modelo20(0.01m, 300m).Imc == 0m &&
          Modelo20(700m, 300m).Imc == 77.78m && Modelo20(0.01m, 0.01m).Imc == 1000000m,
    "El IMC se calcula con los valores extremos admitidos sin divisiones por cero ni desbordamientos");
foreach ((string dato, Func<decimal, MedicionFisica> crear, decimal admitido, decimal rechazado, string rango) in
    new (string, Func<decimal, MedicionFisica>, decimal, decimal, string)[] {
    ("El peso", v => Modelo20(peso: v), 700m, 700.01m, "mayor que 0 y menor o igual a 700"),
    ("La estatura", v => Modelo20(estatura: v), 300m, 300.01m, "mayor que 0 y menor o igual a 300"),
    ("La cintura", v => Modelo20(cintura: v), 300m, 300.01m, "mayor que 0 y menor o igual a 300"),
    ("El pecho", v => Modelo20(pecho: v), 300m, 300.01m, "mayor que 0 y menor o igual a 300"),
    ("La cadera", v => Modelo20(cadera: v), 300m, 300.01m, "mayor que 0 y menor o igual a 300"),
    ("El brazo", v => Modelo20(brazo: v), 300m, 300.01m, "mayor que 0 y menor o igual a 300"),
    ("El muslo", v => Modelo20(muslo: v), 300m, 300.01m, "mayor que 0 y menor o igual a 300"),
    ("El porcentaje de grasa", v => Modelo20(grasa: v), 99.99m, 100m, "mayor que 0 y menor que 100") })
{
    Comprobar(MensajeDeError17(() => crear(0.01m)) == "(sin excepción)" && MensajeDeError17(() => crear(admitido)) == "(sin excepción)",
        $"{dato}: se admiten 0.01 y {admitido}");
    Comprobar(new[] { 0m, -1m, rechazado }.All(v => MensajeDeError17(() => crear(v)) == $"{dato} debe ser {rango}.") &&
              MensajeDeError17(() => crear(12.345m)) == $"{dato} admite como máximo 2 decimales.",
        $"{dato}: se rechazan 0, los negativos, {rechazado} y más de dos decimales");
}
Comprobar(Modelo20(peso: 70.10m).PesoKg == 70.10m && MensajeDeError17(() => Modelo20(peso: 70.105m)) == "El peso admite como máximo 2 decimales.",
    "Un valor con más de dos decimales se rechaza en lugar de redondearse silenciosamente");
Comprobar(Modelo20(cintura: null).CinturaCm == null &&
          MensajeDeError17(() => Modelo20(cintura: 0m)) == "La cintura debe ser mayor que 0 y menor o igual a 300." &&
          MensajeDeError17(() => Modelo20(grasa: 0m)) == "El porcentaje de grasa debe ser mayor que 0 y menor que 100.",
    "Null representa una medida no registrada y cero se rechaza en lugar de interpretarse como ausente");
DebeFallar(() => Modelo20(medicion: default(DateTime)), "La fecha de la medición es obligatoria", "Medición con fecha de medición vacía");
DebeFallar(() => Modelo20(registro: default(DateTime)), "La fecha de registro es obligatoria", "Medición con fecha de registro vacía");
DebeFallar(() => Modelo20(medicion: dia20.AddHours(8), registro: dia20.AddHours(8).AddTicks(-1)),
    "no puede ser posterior a su fecha de registro", "Fecha de medición posterior a la fecha de registro");
DateTime futuro133 = DateTime.Now.AddYears(1);
Comprobar(Modelo20(medicion: futuro133, registro: futuro133).FechaMedicion == futuro133,
    "El constructor no depende del reloj: acepta fechas futuras para poder validar los datos cargados");
try
{
    _ = Modelo20(id: 0);
    Comprobar(false, "Medición con ID cero (no lanzó excepción)");
}
catch (ArgumentOutOfRangeException)
{
    Comprobar(true, "Medición con ID cero -> ArgumentOutOfRangeException");
}
DebeFallar(() => Modelo20(usuario: 0), "La medición debe pertenecer a un usuario", "Medición sin usuario");
Comprobar(MedicionFisica.PesoMaximoKg == 700m && MedicionFisica.EstaturaMaximaCm == 300m && MedicionFisica.PerimetroMaximoCm == 300m &&
          MedicionFisica.LimitePorcentajeGrasa == 100m && MedicionFisica.DecimalesMaximos == 2,
    "Los límites técnicos se exponen como constantes para la futura interfaz");
string carpeta133 = Path.Combine(carpeta20, "modelo");
new MedicionRepository(carpeta133).GuardarMediciones(new List<MedicionFisica> { completa133, minima133 });
string json133 = File.ReadAllText(Path.Combine(carpeta133, "mediciones_fisicas.json"));
List<MedicionFisica> leidas133 = new MedicionRepository(carpeta133).CargarMediciones();
Comprobar(!json133.Contains("Imc") && json133.Contains("\"CinturaCm\": null") && json133.Contains("\"PorcentajeGrasa\": 23.45"),
    "El IMC no se almacena en el JSON y las medidas no registradas se guardan como null");
Comprobar(leidas133.Count == 2 && leidas133[0].FechaMedicion == medida133 && leidas133[0].FechaRegistro == registro133 &&
          leidas133[0].BrazoCm == 35.25m && leidas133[1].PechoCm == null && leidas133[0].Imc == completa133.Imc,
    "El JSON conserva las dos fechas, las medidas y los null, y el IMC se recalcula al cargar");
string carpetaSinOpcionales133 = Path.Combine(carpeta20, "sin-opcionales");
Directory.CreateDirectory(carpetaSinOpcionales133);
string jsonSinOpcionales133 = ReemplazarRegex(json133,
    ",\\s*\"(CinturaCm|PechoCm|CaderaCm|BrazoCm|MusloCm|PorcentajeGrasa)\": [^,\\r\\n}]+", "");
File.WriteAllText(Path.Combine(carpetaSinOpcionales133, "mediciones_fisicas.json"), jsonSinOpcionales133);
var repoSinOpcionales133 = new MedicionRepository(carpetaSinOpcionales133);
List<MedicionFisica> sinOpcionales133 = repoSinOpcionales133.CargarMediciones();
Comprobar(!jsonSinOpcionales133.Contains("CinturaCm") && !repoSinOpcionales133.DatosRecuperadosDelRespaldo && sinOpcionales133.Count == 2 &&
          sinOpcionales133.All(m => m.CinturaCm == null && m.PorcentajeGrasa == null) && sinOpcionales133[0].PesoKg == 82.5m,
    "Un JSON sin las medidas opcionales se carga con esas medidas en null");

Console.WriteLine("134. Registro de mediciones");
Comprobar(LanzaNulo18(() => new MedicionController((UsuarioController)null!)) &&
          LanzaNulo18(() => new MedicionController(null!, id => null)) &&
          LanzaNulo18(() => new MedicionController(new MedicionRepository(Path.Combine(carpeta20, "nulos")), null!)),
    "Ambos constructores rechazan dependencias nulas");
string carpeta134 = Path.Combine(carpeta20, "registro");
var mediciones134 = NuevoMedicionController(carpeta134);
DatosMedicion datos134 = new DatosMedicion(dia20.AddHours(9), 70.5m, 170m, CinturaCm: 80m);
DateTime antes134 = DateTime.Now;
MedicionFisica primera134 = mediciones134.RegistrarMedicion(1, datos134);
DateTime despues134 = DateTime.Now;
Comprobar(primera134.Id == 1 && primera134.IdUsuario == 1 && primera134.FechaMedicion == dia20.AddHours(9) &&
          primera134.FechaRegistro >= antes134 && primera134.FechaRegistro <= despues134 &&
          primera134.PesoKg == 70.5m && primera134.CinturaCm == 80m && primera134.PechoCm == null,
    "La medición se registra con el primer ID, la fecha de medición indicada y la fecha de registro actual");
Comprobar(primera134.FechaRegistro.Date != primera134.FechaMedicion.Date,
    "Una medición pasada conserva su fecha de medición, distinta de la fecha de registro");
Comprobar(Instantanea20(NuevoMedicionController(carpeta134)).SequenceEqual(Instantanea20(mediciones134)),
    "La medición queda guardada en mediciones_fisicas.json");
string archivo134 = Path.Combine(carpeta134, "mediciones_fisicas.json");
string marca134 = Marca(archivo134);
DebeFallar(() => mediciones134.RegistrarMedicion(null, datos134), "Debe seleccionar un usuario", "Medición sin usuario seleccionado");
DebeFallar(() => mediciones134.RegistrarMedicion(0, datos134), "El usuario seleccionado no es válido", "Medición con usuario cero");
DebeFallar(() => mediciones134.RegistrarMedicion(-1, datos134), "El usuario seleccionado no es válido", "Medición con usuario negativo");
DebeFallar(() => mediciones134.RegistrarMedicion(99, datos134), "El usuario seleccionado no existe", "Medición de un usuario inexistente");
Comprobar(LanzaNulo18(() => mediciones134.RegistrarMedicion(1, null!)), "Datos de medición nulos -> ArgumentNullException");
DebeFallar(() => mediciones134.RegistrarMedicion(1, datos134 with { FechaMedicion = DateTime.Now.AddMinutes(5) }),
    "La fecha de la medición no puede ser futura", "Medición futura");
DebeFallar(() => mediciones134.RegistrarMedicion(1, datos134 with { FechaMedicion = default }),
    "La fecha de la medición es obligatoria", "Medición con fecha vacía");
DebeFallar(() => mediciones134.RegistrarMedicion(1, datos134 with { FechaMedicion = Fecha(1994, 12, 31, 23, 59) }),
    "no puede ser anterior a la fecha de nacimiento del usuario", "Medición anterior al día de nacimiento");
DebeFallar(() => mediciones134.RegistrarMedicion(1, datos134 with { PesoKg = 0m }), "El peso debe ser mayor que 0", "Medición con peso cero");
DebeFallar(() => mediciones134.RegistrarMedicion(1, datos134 with { PorcentajeGrasa = 100m }), "menor que 100", "Medición con grasa del 100 %");
Comprobar(MensajeDeError17(() => mediciones134.RegistrarMedicion(1, datos134)) ==
          $"Ya existe una medición del usuario registrada el {FechaHora18(datos134.FechaMedicion)}.",
    "Se rechaza una medición del mismo usuario con la misma fecha y hora exacta");
Comprobar(Marca(archivo134) == marca134 && mediciones134.ObtenerMediciones().Count == 1 &&
          Instantanea20(NuevoMedicionController(carpeta134)).SequenceEqual(Instantanea20(mediciones134)),
    "Los rechazos y los duplicados no escriben, no agregan mediciones ni modifican la existente");
MedicionFisica nacimiento134 = mediciones134.RegistrarMedicion(1, datos134 with { FechaMedicion = Fecha(1995, 1, 1) });
Comprobar(nacimiento134.Id == 2, "Se admite una medición del día de nacimiento y los rechazos no consumieron identificadores");
MedicionFisica mismoDia134 = mediciones134.RegistrarMedicion(1, datos134 with { FechaMedicion = dia20.AddHours(9).AddMinutes(30) });
MedicionFisica identica134 = mediciones134.RegistrarMedicion(1, datos134 with { FechaMedicion = dia20.AddHours(9).AddTicks(1) });
Comprobar(mismoDia134.Id == 3 && identica134.Id == 4 && mediciones134.ObtenerMediciones(1, dia20, dia20).Count == 3 &&
          identica134.PesoKg == primera134.PesoKg && identica134.EstaturaCm == primera134.EstaturaCm && identica134.CinturaCm == primera134.CinturaCm,
    "Se admiten varias mediciones del mismo día, también con valores idénticos en instantes diferentes");
MedicionFisica otroUsuario134 = mediciones134.RegistrarMedicion(2, datos134);
Comprobar(otroUsuario134.Id == 5 && otroUsuario134.FechaMedicion == primera134.FechaMedicion,
    "Usuarios diferentes pueden tener mediciones en el mismo instante");
DateTime reciente134 = DateTime.Now.AddMinutes(-1);
MedicionFisica completa134 = mediciones134.RegistrarMedicion(2, new DatosMedicion(reciente134, 80m, 180m, 85m, 100m, 95m, 32m, 55m, 18m));
Comprobar(completa134.Id == 6 && completa134.FechaMedicion == reciente134 && completa134.MusloCm == 55m && completa134.PorcentajeGrasa == 18m,
    "Se registra una medición reciente con todas las medidas opcionales");

Console.WriteLine("135. Historial de mediciones");
string carpeta135 = Path.Combine(carpeta20, "historial");
var historial135 = SembrarMediciones20(carpeta135, Historial20());
string estado135 = EstadoMediciones20(carpeta135);
Comprobar(SonMediciones(historial135.ObtenerMediciones(1), 6, 5, 2, 1, 3),
    "El historial de un usuario va de la fecha de medición más reciente a la más antigua");
Comprobar(historial135.ObtenerMedicion(1, 3).FechaRegistro > historial135.ObtenerMedicion(1, 6).FechaRegistro,
    "Se ordena por fecha de medición y no por fecha de registro: la medición 3 se registró al final, pero se midió primero");
Comprobar(SonMediciones(historial135.ObtenerMediciones(), 6, 5, 4, 2, 1, 3, 7),
    "El historial general incluye a todos los usuarios y, con la misma fecha y hora, desempata por ID descendente");
Comprobar(SonMediciones(historial135.ObtenerMediciones(2), 4) && SonMediciones(historial135.ObtenerMediciones(3), 7),
    "Cada usuario ve solo sus mediciones, también un usuario que ya no está registrado");
Comprobar(historial135.ObtenerMediciones(9).Count == 0, "Un usuario sin mediciones obtiene una lista vacía");
Comprobar(SonMediciones(historial135.ObtenerMediciones(desde: dia20, hasta: dia20), 5, 4, 2, 1, 3),
    "Un único día incluye las 00:00 y el último instante, y se filtra por la fecha de medición");
Comprobar(historial135.ObtenerMediciones(desde: dia20.AddDays(3), hasta: dia20.AddDays(3)).Count == 0,
    "La fecha de registro no se utiliza para filtrar");
Comprobar(SonMediciones(historial135.ObtenerMediciones(desde: dia20.AddDays(1)), 6) &&
          SonMediciones(historial135.ObtenerMediciones(hasta: dia20), 5, 4, 2, 1, 3, 7),
    "Los límites son independientes e incluyen su día completo");
Comprobar(SonMediciones(historial135.ObtenerMediciones(1, dia20.AddHours(20), dia20.AddHours(1)), 5, 2, 1, 3),
    "Se ignora la hora de los parámetros y se combinan el usuario y las fechas");
Comprobar(historial135.ObtenerMediciones(desde: DateTime.MinValue, hasta: DateTime.MaxValue).Count == 7 &&
          historial135.ObtenerMediciones(desde: DateTime.MaxValue).Count == 0 && historial135.ObtenerMediciones(hasta: DateTime.MinValue).Count == 0,
    "Las fechas extremas no producen desbordamientos");
DebeFallar(() => historial135.ObtenerMediciones(desde: dia20.AddDays(1), hasta: dia20),
    "La fecha inicial no puede ser posterior a la fecha final", "Rango invertido");
DebeFallar(() => historial135.ObtenerMediciones(0, dia20.AddDays(1), dia20), "El usuario seleccionado no es válido",
    "Con usuario y rango inválidos, primero se valida el usuario");
DebeFallar(() => historial135.ObtenerMediciones(-1), "El usuario seleccionado no es válido", "Historial de un usuario negativo");
Comprobar(historial135.ObtenerUltimaMedicion(1)?.Id == 6 && historial135.ObtenerUltimaMedicion(2)?.Id == 4 &&
          historial135.ObtenerUltimaMedicion(3)?.Id == 7 && historial135.ObtenerUltimaMedicion(9) == null,
    "ObtenerUltimaMedicion usa el orden del historial y devuelve null si el usuario no tiene mediciones");
DebeFallar(() => historial135.ObtenerUltimaMedicion(0), "El usuario seleccionado no es válido", "Última medición de un usuario cero");
List<MedicionFisica> modificable135 = historial135.ObtenerMediciones(1);
modificable135.Clear();
Comprobar(historial135.ObtenerMediciones(1).Count == 5 && historial135.ObtenerMediciones().Count == 7,
    "Modificar la colección devuelta no afecta al estado interno");

Console.WriteLine("136. Consulta individual y propiedad de la medición");
MedicionFisica original136 = Historial20()[0];
MedicionFisica consultada136 = historial135.ObtenerMedicion(1, 1);
Comprobar(consultada136.FechaMedicion == original136.FechaMedicion && consultada136.FechaRegistro == original136.FechaRegistro &&
          consultada136.PesoKg == original136.PesoKg && consultada136.EstaturaCm == original136.EstaturaCm &&
          consultada136.CinturaCm == original136.CinturaCm && consultada136.PechoCm == null && consultada136.PorcentajeGrasa == original136.PorcentajeGrasa,
    "La consulta individual devuelve todos los datos de la medición");
Comprobar(historial135.ObtenerMedicion(2, 4).IdUsuario == 2 && historial135.ObtenerMedicion(3, 7).Id == 7,
    "Cada usuario consulta sus propias mediciones, también un usuario que ya no está registrado");
foreach ((int usuario, int idMedicion136, string esperado, string caso) in new[] {
    (1, 4, "La medición seleccionada no existe.", "de otro usuario"),
    (1, 99, "La medición seleccionada no existe.", "inexistente"),
    (1, 0, "La medición seleccionada no es válida.", "con ID cero"),
    (0, 1, "El usuario seleccionado no es válido.", "con usuario cero") })
    Comprobar(MensajeDeError17(() => historial135.ObtenerMedicion(usuario, idMedicion136)) == esperado,
        $"Consulta de una medición {caso} -> \"{esperado}\"");

Console.WriteLine("137. Mensajes informativos");
Comprobar(historial135.HayMediciones() && historial135.HayMediciones(3) && !historial135.HayMediciones(9) &&
          !NuevoMedicionController(Path.Combine(carpeta20, "vacia")).HayMediciones(),
    "HayMediciones distingue un historial vacío de una búsqueda sin coincidencias");
Comprobar(historial135.HayMediciones(2) && historial135.ObtenerMediciones(2, dia20.AddDays(1), dia20.AddDays(1)).Count == 0,
    "Historial con mediciones pero sin coincidencias: corresponde MensajeSinCoincidencias");
DebeFallar(() => historial135.HayMediciones(0), "El usuario seleccionado no es válido", "HayMediciones con usuario cero");
Comprobar(MedicionController.MensajeSinMediciones == "No hay mediciones físicas registradas." &&
          MedicionController.MensajeSinCoincidencias == "No hay mediciones físicas que coincidan con los filtros seleccionados.",
    "Los mensajes de historial vacío y búsqueda sin coincidencias son distintos");

Console.WriteLine("138. Persistencia, registros inválidos e inconsistencias");
string carpeta138 = Path.Combine(carpeta20, "reinicio");
var antes138 = SembrarMediciones20(carpeta138, Medicion20(1, 2, dia20.AddHours(8)));
antes138.RegistrarMedicion(1, new DatosMedicion(dia20.AddHours(9), 65.25m, 160m, PorcentajeGrasa: 25m));
var despues138 = NuevoMedicionController(carpeta138);
Comprobar(despues138.ObtenerMediciones().Count == 2 && Instantanea20(despues138).SequenceEqual(Instantanea20(antes138)),
    "Después de reiniciar se conservan todas las mediciones con sus dos fechas y sus medidas");
DebeFallar(() => despues138.RegistrarMedicion(1, new DatosMedicion(dia20.AddHours(9), 70m, 170m)), "Ya existe una medición",
    "Un duplicado sigue detectándose después de reiniciar");
Comprobar(despues138.RegistrarMedicion(1, new DatosMedicion(dia20.AddHours(10), 70m, 170m)).Id == 3,
    "El siguiente identificador continúa después de reiniciar");
string carpetaInvalidos138 = Path.Combine(carpeta20, "invalidos");
string rutaJson138 = Path.Combine(carpetaInvalidos138, "mediciones_fisicas.json");
MedicionFisica valida138 = Medicion20(1, 1, dia20.AddHours(9));
SembrarMediciones20(carpetaInvalidos138, valida138);
string jsonValido138 = File.ReadAllText(rutaJson138);
foreach ((Func<string, string> alterar, string caso) in new (Func<string, string>, string)[] {
    (j => j.Replace("\"Id\": 1", "\"Id\": 0"), "un ID cero"),
    (j => j.Replace("\"IdUsuario\": 1", "\"IdUsuario\": 0"), "un usuario cero"),
    (j => ReemplazarRegex(j, "\"FechaMedicion\": \"[^\"]+\"",
        "\"FechaMedicion\": \"0001-01-01T00:00:00\""), "una fecha de medición vacía"),
    (j => ReemplazarRegex(j, "\"FechaMedicion\": \"[^\"]+\"",
        $"\"FechaMedicion\": \"{valida138.FechaRegistro.AddMinutes(1):s}\""), "una medición posterior a su registro"),
    (j => j.Replace("\"PesoKg\": 70.5", "\"PesoKg\": 0"), "un peso cero"),
    (j => j.Replace("\"PesoKg\": 70.5", "\"PesoKg\": 70.555"), "un peso con tres decimales"),
    (j => j.Replace("\"CinturaCm\": 80", "\"CinturaCm\": 0"), "una cintura cero"),
    (j => j.Replace("\"PorcentajeGrasa\": 20.5", "\"PorcentajeGrasa\": 100"), "un porcentaje de grasa de 100") })
{
    string alterado138 = alterar(jsonValido138);
    File.WriteAllText(rutaJson138, alterado138);
    var repo138 = new MedicionRepository(carpetaInvalidos138);
    List<MedicionFisica> recuperadas138 = repo138.CargarMediciones();
    Comprobar(alterado138 != jsonValido138 && repo138.DatosRecuperadosDelRespaldo && recuperadas138.Count == 1 &&
              recuperadas138[0].PesoKg == 70.5m && recuperadas138[0].FechaMedicion == valida138.FechaMedicion,
        $"Un registro con {caso} se rechaza al cargar y se recupera el respaldo");
}
void Inconsistente138(string caso, string fragmento, params MedicionFisica[] lista)
{
    string ruta = Path.Combine(carpeta20, "inconsistente-" + caso);
    new MedicionRepository(ruta).GuardarMediciones(lista.ToList());
    DebeFallarOperacion(() => NuevoMedicionController(ruta), fragmento, $"Mediciones con {caso}");
}
Inconsistente138("ids-repetidos", "identificadores repetidos", Medicion20(1, 1, dia20.AddHours(8)), Medicion20(1, 2, dia20.AddHours(9)));
Inconsistente138("mismo-instante", "mediciones repetidas del usuario 2",
    Medicion20(1, 2, dia20.AddHours(8)), Medicion20(2, 2, dia20.AddHours(8), peso: 71m));
Comprobar(NuevoMedicionController(carpeta135).ObtenerMediciones().Count == 7,
    "Se aceptan mediciones de usuarios diferentes en el mismo instante y varias de un usuario en el mismo día");
List<MedicionFisica> inconsistentes138 = new() { valida138, Medicion20(2, 1, valida138.FechaMedicion, peso: 71m) };
string carpetaSinRecuperar138 = Path.Combine(carpeta20, "sin-recuperacion");
new MedicionRepository(carpetaSinRecuperar138).GuardarMediciones(new List<MedicionFisica> { valida138 });
new MedicionRepository(carpetaSinRecuperar138).GuardarMediciones(inconsistentes138);
DebeFallarOperacion(() => NuevoMedicionController(carpetaSinRecuperar138), "mediciones repetidas",
    "Una inconsistencia entre registros no provoca la recuperación automática del respaldo válido");
string carpetaRespaldo138 = Path.Combine(carpeta20, "respaldo-inconsistente");
new MedicionRepository(carpetaRespaldo138).GuardarMediciones(inconsistentes138);
new MedicionRepository(carpetaRespaldo138).GuardarMediciones(inconsistentes138);
File.WriteAllText(Path.Combine(carpetaRespaldo138, "mediciones_fisicas.json"), "[ dañado");
DebeFallarOperacion(() => NuevoMedicionController(carpetaRespaldo138), "mediciones repetidas",
    "La consistencia también se verifica en las mediciones recuperadas del respaldo");

Console.WriteLine("139. Fallos de almacenamiento, respaldos y ausencia de escrituras");
string carpeta139 = Path.Combine(carpeta20, "fallos");
string rutaJson139 = Path.Combine(carpeta139, "mediciones_fisicas.json");
var mediciones139 = SembrarMediciones20(carpeta139, Medicion20(1, 2, dia20.AddHours(8)));
string estado139 = EstadoMediciones20(carpeta139);
DatosMedicion datos139 = new DatosMedicion(dia20.AddHours(9), 70m, 170m);
bool fallo139 = false;
ConArchivoBloqueado16(rutaJson139, () => fallo139 = FallaAlmacenamiento18(() => mediciones139.RegistrarMedicion(1, datos139)));
Comprobar(fallo139 && !mediciones139.HayMediciones(1) && mediciones139.ObtenerMediciones().Count == 1 && EstadoMediciones20(carpeta139) == estado139,
    "Si falla el guardado, la medición no queda en memoria, el archivo no cambia y no quedan temporales");
Comprobar(mediciones139.RegistrarMedicion(1, datos139).Id == 2 && NuevoMedicionController(carpeta139).ObtenerMediciones(1).Count == 1,
    "El reintento con la misma fecha de medición se registra una sola vez con el identificador que no se consumió");
DebeFallar(() => mediciones139.RegistrarMedicion(1, datos139), "Ya existe una medición", "Repetir una operación ya registrada se rechaza como duplicado");
string carpetaRespaldo139 = Path.Combine(carpeta20, "respaldo");
SembrarMediciones20(carpetaRespaldo139, Historial20());
File.WriteAllText(Path.Combine(carpetaRespaldo139, "mediciones_fisicas.json"), "[ dañado");
string estadoRespaldo139 = EstadoMediciones20(carpetaRespaldo139);
var respaldo139 = NuevoMedicionController(carpetaRespaldo139);
Comprobar(respaldo139.DatosRecuperadosDelRespaldo && SonMediciones(respaldo139.ObtenerMediciones(1, dia20, dia20), 5, 2, 1, 3) &&
          respaldo139.ObtenerMedicion(2, 4).Id == 4 && respaldo139.ObtenerUltimaMedicion(1)?.Id == 6 && respaldo139.HayMediciones(3),
    "Con datos válidos del respaldo funcionan el historial, los filtros y las consultas individuales");
DebeFallarOperacion(() => respaldo139.RegistrarMedicion(1, datos139), "copia de respaldo", "Con datos del respaldo el registro está bloqueado");
Comprobar(respaldo139.ObtenerMediciones().Count == 7 && EstadoMediciones20(carpetaRespaldo139) == estadoRespaldo139,
    "El registro bloqueado no cambia la memoria, el archivo principal ni el respaldo");
Comprobar(!historial135.DatosRecuperadosDelRespaldo, "Sin respaldos, el indicador es false");
Comprobar(EstadoMediciones20(carpeta135) == estado135 && Archivos17(carpeta135) == "mediciones_fisicas.json|mediciones_fisicas.json.bak",
    "Las consultas de las secciones 135 a 138 no modificaron archivos, respaldos ni fechas, ni crearon notificaciones u otros archivos");
Comprobar(historial135.RegistrarMedicion(1, datos139).Id == 8, "Las consultas no alteran el contador de identificadores");

Console.WriteLine("140. Notificaciones de mediciones");
string carpeta140 = Path.Combine(carpeta20, "notificaciones");
string rutaNotificaciones140 = Path.Combine(carpeta140, "notificaciones.json");
var entorno140 = Entorno20(carpeta140);
Comprobar(LanzaNulo18(() => new NotificadorMediciones(null!, entorno140.Mediciones)) &&
          LanzaNulo18(() => new NotificadorMediciones(entorno140.Notificaciones, null!)),
    "El notificador rechaza dependencias nulas");
DatosMedicion datos140 = new DatosMedicion(dia20.AddHours(9), 82.5m, 181.25m, 90.75m, 104m, 99.5m, 35.25m, 58m, 23.45m);
ResultadoMedicion resultado140 = entorno140.Notificador.RegistrarMedicion(1, datos140);
List<Notificacion> notificaciones140 = entorno140.Notificaciones.ObtenerNotificacionesUsuario(1);
Comprobar(!resultado140.NotificacionPendiente && resultado140.Medicion.Id == 1 && notificaciones140.Count == 1 &&
          notificaciones140[0].Tipo == TipoNotificacion.MedicionRegistrada && notificaciones140[0].IdOrigen == resultado140.Medicion.Id &&
          notificaciones140[0].Fecha == resultado140.Medicion.FechaRegistro && notificaciones140[0].FechaLectura == null,
    "Tras guardar la medición se genera una notificación no leída, con su ID como origen y su fecha de registro");
string mensaje140 = $"Se registró una nueva medición física con fecha del {Fecha15(dia20)}. Puedes consultarla en tu historial de mediciones.";
Comprobar(notificaciones140.Count == 1 && notificaciones140[0].Titulo == "Nueva medición física" && notificaciones140[0].Mensaje == mensaje140,
    "La notificación tiene el título y el mensaje neutral aprobados");
Comprobar(notificaciones140.Count == 1 && !notificaciones140[0].Mensaje.Replace(Fecha15(dia20), "").Any(char.IsDigit) &&
          !new[] { "peso", "estatura", "grasa", "IMC", "kg", "cm", "%" }.Any(t =>
              (notificaciones140[0].Titulo + notificaciones140[0].Mensaje).Contains(t, StringComparison.OrdinalIgnoreCase)),
    "La notificación no incluye el peso, la estatura, la grasa corporal, el IMC ni otras medidas");
string marca140 = Marca(rutaNotificaciones140);
DebeFallar(() => entorno140.Notificador.RegistrarMedicion(1, datos140 with { PesoKg = 0m }), "El peso debe ser mayor que 0",
    "Medición inválida mediante el notificador");
DebeFallar(() => entorno140.Notificador.RegistrarMedicion(1, datos140), "Ya existe una medición", "Medición duplicada mediante el notificador");
DebeFallar(() => entorno140.Notificador.RegistrarMedicion(99, datos140), "El usuario seleccionado no existe",
    "Medición de un usuario inexistente mediante el notificador");
Comprobar(LanzaNulo18(() => entorno140.Notificador.RegistrarMedicion(1, null!)) && Marca(rutaNotificaciones140) == marca140 &&
          entorno140.Mediciones.ObtenerMediciones().Count == 1 && entorno140.Notificaciones.ObtenerNotificacionesUsuario(1).Count == 1,
    "Si el registro de la medición falla, no se genera ninguna notificación ni se escribe ningún archivo");
ResultadoMedicion? pendiente140 = null;
ConArchivoBloqueado16(rutaNotificaciones140, () =>
    pendiente140 = entorno140.Notificador.RegistrarMedicion(1, datos140 with { FechaMedicion = dia20.AddHours(10) }));
Comprobar(pendiente140 != null && pendiente140.NotificacionPendiente && pendiente140.Medicion.Id == 2 &&
          NuevoMedicionController(carpeta140).ObtenerMedicion(1, 2).FechaMedicion == dia20.AddHours(10) &&
          entorno140.Notificaciones.ObtenerNotificacionesUsuario(1).Count == 1 && Marca(rutaNotificaciones140) == marca140,
    "Si falla el almacenamiento de la notificación, la medición se conserva y la notificación queda pendiente");
Comprobar(NotificadorMediciones.AvisoNotificacionPendiente ==
          "La medición física se registró correctamente, pero no se pudo generar la notificación. Se generará más adelante.",
    "El aviso de notificación pendiente indica que la medición sí se registró");
ResultadoMedicion? otroUsuario140 = null;
ConArchivoBloqueado16(rutaNotificaciones140, () => otroUsuario140 = entorno140.Notificador.RegistrarMedicion(2, datos140));
Notificacion leida140 = entorno140.Notificaciones.MarcarComoLeida(1, notificaciones140[0].Id);
List<Notificacion> sincronizadas140 = entorno140.Notificador.SincronizarNotificaciones(1);
Comprobar(sincronizadas140.Count == 1 && sincronizadas140[0].IdOrigen == 2 && sincronizadas140[0].Fecha == pendiente140!.Medicion.FechaRegistro &&
          sincronizadas140[0].Mensaje == mensaje140 && sincronizadas140[0].Tipo == TipoNotificacion.MedicionRegistrada,
    "La sincronización recupera la notificación pendiente con la fecha de registro de la medición");
Comprobar(entorno140.Notificaciones.ObtenerNotificacionesUsuario(1).Count == 2 &&
          entorno140.Notificaciones.ObtenerNotificacion(1, leida140.Id).FechaLectura == leida140.FechaLectura && leida140.FechaLectura != null,
    "La sincronización no duplica la notificación existente ni cambia su estado de lectura");
Comprobar(otroUsuario140 != null && otroUsuario140.NotificacionPendiente && entorno140.Notificaciones.ObtenerNotificacionesUsuario(2).Count == 0,
    "La sincronización de un usuario no genera las notificaciones pendientes de otro usuario");
string marcaSincronizada140 = Marca(rutaNotificaciones140);
Comprobar(entorno140.Notificador.SincronizarNotificaciones(1).Count == 0 && Marca(rutaNotificaciones140) == marcaSincronizada140,
    "Una segunda sincronización es idempotente y no escribe");
Comprobar(entorno140.Notificador.SincronizarNotificaciones(2).Count == 1 &&
          entorno140.Notificaciones.ObtenerNotificacionesUsuario(2).Select(n => n.IdOrigen).SequenceEqual(new[] { otroUsuario140!.Medicion.Id }),
    "La notificación pendiente del otro usuario se recupera al sincronizarlo");
var reiniciado140 = Entorno20(carpeta140);
Comprobar(reiniciado140.Notificador.SincronizarNotificaciones(1).Count == 0 && reiniciado140.Notificaciones.ObtenerNotificacionesUsuario(1).Count == 2 &&
          reiniciado140.Mediciones.ObtenerMediciones().Count == 3,
    "Después de reiniciar no se duplican notificaciones y ninguna medición se registró dos veces");
DebeFallar(() => entorno140.Notificador.SincronizarNotificaciones(0), "El usuario seleccionado no es válido", "Sincronización con usuario cero");
string carpetaNotificacionesRespaldo140 = Path.Combine(carpeta20, "notificaciones-respaldo");
var previo140 = Entorno20(carpetaNotificacionesRespaldo140);
previo140.Notificador.RegistrarMedicion(1, datos140);
previo140.Notificador.RegistrarMedicion(1, datos140 with { FechaMedicion = dia20.AddHours(10) });
string rutaNotificacionesRespaldo140 = Path.Combine(carpetaNotificacionesRespaldo140, "notificaciones.json");
File.WriteAllText(rutaNotificacionesRespaldo140, "[ dañado");
string estadoNotificaciones140 = Marca(rutaNotificacionesRespaldo140) + Marca(rutaNotificacionesRespaldo140 + ".bak");
var notificacionesRespaldo140 = Entorno20(carpetaNotificacionesRespaldo140);
ResultadoMedicion bloqueada140 = notificacionesRespaldo140.Notificador.RegistrarMedicion(1, datos140 with { FechaMedicion = dia20.AddHours(11) });
Comprobar(notificacionesRespaldo140.Notificaciones.DatosRecuperadosDelRespaldo && bloqueada140.NotificacionPendiente &&
          NuevoMedicionController(carpetaNotificacionesRespaldo140).ObtenerMediciones().Count == 3,
    "Con notificaciones del respaldo, la medición se guarda y su notificación queda pendiente");
DebeFallarOperacion(() => notificacionesRespaldo140.Notificador.SincronizarNotificaciones(1), "copia de respaldo",
    "Con notificaciones del respaldo, la sincronización respeta el bloqueo existente");
Comprobar(Marca(rutaNotificacionesRespaldo140) + Marca(rutaNotificacionesRespaldo140 + ".bak") == estadoNotificaciones140 &&
          notificacionesRespaldo140.Notificaciones.ObtenerNotificacionesUsuario(1).Count == 1,
    "El bloqueo no repara, sustituye ni elimina las notificaciones ni su respaldo");
string carpetaMedicionesRespaldo140 = Path.Combine(carpeta20, "mediciones-respaldo");
SembrarMediciones20(carpetaMedicionesRespaldo140, Historial20());
File.WriteAllText(Path.Combine(carpetaMedicionesRespaldo140, "mediciones_fisicas.json"), "[ dañado");
string estadoMediciones140 = EstadoMediciones20(carpetaMedicionesRespaldo140);
var medicionesRespaldo140 = Entorno20(carpetaMedicionesRespaldo140);
DebeFallarOperacion(() => medicionesRespaldo140.Notificador.SincronizarNotificaciones(1), "se recuperaron desde una copia de respaldo",
    "Con mediciones del respaldo, la sincronización no genera notificaciones");
DebeFallarOperacion(() => medicionesRespaldo140.Notificador.RegistrarMedicion(1, datos140), "copia de respaldo",
    "Con mediciones del respaldo, el registro mediante el notificador está bloqueado");
Comprobar(medicionesRespaldo140.Mediciones.DatosRecuperadosDelRespaldo && medicionesRespaldo140.Mediciones.ObtenerMediciones(1).Count == 5 &&
          medicionesRespaldo140.Notificaciones.ObtenerNotificacionesUsuario(1).Count == 0 &&
          EstadoMediciones20(carpetaMedicionesRespaldo140) == estadoMediciones140,
    "Las consultas siguen disponibles y no se crean notificaciones ni se modifican las mediciones o su respaldo");
string carpetaInesperado140 = Path.Combine(carpeta20, "inesperado");
string rutaInesperado140 = Path.Combine(carpetaInesperado140, "notificaciones.json");
new NotificacionRepository(carpetaInesperado140).GuardarNotificaciones(new List<Notificacion> { NotificacionModelo(int.MaxValue, 2, origen: 50) });
string jsonInesperado140 = File.ReadAllText(rutaInesperado140);
var inesperado140 = Entorno20(carpetaInesperado140);
try
{
    inesperado140.Notificador.RegistrarMedicion(1, datos140);
    Comprobar(false, "Se esperaba un error inesperado al notificar la medición");
}
catch (InvalidOperationException ex)
{
    Comprobar(ex.Message.Contains("se registró correctamente (medición 1)") && ex.InnerException is ArgumentOutOfRangeException,
        $"Un error inesperado no se oculta: indica que la medición ya se registró y conserva la excepción original -> \"{ex.Message}\"");
}
Comprobar(NuevoMedicionController(carpetaInesperado140).ObtenerMediciones().Count == 1 && File.ReadAllText(rutaInesperado140) == jsonInesperado140,
    "Tras el error inesperado, la medición sigue guardada y las notificaciones no cambian");

Console.WriteLine("141. Compatibilidad de los tipos de notificación");
string carpeta141 = Path.Combine(carpeta20, "compatibilidad");
string rutaNotificaciones141 = Path.Combine(carpeta141, "notificaciones.json");
new NotificacionRepository(carpeta141).GuardarNotificaciones(new List<Notificacion> {
    NotificacionModelo(1, 1, TipoNotificacion.RutinaAsignada), NotificacionModelo(2, 1, TipoNotificacion.MetaCumplida),
    NotificacionModelo(3, 1, TipoNotificacion.InsigniaLogro) });
string jsonAnterior141 = File.ReadAllText(rutaNotificaciones141);
var entorno141 = Entorno20(carpeta141);
Comprobar(!jsonAnterior141.Contains("MedicionRegistrada") && !entorno141.Notificaciones.DatosRecuperadosDelRespaldo &&
          entorno141.Notificaciones.ObtenerNotificacionesUsuario(1).Count == 3,
    "Un notificaciones.json con los tres tipos anteriores se carga sin cambios");
ResultadoMedicion resultado141 = entorno141.Notificador.RegistrarMedicion(1, new DatosMedicion(dia20.AddHours(9), 70m, 170m));
List<Notificacion> todas141 = NuevoNotificacionController(carpeta141).ObtenerNotificacionesUsuario(1);
Comprobar(!resultado141.NotificacionPendiente && todas141.Count == 4 && todas141.All(n => n.IdOrigen == 1) &&
          todas141.Select(n => n.Tipo).OrderBy(t => t).SequenceEqual(Enum.GetValues<TipoNotificacion>().Where(t => !NotificacionController.EsFinanciera(t))),
    "La notificación de medición convive con los tres tipos anteriores, aunque compartan el ID de origen");
string json141 = File.ReadAllText(rutaNotificaciones141);
Comprobar(json141.Contains("\"Tipo\": \"MedicionRegistrada\"") && json141.Contains("\"Tipo\": \"InsigniaLogro\""),
    "El tipo nuevo se guarda por nombre, igual que los anteriores");
Comprobar(NotificacionController.NombreTipo(TipoNotificacion.MedicionRegistrada) == "Medición física" &&
          NotificacionController.NombreTipo(TipoNotificacion.RutinaAsignada) == "Rutina asignada" &&
          NotificacionController.NombreTipo(TipoNotificacion.MetaCumplida) == "Meta cumplida" &&
          NotificacionController.NombreTipo(TipoNotificacion.InsigniaLogro) == "Insignia por logro",
    "NombreTipo muestra el tipo nuevo y conserva los nombres de los tipos anteriores");
Comprobar(entorno141.Notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.MedicionRegistrada).Count == 1 &&
          entorno141.Notificaciones.ObtenerNotificacionesUsuario(1, TipoNotificacion.RutinaAsignada).Count == 1,
    "El historial de notificaciones filtra por el tipo nuevo y por los anteriores");
Comprobar(!File.Exists(Path.Combine(rutaReal, "mediciones_fisicas.json")),
    "Las pruebas no crean mediciones_fisicas.json en la carpeta real");

// ===================== PBI 1.7.4 =====================
// Las asignaciones se siembran con fechas pasadas, porque AsignarRutina no las acepta, y los registros con fechas de
// registro controladas también se siembran, porque el registro siempre usa la hora actual.
string carpeta21 = Path.Combine(carpeta, "pbi-1-7-4");
DateTime dia21 = hoy.AddDays(-30);
DateTime creacion21 = dia21.AddDays(-90);
// El usuario 3 nació durante su asignación; el usuario 4 no está registrado.
Usuario reciente21 = new(3, "Bebé Prueba", "bebep", dia21.AddDays(5), 4m, 0.55m, "bebe@correo.com");
Usuario? Usuario21(int id) => id == 3 ? reciente21 : usuariosPrueba.GetValueOrDefault(id);
static EjercicioRutina Ejercicio21(int id, string nombre, DiaSemana dia, int orden, int series = 3, int repeticiones = 10, decimal? peso = null) =>
    new(id, nombre, "Descripción", dia, orden, series, repeticiones, 60, peso, null);
Rutina Rutina21(int id, string nombre, EstadoRutina estado, params EjercicioRutina[] ejercicios) =>
    new(id, nombre, ObjetivoRutina.AcondicionamientoGeneral, NivelDificultad.Principiante, "Descripción", 60,
        ejercicios.Select(e => e.Dia).Distinct().ToList(), ejercicios, 1, creacion21, estado, null, 0,
        estado == EstadoRutina.Eliminada ? (DateTime?)dia21.AddDays(-25) : null);
// Las rutinas 1 y 2 repiten identificadores locales y el nombre "Press de banca"; la 3 está eliminada.
List<Rutina> Rutinas21() => new()
{
    Rutina21(1, "Fuerza A", EstadoRutina.Activa, Ejercicio21(1, "Sentadilla", DiaSemana.Lunes, 1, 4, 10, 40m),
        Ejercicio21(2, "Press de banca", DiaSemana.Lunes, 2, 3, 12), Ejercicio21(3, "Peso muerto", DiaSemana.Jueves, 1, 3, 8, 60m)),
    Rutina21(2, "Fuerza B", EstadoRutina.Activa, Ejercicio21(1, "Press de banca", DiaSemana.Martes, 1),
        Ejercicio21(2, "Remo", DiaSemana.Martes, 2)),
    Rutina21(3, "Retirada", EstadoRutina.Eliminada, Ejercicio21(1, "Plancha", DiaSemana.Viernes, 1))
};
// 1: activa; 2: finalizada; 3: de otro usuario; 4: programada; 5: de la rutina eliminada; 6: de una rutina inexistente;
// 7: del usuario 3, iniciada antes de su nacimiento.
List<AsignacionRutina> Asignaciones21() => new()
{
    new(1, 1, 1, 1, dia21, hoy.AddDays(2), 2, null, dia21.AddDays(-1)),
    new(2, 1, 1, 2, dia21.AddDays(-20), dia21.AddDays(-5), 1, null, dia21.AddDays(-21)),
    new(3, 2, 1, 1, dia21, hoy.AddDays(2), 2, null, dia21.AddDays(-1)),
    new(4, 1, 1, 1, hoy.AddDays(3), hoy.AddDays(20), 2, null, dia21),
    new(5, 1, 1, 3, dia21.AddDays(-40), dia21.AddDays(-30), 1, null, dia21.AddDays(-41)),
    new(6, 1, 1, 9, dia21, hoy, 1, null, dia21.AddDays(-1)),
    new(7, 3, 1, 1, dia21, hoy, 2, null, dia21.AddDays(-1))
};
// Cada archivo se guarda dos veces para que también exista su respaldo.
void Sembrar21(string ruta)
{
    for (int i = 0; i < 2; i++)
    {
        new EntrenadorRepository(ruta).GuardarEntrenadores(Entrenadores19());
        new RutinaRepository(ruta).GuardarRutinas(Rutinas21());
        new AsignacionRutinaRepository(ruta).GuardarAsignaciones(Asignaciones21());
    }
}
static void SembrarRegistros21(string ruta, params RegistroPesoEntrenamiento[] lista)
{
    new RegistroPesoEntrenamientoRepository(ruta).GuardarRegistros(lista.ToList());
    new RegistroPesoEntrenamientoRepository(ruta).GuardarRegistros(lista.ToList());
}
(RegistroPesoEntrenamientoController Pesos, RutinaController Rutinas, AsignacionRutinaController Asignaciones) Entorno21(string ruta)
{
    var entrenadores = new EntrenadorController(new EntrenadorRepository(ruta), usuariosFicticios);
    var rutinas = new RutinaController(new RutinaRepository(ruta), entrenadores);
    var asignaciones = new AsignacionRutinaController(new AsignacionRutinaRepository(ruta), Usuario21, entrenadores, rutinas);
    rutinas.ConfigurarAsignaciones(asignaciones);
    return (new RegistroPesoEntrenamientoController(new RegistroPesoEntrenamientoRepository(ruta), Usuario21, rutinas, asignaciones),
        rutinas, asignaciones);
}
RegistroPesoEntrenamiento Modelo21(int id = 1, int usuario = 1, int asignacion = 1, int rutina = 1, int ejercicio = 1,
    string nombre = "Sentadilla", DateTime? entrenamiento = null, DateTime? registro = null, decimal peso = 40m, int series = 3,
    int repeticiones = 10) =>
    new(id, usuario, asignacion, rutina, ejercicio, nombre, entrenamiento ?? dia21.AddHours(8), registro ?? dia21.AddHours(9),
        peso, series, repeticiones);
static RegistroPesoEntrenamiento Registro21(int id, int usuario, int rutina, int ejercicio, DateTime fecha, DateTime? registro = null,
    decimal peso = 40m, string nombre = "Sentadilla") =>
    new(id, usuario, 1, rutina, ejercicio, nombre, fecha, registro ?? fecha.AddMinutes(30), peso, 3, 10);
DatosPesoEntrenamiento Datos21(int ejercicio = 1, DateTime? fecha = null, decimal peso = 40m, int series = 3, int repeticiones = 10,
    int asignacion = 1) => new(asignacion, ejercicio, fecha ?? dia21.AddDays(1).AddHours(8), peso, series, repeticiones);
static bool SonRegistros(IEnumerable<RegistroPesoEntrenamiento> lista, params int[] ids) => lista.Select(r => r.Id).SequenceEqual(ids);
static string Referencias21(string ruta) => string.Concat(new[] { "entrenadores.json", "rutinas.json", "asignaciones_rutinas.json" }
    .SelectMany(n => new[] { n, n + ".bak" }).Select(n => Marca(Path.Combine(ruta, n))));
static string EstadoPesos21(string ruta) => ArchivosRutinas19(ruta) +
    Marca(Path.Combine(ruta, "pesos_entrenamiento.json")) + Marca(Path.Combine(ruta, "pesos_entrenamiento.json.bak"));
static bool FueraDeRango21(Action accion)
{
    try { accion(); return false; }
    catch (ArgumentOutOfRangeException) { return true; }
}

Console.WriteLine("142. Modelo RegistroPesoEntrenamiento (PBI 1.7.4)");
DateTime entrenamiento142 = dia21.AddDays(1).AddHours(7);
DateTime registro142 = dia21.AddDays(3).AddHours(20);
var completo142 = new RegistroPesoEntrenamiento(5, 2, 3, 4, 6, "Sentadilla", entrenamiento142, registro142, 62.5m, 4, 8);
Comprobar(completo142.Id == 5 && completo142.IdUsuario == 2 && completo142.IdAsignacionRutina == 3 && completo142.IdRutina == 4 &&
          completo142.IdEjercicioRutina == 6 && completo142.NombreEjercicio == "Sentadilla" && completo142.PesoKg == 62.5m &&
          completo142.Series == 4 && completo142.Repeticiones == 8,
    "Un registro conserva sus identificadores, el nombre del ejercicio, el peso, las series y las repeticiones");
Comprobar(completo142.FechaEntrenamiento == entrenamiento142 && completo142.FechaRegistro == registro142 &&
          Modelo21(entrenamiento: entrenamiento142, registro: entrenamiento142).FechaRegistro == entrenamiento142,
    "La fecha del entrenamiento y la de registro se conservan por separado y con su hora, y pueden coincidir");
Comprobar(Modelo21(nombre: "  Sentadilla  ").NombreEjercicio == "Sentadilla",
    "El nombre del ejercicio se guarda sin espacios al inicio ni al final");
Comprobar(FueraDeRango21(() => Modelo21(id: 0)) && FueraDeRango21(() => Modelo21(id: -1)),
    "Un registro con ID cero o negativo lanza ArgumentOutOfRangeException");
foreach ((string dato142, Func<int, RegistroPesoEntrenamiento> crear142, string mensaje142) in
    new (string, Func<int, RegistroPesoEntrenamiento>, string)[] {
    ("el usuario", v => Modelo21(usuario: v), "El registro debe pertenecer a un usuario."),
    ("la asignación", v => Modelo21(asignacion: v), "El registro debe pertenecer a una asignación de rutina."),
    ("la rutina", v => Modelo21(rutina: v), "El registro debe pertenecer a una rutina."),
    ("el ejercicio", v => Modelo21(ejercicio: v), "El registro debe pertenecer a un ejercicio de la rutina.") })
    Comprobar(MensajeDeError17(() => crear142(0)) == mensaje142 && MensajeDeError17(() => crear142(-1)) == mensaje142,
        $"Se rechazan cero y los negativos como identificador de {dato142}");
Comprobar(new string[] { null!, "", "   " }.All(n => MensajeDeError17(() => Modelo21(nombre: n)) == "El nombre del ejercicio es obligatorio."),
    "El nombre del ejercicio es obligatorio");
string nombre142 = new string('a', 100);
Comprobar(Modelo21(nombre: nombre142).NombreEjercicio == nombre142 && Modelo21(nombre: $"  {nombre142}  ").NombreEjercicio == nombre142 &&
          MensajeDeError17(() => Modelo21(nombre: nombre142 + "a")) == "El nombre del ejercicio no puede superar 100 caracteres.",
    "El nombre histórico admite 100 caracteres sin contar los espacios extremos y rechaza 101");
Comprobar(RegistroPesoEntrenamiento.LongitudMaximaNombreEjercicio == RutinaController.LongitudMaximaNombreEjercicio,
    "El límite del nombre histórico coincide con el permitido al crear o modificar rutinas");
Comprobar(Modelo21(peso: 0m).PesoKg == 0m && Modelo21(peso: 0.01m).PesoKg == 0.01m && Modelo21(peso: 1000m).PesoKg == 1000m,
    "El peso admite 0 (sin carga externa adicional), 0.01 y 1000");
Comprobar(new[] { -0.01m, -1m, 1000.01m }.All(v => MensajeDeError17(() => Modelo21(peso: v)) == "El peso debe estar entre 0 y 1000 kg."),
    "El peso rechaza los negativos y 1000.01");
Comprobar(MensajeDeError17(() => Modelo21(peso: 40.125m)) == "El peso admite como máximo 2 decimales." &&
          MensajeDeError17(() => Modelo21(peso: 0.001m)) == "El peso admite como máximo 2 decimales." &&
          Modelo21(peso: 40.25m).PesoKg == 40.25m && Modelo21(peso: 40.500m).PesoKg == 40.5m,
    "El peso admite dos decimales significativos y rechaza más en lugar de redondearlos");
Comprobar(Modelo21(series: 1).Series == 1 && Modelo21(series: 50).Series == 50 &&
          new[] { 0, -1, 51 }.All(v => MensajeDeError17(() => Modelo21(series: v)) == "Las series deben estar entre 1 y 50."),
    "Las series admiten de 1 a 50 y rechazan 0, los negativos y 51");
Comprobar(Modelo21(repeticiones: 1).Repeticiones == 1 && Modelo21(repeticiones: 500).Repeticiones == 500 &&
          new[] { 0, -1, 501 }.All(v => MensajeDeError17(() => Modelo21(repeticiones: v)) == "Las repeticiones deben estar entre 1 y 500."),
    "Las repeticiones admiten de 1 a 500 y rechazan 0, los negativos y 501");
DebeFallar(() => Modelo21(entrenamiento: default(DateTime)), "La fecha del entrenamiento es obligatoria", "Registro con fecha de entrenamiento vacía");
DebeFallar(() => Modelo21(registro: default(DateTime)), "La fecha de registro es obligatoria", "Registro con fecha de registro vacía");
DebeFallar(() => Modelo21(entrenamiento: dia21.AddHours(9), registro: dia21.AddHours(9).AddTicks(-1)),
    "no puede ser posterior a su fecha de registro", "Fecha de entrenamiento posterior a la de registro");
DateTime futuro142 = DateTime.Now.AddYears(1);
Comprobar(Modelo21(entrenamiento: futuro142, registro: futuro142).FechaEntrenamiento == futuro142,
    "El constructor no depende del reloj: acepta fechas futuras para poder validar los datos cargados");
Comprobar(RegistroPesoEntrenamiento.PesoMaximoKg == 1000m && RegistroPesoEntrenamiento.DecimalesMaximos == 2 &&
          RegistroPesoEntrenamiento.SeriesMaximas == 50 && RegistroPesoEntrenamiento.RepeticionesMaximas == 500 &&
          RegistroPesoEntrenamiento.LongitudMaximaNombreEjercicio == 100,
    "Las constantes públicas exponen los límites aprobados para la interfaz");
using (System.Text.Json.JsonDocument json142 = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(completo142)))
    Comprobar(json142.RootElement.EnumerateObject().Select(p => p.Name).SequenceEqual(new[] { "Id", "IdUsuario", "IdAsignacionRutina",
        "IdRutina", "IdEjercicioRutina", "NombreEjercicio", "FechaEntrenamiento", "FechaRegistro", "PesoKg", "Series", "Repeticiones" }),
        "El JSON contiene exactamente las once propiedades aprobadas, sin datos calculados");

Console.WriteLine("143. Registro de pesos y validación del contexto");
string carpeta143 = Path.Combine(carpeta21, "registro");
Sembrar21(carpeta143);
string referencias143 = Referencias21(carpeta143);
var entorno143 = Entorno21(carpeta143);
var pesos143 = entorno143.Pesos;
var repositorio143 = new RegistroPesoEntrenamientoRepository(carpeta143);
Comprobar(LanzaNulo18(() => new RegistroPesoEntrenamientoController(null!, Usuario21, entorno143.Rutinas, entorno143.Asignaciones)) &&
          LanzaNulo18(() => new RegistroPesoEntrenamientoController(repositorio143, null!, entorno143.Rutinas, entorno143.Asignaciones)) &&
          LanzaNulo18(() => new RegistroPesoEntrenamientoController(repositorio143, Usuario21, null!, entorno143.Asignaciones)) &&
          LanzaNulo18(() => new RegistroPesoEntrenamientoController(repositorio143, Usuario21, entorno143.Rutinas, null!)),
    "El constructor rechaza cada una de las cuatro dependencias nulas");
Comprobar(MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(null, Datos21())) == "Debe seleccionar un usuario." &&
          MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(0, Datos21())) == "El usuario seleccionado no es válido." &&
          MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(-1, Datos21())) == "El usuario seleccionado no es válido." &&
          MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(99, Datos21())) == "El usuario seleccionado no existe.",
    "Se rechazan el usuario sin seleccionar, cero, negativo o inexistente");
Comprobar(LanzaNulo18(() => pesos143.RegistrarPesoEntrenamiento(1, null!)), "Los datos nulos lanzan ArgumentNullException");
Comprobar(MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(asignacion: 0))) == "La asignación seleccionada no es válida." &&
          MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(asignacion: -1))) == "La asignación seleccionada no es válida.",
    "Se rechaza la asignación cero o negativa");
string inexistente143 = MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(asignacion: 99)));
Comprobar(inexistente143 == "La asignación seleccionada no existe." &&
          MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(asignacion: 3))) == inexistente143,
    "Una asignación de otro usuario recibe el mismo mensaje que una inexistente");
Comprobar(MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(asignacion: 6))) == "La rutina de la asignación no está disponible.",
    "Se rechaza una asignación cuya rutina no existe");
Comprobar(MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(asignacion: 5, fecha: dia21.AddDays(-35)))) ==
          "La rutina de la asignación fue eliminada y no admite nuevos registros.",
    "Se rechaza un registro tardío de una rutina eliminada, aunque la fecha corresponda a su asignación");
Comprobar(MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(ejercicio: 0))) == "El ejercicio seleccionado no es válido." &&
          MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(ejercicio: 4))) ==
          "El ejercicio seleccionado no pertenece a la rutina asignada.",
    "Se rechazan el ejercicio cero y uno que no pertenece a la rutina");
Comprobar(MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(ejercicio: 3, asignacion: 2, fecha: dia21.AddDays(-10)))) ==
          "El ejercicio seleccionado no pertenece a la rutina asignada.",
    "El ejercicio 3 de la rutina 1 no existe en la rutina 2 de la asignación: los identificadores son locales");
Comprobar(MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(asignacion: 4, fecha: DateTime.Now.AddMinutes(-1))))
          .StartsWith("La fecha del entrenamiento debe estar dentro del período de la asignación"),
    "Una asignación programada no admite registros, porque el entrenamiento no puede ser futuro");
Comprobar(MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(peso: -1m))) == "El peso debe estar entre 0 y 1000 kg." &&
          MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(peso: 40.125m))) == "El peso admite como máximo 2 decimales." &&
          MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(series: 0))) == "Las series deben estar entre 1 y 50." &&
          MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(repeticiones: 501))) == "Las repeticiones deben estar entre 1 y 500.",
    "El registro aplica las reglas del modelo sin duplicarlas");
Comprobar(Archivos17(carpeta143) == "asignaciones_rutinas.json|asignaciones_rutinas.json.bak|entrenadores.json|entrenadores.json.bak|" +
          "rutinas.json|rutinas.json.bak" && !pesos143.HayRegistros(),
    "Los registros rechazados no quedan en memoria ni crean archivos");
DateTime antes143 = DateTime.Now;
RegistroPesoEntrenamiento primero143 = pesos143.RegistrarPesoEntrenamiento(1, Datos21(peso: 55.5m, series: 2, repeticiones: 6));
DateTime despues143 = DateTime.Now;
Comprobar(primero143.Id == 1 && primero143.IdUsuario == 1 && primero143.IdAsignacionRutina == 1 && primero143.IdRutina == 1 &&
          primero143.IdEjercicioRutina == 1 && primero143.NombreEjercicio == "Sentadilla",
    "Los rechazos no consumen identificadores, y la rutina y el nombre del ejercicio se obtienen del sistema");
Comprobar(primero143.FechaEntrenamiento == dia21.AddDays(1).AddHours(8) && primero143.FechaRegistro >= antes143 &&
          primero143.FechaRegistro <= despues143 && primero143.FechaRegistro != primero143.FechaEntrenamiento,
    "La fecha de registro es la hora actual y se conserva separada de la fecha del entrenamiento");
EjercicioRutina prescrito143 = entorno143.Rutinas.ObtenerRutinaPorId(1)!.Ejercicios.First(e => e.Id == 1);
Comprobar(primero143.PesoKg == 55.5m && primero143.Series == 2 && primero143.Repeticiones == 6 &&
          prescrito143.PesoRecomendadoKg == 40m && prescrito143.Series == 4 && prescrito143.Repeticiones == 10,
    "Se guardan los valores realizados, distintos de los prescritos, sin copiarlos ni modificar la rutina");
DateTime noJueves143 = dia21.AddDays(1).DayOfWeek == DayOfWeek.Thursday ? dia21.AddDays(2) : dia21.AddDays(1);
RegistroPesoEntrenamiento pesoMuerto143 = pesos143.RegistrarPesoEntrenamiento(1, Datos21(ejercicio: 3, fecha: noJueves143.AddHours(18)));
Comprobar(pesoMuerto143.NombreEjercicio == "Peso muerto" && pesoMuerto143.FechaEntrenamiento.DayOfWeek != DayOfWeek.Thursday,
    "Un ejercicio prescrito para el jueves puede registrarse otro día de la semana");
RegistroPesoEntrenamiento otraRutina143 = pesos143.RegistrarPesoEntrenamiento(1, Datos21(asignacion: 2, fecha: dia21.AddDays(-10)));
Comprobar(otraRutina143.IdEjercicioRutina == primero143.IdEjercicioRutina && otraRutina143.IdRutina == 2 &&
          otraRutina143.NombreEjercicio == "Press de banca" && primero143.NombreEjercicio == "Sentadilla",
    "El mismo identificador local en rutinas distintas corresponde a ejercicios distintos");
Comprobar(pesos143.RegistrarPesoEntrenamiento(2, Datos21(asignacion: 3)).IdUsuario == 2,
    "Otro usuario registra en su propia asignación de la misma rutina");

Console.WriteLine("144. Fechas del entrenamiento y vigencia de la asignación");
DebeFallar(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(fecha: DateTime.Now.AddMinutes(5))), "no puede ser futura", "Entrenamiento futuro");
DebeFallar(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(fecha: default(DateTime))), "La fecha del entrenamiento es obligatoria",
    "Entrenamiento con fecha vacía");
string periodo144 = $"La fecha del entrenamiento debe estar dentro del período de la asignación ({Fecha15(dia21)} al {Fecha15(hoy.AddDays(2))}).";
Comprobar(pesos143.RegistrarPesoEntrenamiento(1, Datos21(fecha: dia21)).FechaEntrenamiento == dia21 &&
          MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(fecha: dia21.AddTicks(-1)))) == periodo144,
    "El primer día de la asignación se admite desde las 00:00 y el instante anterior se rechaza indicando el período");
DateTime fin144 = dia21.AddDays(-5);
RegistroPesoEntrenamiento tardio144 = pesos143.RegistrarPesoEntrenamiento(1, Datos21(asignacion: 2, fecha: fin144.AddDays(1).AddTicks(-1)));
Comprobar(tardio144.IdAsignacionRutina == 2 && entorno143.Asignaciones.ObtenerAsignacionPorId(2)!.Estado == EstadoAsignacion.Finalizada,
    "Se admite un registro tardío de una asignación finalizada, hasta el último instante de su último día");
Comprobar(MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(1, Datos21(asignacion: 2, fecha: fin144.AddDays(1))))
          .StartsWith("La fecha del entrenamiento debe estar dentro del período de la asignación"),
    "El día siguiente al final de la asignación se rechaza");
Comprobar(MensajeDeError17(() => pesos143.RegistrarPesoEntrenamiento(3, Datos21(asignacion: 7, fecha: dia21.AddDays(5).AddTicks(-1)))) ==
          "La fecha del entrenamiento no puede ser anterior a la fecha de nacimiento del usuario.",
    "Se rechaza un entrenamiento anterior al nacimiento, aunque esté dentro de la asignación");
Comprobar(pesos143.RegistrarPesoEntrenamiento(3, Datos21(asignacion: 7, fecha: dia21.AddDays(5))).IdUsuario == 3,
    "Se admite un entrenamiento el mismo día del nacimiento");
DateTime ahora144 = DateTime.Now;
Comprobar(pesos143.RegistrarPesoEntrenamiento(1, Datos21(fecha: ahora144)).FechaEntrenamiento == ahora144,
    "Se admite un entrenamiento en el instante actual");

Console.WriteLine("145. Grupos de series y registros idénticos");
string carpeta145 = Path.Combine(carpeta21, "granularidad");
Sembrar21(carpeta145);
var pesos145 = Entorno21(carpeta145).Pesos;
DateTime sesion145 = dia21.AddDays(2).AddHours(18);
List<RegistroPesoEntrenamiento> grupos145 = new[] { (40m, 12), (50m, 10), (60m, 8) }
    .Select(g => pesos145.RegistrarPesoEntrenamiento(1, Datos21(fecha: sesion145, peso: g.Item1, series: 1, repeticiones: g.Item2))).ToList();
Comprobar(SonRegistros(grupos145, 1, 2, 3) &&
          grupos145.Select(r => (r.PesoKg, r.Repeticiones)).SequenceEqual(new[] { (40m, 12), (50m, 10), (60m, 8) }) &&
          grupos145.All(r => r.FechaEntrenamiento == sesion145 && r.IdEjercicioRutina == 1 && r.Series == 1),
    "Un ejercicio admite varios grupos de series con cargas y repeticiones distintas en el mismo entrenamiento");
RegistroPesoEntrenamiento igual145 = pesos145.RegistrarPesoEntrenamiento(1, Datos21(fecha: sesion145));
RegistroPesoEntrenamiento repetido145 = pesos145.RegistrarPesoEntrenamiento(1, Datos21(fecha: sesion145));
Comprobar(igual145.Id == 4 && repetido145.Id == 5 && (igual145.FechaEntrenamiento, igual145.PesoKg, igual145.Series, igual145.Repeticiones) ==
          (repetido145.FechaEntrenamiento, repetido145.PesoKg, repetido145.Series, repetido145.Repeticiones),
    "Dos registros idénticos, con la misma fecha y hora, se admiten como grupos legítimos con identificadores distintos");
Comprobar(new[] { 2, 3 }.Select(e => pesos145.RegistrarPesoEntrenamiento(1, Datos21(ejercicio: e, fecha: sesion145)).NombreEjercicio)
          .SequenceEqual(new[] { "Press de banca", "Peso muerto" }) && pesos145.ObtenerRegistros(1, desde: sesion145, hasta: sesion145).Count == 7,
    "Un mismo entrenamiento admite registros de varios ejercicios");
RegistroPesoEntrenamiento sinCarga145 = pesos145.RegistrarPesoEntrenamiento(1, Datos21(ejercicio: 2, fecha: sesion145, peso: 0m));
Comprobar(sinCarga145.PesoKg == 0m && usuariosPrueba[1].PesoKg == 60m,
    "Un peso de cero se registra como ausencia de carga externa, sin sumar el peso corporal del usuario");
Comprobar(SonRegistros(pesos145.ObtenerEvolucion(1, 1, 1), 1, 2, 3, 4, 5),
    "La evolución conserva todos los grupos del entrenamiento, incluidos los idénticos, sin agruparlos");

Console.WriteLine("146. Conservación del historial ante cambios en las rutinas");
string carpeta146 = Path.Combine(carpeta21, "historico");
Sembrar21(carpeta146);
var entorno146 = Entorno21(carpeta146);
var pesos146 = entorno146.Pesos;
RegistroPesoEntrenamiento sentadilla146 = pesos146.RegistrarPesoEntrenamiento(1, Datos21(ejercicio: 1));
RegistroPesoEntrenamiento press146 = pesos146.RegistrarPesoEntrenamiento(1, Datos21(ejercicio: 2));
RegistroPesoEntrenamiento pressOtraRutina146 = pesos146.RegistrarPesoEntrenamiento(1, Datos21(asignacion: 2, fecha: dia21.AddDays(-10)));
Comprobar(press146.NombreEjercicio == pressOtraRutina146.NombreEjercicio && SonRegistros(pesos146.ObtenerEvolucion(1, 1, 2), press146.Id) &&
          SonRegistros(pesos146.ObtenerEvolucion(1, 2, 1), pressOtraRutina146.Id),
    "Dos ejercicios con el mismo nombre en rutinas distintas mantienen historiales separados");
// Se renombra el ejercicio 1, se elimina el 2 y se vuelve a crear "Press de banca" como ejercicio nuevo.
entorno146.Rutinas.ModificarRutina(1, 1, "Fuerza A", ObjetivoRutina.AcondicionamientoGeneral, NivelDificultad.Principiante, "Descripción", 60,
    new[] { DiaSemana.Lunes, DiaSemana.Jueves }, new List<DatosEjercicio> {
        new("Sentadilla profunda", "Descripción", DiaSemana.Lunes, 1, 4, 10, 60, 40m, null, 1),
        new("Press de banca", "Descripción", DiaSemana.Lunes, 2, 3, 12, 60, null, null),
        new("Peso muerto", "Descripción", DiaSemana.Jueves, 1, 3, 8, 60, 60m, null, 3) });
Comprobar(entorno146.Rutinas.ObtenerRutinaPorId(1)!.Ejercicios.Select(e => (e.Id, e.Nombre)).OrderBy(e => e.Id)
          .SequenceEqual(new[] { (1, "Sentadilla profunda"), (3, "Peso muerto"), (4, "Press de banca") }),
    "Preparación: la rutina renombra el ejercicio 1, elimina el 2 y crea de nuevo \"Press de banca\" con el ID 4");
RegistroPesoEntrenamiento renombrado146 = pesos146.RegistrarPesoEntrenamiento(1, Datos21(ejercicio: 1, fecha: dia21.AddDays(2)));
Comprobar(renombrado146.NombreEjercicio == "Sentadilla profunda" && pesos146.ObtenerRegistro(1, sentadilla146.Id).NombreEjercicio == "Sentadilla" &&
          SonRegistros(pesos146.ObtenerEvolucion(1, 1, 1), sentadilla146.Id, renombrado146.Id),
    "Al renombrar un ejercicio se conserva el nombre registrado y su historial continúa con el mismo ID");
Comprobar(SonRegistros(pesos146.ObtenerRegistros(1, 1, 2), press146.Id) && pesos146.ObtenerRegistro(1, press146.Id).NombreEjercicio == "Press de banca" &&
          MensajeDeError17(() => pesos146.RegistrarPesoEntrenamiento(1, Datos21(ejercicio: 2))) ==
          "El ejercicio seleccionado no pertenece a la rutina asignada.",
    "Un ejercicio eliminado conserva su historial, pero ya no admite nuevos registros");
RegistroPesoEntrenamiento recreado146 = pesos146.RegistrarPesoEntrenamiento(1, Datos21(ejercicio: 4, fecha: dia21.AddDays(2)));
Comprobar(recreado146.NombreEjercicio == "Press de banca" && SonRegistros(pesos146.ObtenerEvolucion(1, 1, 4), recreado146.Id) &&
          SonRegistros(pesos146.ObtenerEvolucion(1, 1, 2), press146.Id),
    "Un ejercicio eliminado y vuelto a crear con otro ID tiene un historial separado, aunque conserve el nombre");
entorno146.Rutinas.EliminarRutina(2, 1);
Comprobar(entorno146.Rutinas.ObtenerRutinaPorId(2)!.Estado == EstadoRutina.Eliminada &&
          SonRegistros(pesos146.ObtenerRegistros(1, 2), pressOtraRutina146.Id) &&
          pesos146.ObtenerRegistro(1, pressOtraRutina146.Id).NombreEjercicio == "Press de banca" &&
          pesos146.ObtenerUltimoRegistro(1, 2, 1)?.Id == pressOtraRutina146.Id,
    "Una rutina eliminada lógicamente conserva su historial de pesos");
Comprobar(MensajeDeError17(() => pesos146.RegistrarPesoEntrenamiento(1, Datos21(asignacion: 2, fecha: dia21.AddDays(-10)))) ==
          "La rutina de la asignación fue eliminada y no admite nuevos registros.",
    "Una rutina eliminada no admite nuevos registros, aunque el entrenamiento sea anterior a su eliminación");
var reinicio146 = Entorno21(carpeta146).Pesos;
Comprobar(reinicio146.ObtenerRegistro(1, sentadilla146.Id).NombreEjercicio == "Sentadilla" &&
          reinicio146.ObtenerRegistro(1, press146.Id).NombreEjercicio == "Press de banca" &&
          reinicio146.ObtenerRegistro(1, renombrado146.Id).NombreEjercicio == "Sentadilla profunda" && reinicio146.ObtenerRegistros(1).Count == 5,
    "Después de reiniciar, cada registro conserva el nombre que tenía el ejercicio al registrarse");

Console.WriteLine("147. Historial de pesos y filtros");
string carpeta147 = Path.Combine(carpeta21, "consultas");
Sembrar21(carpeta147);
DateTime dia147 = dia21.AddDays(2);
// La 3 se entrenó al inicio del día, pero se registró después que todas; la 2, la 4, la 8 y la 10 comparten fecha y hora
// (la 4 es de otro usuario, la 8 de otro ejercicio y la 10 es idéntica a la 2); la 5 es del último instante del día y
// la 6 del primero del siguiente; la 7 usa el mismo ID local en la rutina 2; la 9 es de un usuario no registrado.
SembrarRegistros21(carpeta147,
    Registro21(1, 1, 1, 1, dia147.AddHours(8)),
    Registro21(2, 1, 1, 1, dia147.AddHours(18), peso: 45m),
    Registro21(3, 1, 1, 1, dia147, dia147.AddDays(3)),
    Registro21(4, 2, 1, 1, dia147.AddHours(18)),
    Registro21(5, 1, 1, 1, dia147.AddDays(1).AddTicks(-1)),
    Registro21(6, 1, 1, 1, dia147.AddDays(1)),
    Registro21(7, 1, 2, 1, dia147.AddHours(10), nombre: "Press de banca"),
    Registro21(8, 1, 1, 2, dia147.AddHours(18), nombre: "Press de banca"),
    Registro21(9, 4, 1, 1, dia147.AddDays(-1)),
    Registro21(10, 1, 1, 1, dia147.AddHours(18), peso: 45m));
string estado147 = EstadoPesos21(carpeta147);
var pesos147 = Entorno21(carpeta147).Pesos;
Comprobar(SonRegistros(pesos147.ObtenerRegistros(1), 6, 5, 10, 8, 2, 7, 1, 3),
    "El historial va de la fecha de entrenamiento más reciente a la más antigua, incluidas horas distintas del mismo día");
Comprobar(SonRegistros(pesos147.ObtenerRegistros(1).Where(r => r.FechaEntrenamiento == dia147.AddHours(18)), 10, 8, 2),
    "Con la misma fecha y hora de entrenamiento se desempata por ID descendente");
Comprobar(pesos147.ObtenerRegistros(1)[^1].Id == 3 &&
          pesos147.ObtenerRegistros().Where(r => r.Id != 3).All(r => r.FechaRegistro < pesos147.ObtenerRegistro(1, 3).FechaRegistro),
    "El orden usa la fecha del entrenamiento, no la de registro");
Comprobar(SonRegistros(pesos147.ObtenerRegistros(2), 4) && SonRegistros(pesos147.ObtenerRegistros(4), 9) &&
          pesos147.ObtenerRegistros(3).Count == 0 && pesos147.ObtenerRegistros().Count == 10,
    "Se filtra por usuario, incluido uno que ya no está registrado, y sin usuario se obtienen todos");
Comprobar(SonRegistros(pesos147.ObtenerRegistros(1, 2), 7) && SonRegistros(pesos147.ObtenerRegistros(idRutina: 1), 6, 5, 10, 8, 4, 2, 1, 3, 9),
    "Se filtra por rutina, con o sin usuario");
Comprobar(SonRegistros(pesos147.ObtenerRegistros(1, 1, 1), 6, 5, 10, 2, 1, 3) && SonRegistros(pesos147.ObtenerRegistros(1, 1, 2), 8) &&
          SonRegistros(pesos147.ObtenerRegistros(1, 2, 1), 7),
    "Se filtra por ejercicio dentro de su rutina, sin mezclar el mismo ID local ni el mismo nombre de otras rutinas");
Comprobar(MensajeDeError17(() => pesos147.ObtenerRegistros(1, idEjercicioRutina: 1)) == "Debe seleccionar la rutina del ejercicio.",
    "Filtrar por ejercicio sin indicar su rutina se rechaza");
Comprobar(MensajeDeError17(() => pesos147.ObtenerRegistros(0)) == "El usuario seleccionado no es válido." &&
          MensajeDeError17(() => pesos147.ObtenerRegistros(-1)) == "El usuario seleccionado no es válido." &&
          MensajeDeError17(() => pesos147.ObtenerRegistros(1, 0)) == "La rutina seleccionada no es válida." &&
          MensajeDeError17(() => pesos147.ObtenerRegistros(1, 1, 0)) == "El ejercicio seleccionado no es válido.",
    "Se rechazan los identificadores cero o negativos");
Comprobar(SonRegistros(pesos147.ObtenerRegistros(1, desde: dia147, hasta: dia147), 5, 10, 8, 2, 7, 1, 3),
    "Un rango de un solo día incluye desde las 00:00 hasta el último instante");
Comprobar(SonRegistros(pesos147.ObtenerRegistros(1, desde: dia147.AddHours(23), hasta: dia147.AddHours(1)), 5, 10, 8, 2, 7, 1, 3),
    "Se ignoran las horas de los límites, sin considerar invertido un rango del mismo día");
Comprobar(SonRegistros(pesos147.ObtenerRegistros(1, desde: dia147.AddDays(1)), 6) && SonRegistros(pesos147.ObtenerRegistros(1, hasta: dia147.AddDays(-1))) &&
          SonRegistros(pesos147.ObtenerRegistros(idRutina: 1, hasta: dia147.AddDays(-1)), 9),
    "Los límites inicial y final funcionan por separado");
Comprobar(pesos147.ObtenerRegistros(1, desde: dia147.AddDays(3)).Count == 0,
    "Se filtra por la fecha del entrenamiento, no por la de registro");
Comprobar(MensajeDeError17(() => pesos147.ObtenerRegistros(1, desde: dia147.AddDays(1), hasta: dia147)) ==
          "La fecha inicial no puede ser posterior a la fecha final.",
    "Se rechaza un rango invertido");
Comprobar(pesos147.ObtenerRegistros(desde: DateTime.MinValue, hasta: DateTime.MaxValue).Count == 10 &&
          pesos147.ObtenerRegistros(1, 1, 1, DateTime.MaxValue, DateTime.MaxValue).Count == 0 &&
          pesos147.ObtenerEvolucion(1, 1, 1, DateTime.MinValue, DateTime.MinValue).Count == 0,
    "Las fechas extremas no producen desbordamientos");
pesos147.ObtenerRegistros(1).Clear();
pesos147.ObtenerEvolucion(1, 1, 1).Clear();
Comprobar(pesos147.ObtenerRegistros(1).Count == 8 && pesos147.ObtenerEvolucion(1, 1, 1).Count == 6 &&
          !ReferenceEquals(pesos147.ObtenerRegistros(), pesos147.ObtenerRegistros()),
    "Cada consulta devuelve una colección nueva e independiente");

Console.WriteLine("148. Consulta individual, último registro, evolución y mensajes");
RegistroPesoEntrenamiento individual148 = pesos147.ObtenerRegistro(1, 2);
Comprobar(individual148.IdRutina == 1 && individual148.IdEjercicioRutina == 1 && individual148.PesoKg == 45m &&
          individual148.FechaEntrenamiento == dia147.AddHours(18) && individual148.NombreEjercicio == "Sentadilla",
    "La consulta individual devuelve todos los datos del registro del usuario");
string ajeno148 = MensajeDeError17(() => pesos147.ObtenerRegistro(1, 4));
Comprobar(ajeno148 == "El registro seleccionado no existe." && MensajeDeError17(() => pesos147.ObtenerRegistro(1, 99)) == ajeno148,
    "Un registro de otro usuario recibe el mismo mensaje que uno inexistente");
Comprobar(MensajeDeError17(() => pesos147.ObtenerRegistro(0, 1)) == "El usuario seleccionado no es válido." &&
          MensajeDeError17(() => pesos147.ObtenerRegistro(1, 0)) == "El registro seleccionado no es válido." &&
          MensajeDeError17(() => pesos147.ObtenerRegistro(1, -1)) == "El registro seleccionado no es válido.",
    "La consulta individual rechaza identificadores cero o negativos");
Comprobar(pesos147.ObtenerRegistro(4, 9).IdUsuario == 4, "Se consulta el registro de un usuario que ya no está registrado");
Comprobar(pesos147.ObtenerUltimoRegistro(1, 1, 1)?.Id == 6 && pesos147.ObtenerUltimoRegistro(1, 2, 1)?.Id == 7 &&
          pesos147.ObtenerUltimoRegistro(1, 1, 3) == null && pesos147.ObtenerUltimoRegistro(3, 1, 1) == null,
    "El último registro usa el orden del historial por ejercicio y es null si no hay registros");
Comprobar(MensajeDeError17(() => pesos147.ObtenerUltimoRegistro(0, 1, 1)) == "El usuario seleccionado no es válido." &&
          MensajeDeError17(() => pesos147.ObtenerUltimoRegistro(1, 0, 1)) == "La rutina seleccionada no es válida." &&
          MensajeDeError17(() => pesos147.ObtenerUltimoRegistro(1, 1, 0)) == "El ejercicio seleccionado no es válido.",
    "El último registro exige los tres identificadores positivos");
Comprobar(SonRegistros(pesos147.ObtenerEvolucion(1, 1, 1), 3, 1, 2, 10, 5, 6),
    "La evolución va en orden cronológico ascendente y desempata por ID ascendente");
Comprobar(pesos147.ObtenerEvolucion(1, 1, 1).Count(r => r.FechaEntrenamiento.Date == dia147) == 5 &&
          pesos147.ObtenerRegistro(1, 10).PesoKg == pesos147.ObtenerRegistro(1, 2).PesoKg,
    "La evolución devuelve todos los registros del día, sin agruparlos ni eliminar los idénticos");
Comprobar(SonRegistros(pesos147.ObtenerEvolucion(1, 1, 1, dia147, dia147), 3, 1, 2, 10, 5) && SonRegistros(pesos147.ObtenerEvolucion(1, 2, 1), 7) &&
          MensajeDeError17(() => pesos147.ObtenerEvolucion(1, 1, 1, dia147.AddDays(1), dia147)) ==
          "La fecha inicial no puede ser posterior a la fecha final.",
    "La evolución aplica los filtros de fechas y no mezcla ejercicios de otras rutinas");
Comprobar(MensajeDeError17(() => pesos147.ObtenerEvolucion(0, 1, 1)) == "El usuario seleccionado no es válido." &&
          MensajeDeError17(() => pesos147.ObtenerEvolucion(1, 0, 1)) == "La rutina seleccionada no es válida." &&
          MensajeDeError17(() => pesos147.ObtenerEvolucion(1, 1, 0)) == "El ejercicio seleccionado no es válido.",
    "La evolución exige los tres identificadores positivos");
Comprobar(pesos147.HayRegistros() && pesos147.HayRegistros(1) && pesos147.HayRegistros(4) && !pesos147.HayRegistros(3) &&
          MensajeDeError17(() => pesos147.HayRegistros(0)) == "El usuario seleccionado no es válido.",
    "HayRegistros distingue los usuarios con y sin registros");
string Mensaje148(int usuario, DateTime desde)
{
    if (pesos147.ObtenerRegistros(usuario, desde: desde).Count > 0)
        return "";

    return pesos147.HayRegistros(usuario)
        ? RegistroPesoEntrenamientoController.MensajeSinCoincidencias
        : RegistroPesoEntrenamientoController.MensajeSinRegistros;
}
Comprobar(Mensaje148(3, dia147) == "No hay pesos de entrenamiento registrados." &&
          Mensaje148(1, hoy) == "No hay pesos de entrenamiento que coincidan con los filtros seleccionados.",
    "Los mensajes distinguen un historial vacío de una búsqueda sin coincidencias");

Console.WriteLine("149. Persistencia, registros inválidos e identificadores repetidos");
string carpeta149 = Path.Combine(carpeta21, "persistencia");
Sembrar21(carpeta149);
var pesos149 = Entorno21(carpeta149).Pesos;
RegistroPesoEntrenamiento guardado149 = pesos149.RegistrarPesoEntrenamiento(1, Datos21(peso: 42.25m));
pesos149.RegistrarPesoEntrenamiento(1, Datos21(ejercicio: 2, peso: 0m));
var reinicio149 = Entorno21(carpeta149).Pesos;
RegistroPesoEntrenamiento recuperado149 = reinicio149.ObtenerRegistro(1, 1);
Comprobar(!reinicio149.DatosRecuperadosDelRespaldo && reinicio149.ObtenerRegistros().Count == 2 && recuperado149.PesoKg == 42.25m &&
          recuperado149.NombreEjercicio == "Sentadilla" && recuperado149.FechaEntrenamiento == guardado149.FechaEntrenamiento &&
          recuperado149.FechaRegistro == guardado149.FechaRegistro && reinicio149.ObtenerRegistro(1, 2).PesoKg == 0m,
    "Después de reiniciar se recuperan los registros con sus valores, nombres y fechas");
Comprobar(reinicio149.RegistrarPesoEntrenamiento(1, Datos21()).Id == 3, "Después de reiniciar, el contador continúa desde el ID más alto");
string json149 = File.ReadAllText(Path.Combine(carpeta149, "pesos_entrenamiento.json"));
Comprobar(json149.Contains("\"IdEjercicioRutina\": 1") && json149.Contains("\"NombreEjercicio\": \"Sentadilla\"") &&
          json149.Contains("\"PesoKg\": 42.25"),
    "pesos_entrenamiento.json guarda el ID local del ejercicio, el nombre histórico y el peso exacto");
string repetidos149 = Path.Combine(carpeta149, "repetidos");
SembrarRegistros21(repetidos149, Registro21(1, 1, 1, 1, dia21.AddHours(8)), Registro21(1, 2, 1, 1, dia21.AddHours(9)));
string marca149 = Marca(Path.Combine(repetidos149, "pesos_entrenamiento.json"));
DebeFallarOperacion(() => Entorno21(repetidos149), "identificadores repetidos", "Un archivo con identificadores repetidos");
Comprobar(Marca(Path.Combine(repetidos149, "pesos_entrenamiento.json")) == marca149,
    "Los identificadores repetidos no provocan una recuperación ni una escritura automática");
string respaldoRepetido149 = Path.Combine(carpeta149, "respaldo-repetido");
SembrarRegistros21(respaldoRepetido149, Registro21(1, 1, 1, 1, dia21.AddHours(8)), Registro21(1, 1, 1, 1, dia21.AddHours(9)));
File.WriteAllText(Path.Combine(respaldoRepetido149, "pesos_entrenamiento.json"), "[ dañado");
DebeFallarOperacion(() => Entorno21(respaldoRepetido149), "identificadores repetidos", "Un respaldo con identificadores repetidos");
RegistroPesoEntrenamiento base149 = Registro21(1, 1, 1, 1, dia21.AddHours(8));
static string Iso149(DateTime fecha) => System.Text.Json.JsonSerializer.Serialize(fecha);
string fechaBase149 = $"\"FechaEntrenamiento\": {Iso149(base149.FechaEntrenamiento)}";
foreach ((string caso149, string original149, string invalido149) in new[] {
    ("series en cero", "\"Series\": 3", "\"Series\": 0"),
    ("repeticiones superiores al máximo", "\"Repeticiones\": 10", "\"Repeticiones\": 501"),
    ("peso negativo", "\"PesoKg\": 40,", "\"PesoKg\": -1,"),
    ("peso superior al máximo", "\"PesoKg\": 40,", "\"PesoKg\": 1000.01,"),
    ("peso con tres decimales", "\"PesoKg\": 40,", "\"PesoKg\": 40.125,"),
    ("nombre vacío", "\"NombreEjercicio\": \"Sentadilla\"", "\"NombreEjercicio\": \"  \""),
    ("nombre de 101 caracteres", "\"NombreEjercicio\": \"Sentadilla\"", $"\"NombreEjercicio\": \"{new string('a', 101)}\""),
    ("asignación en cero", "\"IdAsignacionRutina\": 1", "\"IdAsignacionRutina\": 0"),
    ("rutina en cero", "\"IdRutina\": 1", "\"IdRutina\": 0"),
    ("ejercicio en cero", "\"IdEjercicioRutina\": 1", "\"IdEjercicioRutina\": 0"),
    ("fecha de entrenamiento vacía", fechaBase149, $"\"FechaEntrenamiento\": {Iso149(default)}"),
    ("entrenamiento posterior al registro", fechaBase149, $"\"FechaEntrenamiento\": {Iso149(base149.FechaRegistro.AddTicks(1))}") })
{
    string ruta149 = Path.Combine(carpeta149, "invalido-" + caso149.Replace(' ', '-'));
    SembrarRegistros21(ruta149, base149);
    string archivo149 = Path.Combine(ruta149, "pesos_entrenamiento.json");
    string valido149 = File.ReadAllText(archivo149);
    File.WriteAllText(archivo149, valido149.Replace(original149, invalido149));
    var invalidos149 = Entorno21(ruta149).Pesos;
    Comprobar(valido149.Contains(original149) && File.ReadAllText(archivo149) != valido149 && invalidos149.DatosRecuperadosDelRespaldo &&
              SonRegistros(invalidos149.ObtenerRegistros(), 1),
        $"Un registro con {caso149} en el JSON se rechaza al cargarlo y se consulta el respaldo");
}

Console.WriteLine("150. Fallos de almacenamiento, respaldos y ausencia de escrituras");
string carpeta150 = Path.Combine(carpeta21, "fallos");
Sembrar21(carpeta150);
SembrarRegistros21(carpeta150, Registro21(1, 2, 1, 1, dia21.AddHours(8)));
string rutaJson150 = Path.Combine(carpeta150, "pesos_entrenamiento.json");
var pesos150 = Entorno21(carpeta150).Pesos;
string estado150 = EstadoPesos21(carpeta150);
DatosPesoEntrenamiento datos150 = Datos21();
bool fallo150 = false;
ConArchivoBloqueado16(rutaJson150, () => fallo150 = FallaAlmacenamiento18(() => pesos150.RegistrarPesoEntrenamiento(1, datos150)));
Comprobar(fallo150 && !pesos150.HayRegistros(1) && pesos150.ObtenerRegistros().Count == 1 && EstadoPesos21(carpeta150) == estado150,
    "Si falla el guardado, el registro no queda en memoria, el archivo no cambia y no quedan temporales");
Comprobar(pesos150.RegistrarPesoEntrenamiento(1, datos150).Id == 2 && Entorno21(carpeta150).Pesos.ObtenerRegistros(1).Count == 1,
    "El reintento tras un fallo confirmado usa el identificador no consumido y se guarda una sola vez");
string carpetaRespaldo150 = Path.Combine(carpeta21, "respaldo");
Sembrar21(carpetaRespaldo150);
SembrarRegistros21(carpetaRespaldo150, Registro21(1, 1, 1, 1, dia21.AddHours(8)), Registro21(2, 1, 1, 1, dia21.AddDays(1).AddHours(8)),
    Registro21(3, 2, 1, 1, dia21.AddHours(9)));
File.WriteAllText(Path.Combine(carpetaRespaldo150, "pesos_entrenamiento.json"), "[ dañado");
string estadoRespaldo150 = EstadoPesos21(carpetaRespaldo150);
var respaldo150 = Entorno21(carpetaRespaldo150).Pesos;
Comprobar(respaldo150.DatosRecuperadosDelRespaldo && SonRegistros(respaldo150.ObtenerRegistros(1), 2, 1) &&
          respaldo150.ObtenerRegistro(2, 3).Id == 3 && SonRegistros(respaldo150.ObtenerEvolucion(1, 1, 1), 1, 2) &&
          respaldo150.ObtenerUltimoRegistro(1, 1, 1)?.Id == 2 && respaldo150.HayRegistros(2),
    "Con registros válidos del respaldo funcionan el historial, la evolución y las consultas individuales");
DebeFallarOperacion(() => respaldo150.RegistrarPesoEntrenamiento(1, Datos21()), "copia de respaldo",
    "Con registros propios del respaldo el registro está bloqueado");
Comprobar(respaldo150.ObtenerRegistros().Count == 3 && EstadoPesos21(carpetaRespaldo150) == estadoRespaldo150,
    "El registro bloqueado no cambia la memoria, el archivo principal ni el respaldo");
foreach ((string archivo150, string datosDependencia150, string mensaje150) in new[] {
    ("rutinas.json", "las rutinas", "Las rutinas se recuperaron desde una copia de respaldo"),
    ("asignaciones_rutinas.json", "las asignaciones", "Las asignaciones de rutinas se recuperaron desde una copia de respaldo") })
{
    string ruta150 = Path.Combine(carpeta21, "dependencia-" + archivo150);
    Sembrar21(ruta150);
    SembrarRegistros21(ruta150, Registro21(1, 1, 1, 1, dia21.AddHours(8)));
    File.WriteAllText(Path.Combine(ruta150, archivo150), "[ dañado");
    string estadoDependencia150 = EstadoPesos21(ruta150);
    var entornoDependencia150 = Entorno21(ruta150);
    Comprobar(entornoDependencia150.Rutinas.DatosRecuperadosDelRespaldo == (archivo150 == "rutinas.json") &&
              entornoDependencia150.Asignaciones.DatosRecuperadosDelRespaldo == (archivo150 != "rutinas.json") &&
              !entornoDependencia150.Pesos.DatosRecuperadosDelRespaldo,
        $"Preparación: solo {datosDependencia150} proceden del respaldo");
    DebeFallarOperacion(() => entornoDependencia150.Pesos.RegistrarPesoEntrenamiento(1, Datos21()), mensaje150,
        $"Si {datosDependencia150} proceden del respaldo, el registro se bloquea");
    Comprobar(SonRegistros(entornoDependencia150.Pesos.ObtenerRegistros(1), 1) &&
              entornoDependencia150.Pesos.ObtenerUltimoRegistro(1, 1, 1)?.Id == 1 && EstadoPesos21(ruta150) == estadoDependencia150,
        $"Con {datosDependencia150} del respaldo las consultas funcionan y no se escribe ningún archivo");
}
Comprobar(!pesos147.DatosRecuperadosDelRespaldo, "Sin respaldos, el indicador es false");
Comprobar(EstadoPesos21(carpeta147) == estado147 && Archivos17(carpeta147) == "asignaciones_rutinas.json|asignaciones_rutinas.json.bak|" +
          "entrenadores.json|entrenadores.json.bak|pesos_entrenamiento.json|pesos_entrenamiento.json.bak|rutinas.json|rutinas.json.bak",
    "Las consultas de las secciones 147 y 148 no modificaron archivos, respaldos ni fechas, ni crearon otros archivos");
Comprobar(pesos147.RegistrarPesoEntrenamiento(1, Datos21()).Id == 11, "Las consultas no alteran el contador de identificadores");

Console.WriteLine("151. Compatibilidad con los módulos existentes");
Comprobar(Referencias21(carpeta143) == referencias143,
    "Registrar pesos no modifica las rutinas, las asignaciones ni los entrenadores, ni sus respaldos");
Comprobar(Archivos17(carpeta143) == "asignaciones_rutinas.json|asignaciones_rutinas.json.bak|entrenadores.json|entrenadores.json.bak|" +
          "pesos_entrenamiento.json|pesos_entrenamiento.json.bak|rutinas.json|rutinas.json.bak",
    "Registrar pesos no genera notificaciones, metas, insignias ni otros archivos");
Comprobar(!File.Exists(Path.Combine(rutaReal, "pesos_entrenamiento.json")),
    "Las pruebas no crean pesos_entrenamiento.json en la carpeta real");

// ===================== PBI 1.8.1 =====================
// Las mediciones se siembran con fechas controladas y con IDs que no siguen el orden cronológico.
string carpeta22 = Path.Combine(carpeta, "pbi-1-8-1");
DateTime dia22 = hoy.AddDays(-40);
DateTime primera22 = dia22.AddHours(8), segunda22 = dia22.AddDays(3).AddHours(8);
DateTime tercera22 = dia22.AddDays(6).AddHours(7), cuarta22 = dia22.AddDays(6).AddHours(19);
static MedicionFisica Medicion22(int id, int usuario, DateTime fecha, decimal peso, decimal estatura = 170m, decimal? cintura = null,
    decimal? pecho = null, decimal? cadera = null, decimal? brazo = null, decimal? muslo = null, decimal? grasa = null,
    DateTime? registro = null) =>
    new(id, usuario, fecha, registro ?? fecha.AddMinutes(10), peso, estatura, cintura, pecho, cadera, brazo, muslo, grasa);
// Usuario 1: el ejemplo aprobado (85/null, 83/92, 82/90, 81/null) en el orden cronológico 4, 2, 1, 3; la 1 y la 3 son del
// mismo día y la 3 se registró mucho después. El brazo nunca se midió, la cadera una sola vez y el pecho no varía.
// Usuario 2: dos mediciones con el mismo peso. Usuario 7: no está registrado y tiene una sola medición.
MedicionFisica[] Progreso22() => new[]
{
    Medicion22(1, 1, tercera22, 82m, 170.5m, cintura: 90m, muslo: 57.5m, grasa: 23.5m),
    Medicion22(2, 1, segunda22, 83m, cintura: 92m, pecho: 100m, cadera: 101m, muslo: 58m),
    Medicion22(3, 1, cuarta22, 81m, 170.5m, pecho: 100m, grasa: 22m, registro: dia22.AddDays(20)),
    Medicion22(4, 1, primera22, 85m, pecho: 100m, grasa: 25m),
    Medicion22(5, 2, segunda22, 60m, 165m),
    Medicion22(6, 2, dia22.AddDays(10), 60m, 165m, cintura: 70m),
    Medicion22(7, 7, dia22.AddDays(2), 70m, 175m, grasa: 20m)
};
static EstadisticaIndicador Indicador22(ResumenProgreso resumen, TipoIndicadorFisico tipo) => resumen.Indicadores.Single(i => i.Tipo == tipo);
static bool SonPuntos(IEnumerable<PuntoEvolucion> puntos, params int[] ids) => puntos.Select(p => p.IdMedicion).SequenceEqual(ids);
static bool SinValores22(EstadisticaIndicador e) => e.CantidadValores == 0 && e.ValorInicial == null && e.FechaInicial == null &&
    e.ValorFinal == null && e.FechaFinal == null && e.Diferencia == null;
static bool Vacio22(ResumenProgreso r) => r.CantidadMediciones == 0 && r.FechaPrimeraMedicion == null && r.FechaUltimaMedicion == null &&
    r.Indicadores.Select(i => i.Tipo).SequenceEqual(Enum.GetValues<TipoIndicadorFisico>()) && r.Indicadores.All(SinValores22);
static bool Iguales22(ResumenProgreso a, ResumenProgreso b) => a.CantidadMediciones == b.CantidadMediciones &&
    a.FechaPrimeraMedicion == b.FechaPrimeraMedicion && a.FechaUltimaMedicion == b.FechaUltimaMedicion && a.Indicadores.SequenceEqual(b.Indicadores);
string carpeta152 = Path.Combine(carpeta22, "progreso");
var mediciones152 = SembrarMediciones20(carpeta152, Progreso22());
string estado152 = EstadoMediciones20(carpeta152);
var estadisticas152 = new EstadisticasProgresoController(mediciones152);
ResumenProgreso resumen152 = estadisticas152.ObtenerEstadisticas(1);

Console.WriteLine("152. Indicadores físicos, nombres y unidades (PBI 1.8.1)");
Comprobar(Enum.GetValues<TipoIndicadorFisico>().Select(t => (int)t).SequenceEqual(Enumerable.Range(0, 9)) &&
          Enum.GetNames<TipoIndicadorFisico>().SequenceEqual(new[] { "Peso", "Estatura", "Imc", "Cintura", "Pecho", "Cadera", "Brazo",
              "Muslo", "PorcentajeGrasa" }),
    "TipoIndicadorFisico define exactamente los nueve indicadores con los valores 0 a 8");
Comprobar(Enum.GetValues<TipoIndicadorFisico>().Select(EstadisticasProgresoController.NombreIndicador).SequenceEqual(new[] {
          "Peso", "Estatura", "IMC", "Cintura", "Pecho", "Cadera", "Brazo", "Muslo", "Grasa corporal" }),
    "NombreIndicador devuelve el nombre visible de cada indicador");
Comprobar(resumen152.Indicadores.Select(i => i.Unidad).SequenceEqual(new[] { "kg", "cm", "kg/m²", "cm", "cm", "cm", "cm", "cm", "%" }),
    "Cada indicador informa su unidad");
Comprobar(resumen152.Indicadores.Where(i => i.Tipo != TipoIndicadorFisico.PorcentajeGrasa).All(i => i.UnidadDiferencia == i.Unidad) &&
          Indicador22(resumen152, TipoIndicadorFisico.PorcentajeGrasa).UnidadDiferencia == "puntos porcentuales",
    "La unidad de la diferencia coincide con la del valor, excepto en la grasa, que usa puntos porcentuales");
Comprobar(MensajeDeError17(() => EstadisticasProgresoController.NombreIndicador((TipoIndicadorFisico)99)) == "El indicador seleccionado no es válido.",
    "NombreIndicador rechaza un indicador no definido");
Comprobar(EstadisticasProgresoController.MensajeDatosInsuficientes ==
          "Se necesitan al menos dos mediciones con este indicador para calcular la diferencia." &&
          EstadisticasProgresoController.MensajeDatosDeRespaldo ==
          "Las mediciones se recuperaron desde una copia de respaldo; las estadísticas podrían no incluir las mediciones más recientes.",
    "Las constantes contienen los mensajes aprobados");

Console.WriteLine("153. Dependencia y validaciones");
Comprobar(LanzaNulo18(() => new EstadisticasProgresoController(null!)), "El constructor rechaza la dependencia nula");
Comprobar(MensajeDeError17(() => estadisticas152.ObtenerEstadisticas(null)) == "Debe seleccionar un usuario." &&
          MensajeDeError17(() => estadisticas152.ObtenerEvolucion(null, TipoIndicadorFisico.Peso)) == "Debe seleccionar un usuario.",
    "Las estadísticas y la evolución exigen un usuario: no se consultan todos los usuarios a la vez");
Comprobar(new int?[] { 0, -1 }.All(u => MensajeDeError17(() => estadisticas152.ObtenerEstadisticas(u)) == "El usuario seleccionado no es válido." &&
          MensajeDeError17(() => estadisticas152.ObtenerEvolucion(u, TipoIndicadorFisico.Peso)) == "El usuario seleccionado no es válido."),
    "Se rechazan los usuarios cero o negativos");
Comprobar(new[] { (TipoIndicadorFisico)99, (TipoIndicadorFisico)(-1) }.All(t =>
          MensajeDeError17(() => estadisticas152.ObtenerEvolucion(1, t)) == "El indicador seleccionado no es válido."),
    "La evolución rechaza los indicadores no definidos");
Comprobar(MensajeDeError17(() => estadisticas152.ObtenerEstadisticas(1, dia22.AddDays(1), dia22)) ==
          "La fecha inicial no puede ser posterior a la fecha final." &&
          MensajeDeError17(() => estadisticas152.ObtenerEvolucion(1, TipoIndicadorFisico.Peso, dia22.AddDays(1), dia22)) ==
          "La fecha inicial no puede ser posterior a la fecha final.",
    "Se rechazan los rangos invertidos");
Comprobar(Vacio22(estadisticas152.ObtenerEstadisticas(99)) && estadisticas152.ObtenerEvolucion(99, TipoIndicadorFisico.Peso).Count == 0,
    "Un identificador positivo inexistente y sin mediciones devuelve un resumen y una evolución vacíos");
ResumenProgreso inexistente153 = estadisticas152.ObtenerEstadisticas(7);
Comprobar(!usuariosPrueba.ContainsKey(7) && inexistente153.CantidadMediciones == 1 &&
          Indicador22(inexistente153, TipoIndicadorFisico.Peso).ValorFinal == 70m,
    "Se consultan las estadísticas históricas de un usuario que ya no está registrado");

Console.WriteLine("154. Resumen general y datos insuficientes");
Comprobar(resumen152.CantidadMediciones == 4 && resumen152.FechaPrimeraMedicion == primera22 && resumen152.FechaUltimaMedicion == cuarta22,
    "El resumen informa la cantidad de mediciones y las fechas de la primera y la última");
Comprobar(resumen152.Indicadores.Select(i => i.Tipo).SequenceEqual(Enum.GetValues<TipoIndicadorFisico>()),
    "El resumen contiene los nueve indicadores en el orden del enum");
string carpetaVacia154 = Path.Combine(carpeta22, "vacio");
var medicionesVacias154 = NuevoMedicionController(carpetaVacia154);
var vacio154 = new EstadisticasProgresoController(medicionesVacias154);
Comprobar(Vacio22(vacio154.ObtenerEstadisticas(1)) && vacio154.ObtenerEvolucion(1, TipoIndicadorFisico.Peso).Count == 0 &&
          !medicionesVacias154.HayMediciones(1),
    "Sin mediciones se devuelven los nueve indicadores sin valores, y HayMediciones identifica el historial vacío");
Comprobar(Vacio22(estadisticas152.ObtenerEstadisticas(1, hoy)) && mediciones152.HayMediciones(1),
    "Un período sin coincidencias también da un resumen vacío, que HayMediciones distingue de un historial vacío");
ResumenProgreso unica154 = estadisticas152.ObtenerEstadisticas(7);
Comprobar(unica154.Indicadores.Count(i => i.CantidadValores == 1) == 4 && unica154.Indicadores.Where(i => i.CantidadValores == 1)
          .All(i => i.ValorInicial == i.ValorFinal && i.FechaInicial == i.FechaFinal && i.Diferencia == null),
    "Con una sola medición, cada indicador con valor tiene inicial igual a final y diferencia null");
Comprobar(unica154.Indicadores.Count(i => i.CantidadValores == 0) == 5 && unica154.Indicadores.Where(i => i.CantidadValores == 0).All(SinValores22),
    "Los indicadores no medidos quedan sin valores, distinguibles de los que tienen un solo valor");
ResumenProgreso usuario2_154 = estadisticas152.ObtenerEstadisticas(2);
EstadisticaIndicador pesoIgual154 = Indicador22(usuario2_154, TipoIndicadorFisico.Peso);
Comprobar(pesoIgual154.CantidadValores == 2 && pesoIgual154.ValorInicial == 60m && pesoIgual154.Diferencia == 0m,
    "Dos mediciones con el mismo valor dan una diferencia de cero, distinta de la falta de datos");
Comprobar(usuario2_154.CantidadMediciones == 2 && Indicador22(usuario2_154, TipoIndicadorFisico.Cintura).CantidadValores == 1 &&
          pesoIgual154.FechaInicial == segunda22 && resumen152.CantidadMediciones == 4,
    "Las estadísticas de cada usuario solo usan sus propias mediciones");
Comprobar(Indicador22(resumen152, TipoIndicadorFisico.Peso).Diferencia < 0 && Indicador22(resumen152, TipoIndicadorFisico.Estatura).Diferencia > 0 &&
          Indicador22(resumen152, TipoIndicadorFisico.Pecho).Diferencia == 0m,
    "Se conservan las disminuciones, los incrementos y las diferencias de cero con su signo");
Comprobar(resumen152.Indicadores.Select(i => i.CantidadValores).SequenceEqual(new[] { 4, 4, 4, 2, 3, 1, 0, 2, 3 }),
    "CantidadValores de cada indicador es independiente de la cantidad de mediciones");

Console.WriteLine("155. Cálculo de cada indicador");
MedicionFisica[] lista155 = Progreso22();
EstadisticaIndicador peso155 = Indicador22(resumen152, TipoIndicadorFisico.Peso);
Comprobar(peso155.ValorInicial == 85m && peso155.ValorFinal == 81m && peso155.Diferencia == -4m && peso155.CantidadValores == 4 &&
          peso155.FechaInicial == primera22 && peso155.FechaFinal == cuarta22,
    "Peso: de 85 kg a 81 kg, diferencia de -4 kg, con las fechas de los registros 1 y 4 del ejemplo");
EstadisticaIndicador estatura155 = Indicador22(resumen152, TipoIndicadorFisico.Estatura);
Comprobar(estatura155.ValorInicial == 170m && estatura155.ValorFinal == 170.5m && estatura155.Diferencia == 0.5m,
    "Estatura: de 170 cm a 170,5 cm, diferencia de 0,5 cm");
EstadisticaIndicador imc155 = Indicador22(resumen152, TipoIndicadorFisico.Imc);
Comprobar(imc155.ValorInicial == lista155[3].Imc && imc155.ValorFinal == lista155[2].Imc && imc155.ValorInicial == 29.41m &&
          imc155.ValorFinal == 27.86m && imc155.Diferencia == -1.55m && imc155.ValorFinal != usuariosPrueba[1].IMC,
    "IMC: se toma de MedicionFisica.Imc con la estatura de cada medición, no del perfil, y se restan los valores redondeados");
EstadisticaIndicador cintura155 = Indicador22(resumen152, TipoIndicadorFisico.Cintura);
Comprobar(cintura155.ValorInicial == 92m && cintura155.ValorFinal == 90m && cintura155.Diferencia == -2m && cintura155.CantidadValores == 2 &&
          cintura155.FechaInicial == segunda22 && cintura155.FechaFinal == tercera22,
    "Cintura: de 92 cm a 90 cm, diferencia de -2 cm, con las fechas de los registros 2 y 3 del ejemplo");
EstadisticaIndicador pecho155 = Indicador22(resumen152, TipoIndicadorFisico.Pecho);
Comprobar(pecho155.ValorInicial == 100m && pecho155.ValorFinal == 100m && pecho155.Diferencia == 0m && pecho155.CantidadValores == 3 &&
          pecho155.FechaInicial == primera22 && pecho155.FechaFinal == cuarta22,
    "Pecho: tres valores iguales dan una diferencia de 0 cm");
EstadisticaIndicador cadera155 = Indicador22(resumen152, TipoIndicadorFisico.Cadera);
Comprobar(cadera155.CantidadValores == 1 && cadera155.ValorInicial == 101m && cadera155.ValorFinal == 101m &&
          cadera155.FechaInicial == segunda22 && cadera155.FechaFinal == segunda22 && cadera155.Diferencia == null,
    "Cadera: un único valor disponible no tiene diferencia");
Comprobar(SinValores22(Indicador22(resumen152, TipoIndicadorFisico.Brazo)), "Brazo: un indicador nunca medido queda sin valores");
EstadisticaIndicador muslo155 = Indicador22(resumen152, TipoIndicadorFisico.Muslo);
Comprobar(muslo155.ValorInicial == 58m && muslo155.ValorFinal == 57.5m && muslo155.Diferencia == -0.5m &&
          muslo155.FechaInicial == segunda22 && muslo155.FechaFinal == tercera22,
    "Muslo: de 58 cm a 57,5 cm, diferencia de -0,5 cm");
EstadisticaIndicador grasa155 = Indicador22(resumen152, TipoIndicadorFisico.PorcentajeGrasa);
Comprobar(grasa155.ValorInicial == 25m && grasa155.ValorFinal == 22m && grasa155.Diferencia == -3m && grasa155.CantidadValores == 3 &&
          grasa155.Unidad == "%" && grasa155.UnidadDiferencia == "puntos porcentuales",
    "Grasa corporal: de 25 % a 22 % es una diferencia de -3 puntos porcentuales, no una reducción relativa");

Console.WriteLine("156. Mediciones opcionales");
Comprobar(cintura155.FechaFinal != resumen152.FechaUltimaMedicion && peso155.FechaFinal == resumen152.FechaUltimaMedicion &&
          Indicador22(resumen152, TipoIndicadorFisico.Brazo).FechaFinal == null,
    "Comparar FechaFinal con la última medición revela que esta no incluye la cintura, solo si el indicador tiene valores");
Comprobar(cintura155.FechaInicial != resumen152.FechaPrimeraMedicion && cintura155.CantidadValores < resumen152.CantidadMediciones,
    "Cada indicador tiene sus propias fechas, independientes de las de la primera y la última medición");
Comprobar(resumen152.Indicadores.Where(i => i.CantidadValores > 0).All(i => i.ValorInicial > 0 && i.ValorFinal > 0) &&
          estadisticas152.ObtenerEvolucion(1, TipoIndicadorFisico.Cintura).All(p => p.Valor != 0m),
    "Ningún null se convierte en cero");
string carpeta156 = Path.Combine(carpeta22, "independencia");
var sinOpcionales156 = new EstadisticasProgresoController(SembrarMediciones20(carpeta156, Progreso22()
    .Select(m => new MedicionFisica(m.Id, m.IdUsuario, m.FechaMedicion, m.FechaRegistro, m.PesoKg, m.EstaturaCm, null, null, null, null, null, null))
    .ToArray()));
ResumenProgreso resumen156 = sinOpcionales156.ObtenerEstadisticas(1);
Comprobar(resumen156.Indicadores.Take(3).SequenceEqual(resumen152.Indicadores.Take(3)) && resumen156.Indicadores.Skip(3).All(SinValores22),
    "Los indicadores son independientes: sin las medidas opcionales no cambian el peso, la estatura ni el IMC");

Console.WriteLine("157. Períodos de consulta");
ResumenProgreso desde157 = estadisticas152.ObtenerEstadisticas(1, desde: dia22.AddDays(3));
Comprobar(desde157.CantidadMediciones == 3 && Indicador22(desde157, TipoIndicadorFisico.Peso).ValorInicial == 83m &&
          Indicador22(desde157, TipoIndicadorFisico.Peso).Diferencia == -2m &&
          Indicador22(desde157, TipoIndicadorFisico.PorcentajeGrasa).ValorInicial == 23.5m &&
          Indicador22(desde157, TipoIndicadorFisico.PorcentajeGrasa).Diferencia == -1.5m,
    "Con fecha inicial, los valores iniciales son los del período y no los de una medición anterior");
ResumenProgreso hasta157 = estadisticas152.ObtenerEstadisticas(1, hasta: dia22.AddDays(3));
Comprobar(hasta157.CantidadMediciones == 2 && Indicador22(hasta157, TipoIndicadorFisico.Peso).Diferencia == -2m &&
          Indicador22(hasta157, TipoIndicadorFisico.Cintura).CantidadValores == 1 && Indicador22(hasta157, TipoIndicadorFisico.Cintura).Diferencia == null,
    "Con fecha final, los valores finales son los del período");
ResumenProgreso dia157 = estadisticas152.ObtenerEstadisticas(1, dia22.AddDays(6), dia22.AddDays(6));
Comprobar(dia157.CantidadMediciones == 2 && dia157.FechaPrimeraMedicion == tercera22 && dia157.FechaUltimaMedicion == cuarta22 &&
          Indicador22(dia157, TipoIndicadorFisico.Peso).Diferencia == -1m,
    "Un rango de un solo día incluye todas sus mediciones, con horas distintas");
Comprobar(Iguales22(estadisticas152.ObtenerEstadisticas(1, dia22.AddDays(6).AddHours(23), dia22.AddDays(6).AddHours(1)), dia157),
    "Se ignoran las horas de los límites, sin considerar invertido un rango del mismo día");
ResumenProgreso entre157 = estadisticas152.ObtenerEstadisticas(1, dia22.AddDays(1), dia22.AddDays(5));
Comprobar(entre157.CantidadMediciones == 1 && Indicador22(entre157, TipoIndicadorFisico.Peso).ValorInicial == 83m &&
          Indicador22(entre157, TipoIndicadorFisico.Peso).Diferencia == null,
    "Un rango entre dos fechas incluye solo sus mediciones");
Comprobar(Iguales22(estadisticas152.ObtenerEstadisticas(1, desde: dia22), resumen152) && Iguales22(estadisticas152.ObtenerEstadisticas(1, hasta: dia22.AddDays(6)), resumen152),
    "Los límites incluyen el primer y el último día completos y funcionan por separado");
Comprobar(Iguales22(estadisticas152.ObtenerEstadisticas(1, DateTime.MinValue, DateTime.MaxValue), resumen152) &&
          Vacio22(estadisticas152.ObtenerEstadisticas(1, DateTime.MaxValue, DateTime.MaxValue)) &&
          Vacio22(estadisticas152.ObtenerEstadisticas(1, DateTime.MinValue, DateTime.MinValue)),
    "Las fechas extremas no producen desbordamientos");
Comprobar(Vacio22(estadisticas152.ObtenerEstadisticas(1, desde: dia22.AddDays(20))) &&
          estadisticas152.ObtenerEstadisticas(1, hasta: dia22.AddDays(6)).FechaUltimaMedicion == cuarta22,
    "Se filtra por la fecha de medición, no por la de registro");

Console.WriteLine("158. Evolución histórica");
List<PuntoEvolucion> peso158 = estadisticas152.ObtenerEvolucion(1, TipoIndicadorFisico.Peso);
Comprobar(SonPuntos(peso158, 4, 2, 1, 3) && peso158.Select(p => p.Valor).SequenceEqual(new decimal?[] { 85m, 83m, 82m, 81m }) &&
          peso158.Select(p => p.FechaMedicion).SequenceEqual(new[] { primera22, segunda22, tercera22, cuarta22 }),
    "La evolución va en orden cronológico ascendente aunque los IDs no sigan ese orden");
Comprobar(peso158[0].Valor == peso155.ValorInicial && peso158[^1].Valor == peso155.ValorFinal,
    "El primer y el último punto coinciden con los valores inicial y final");
Comprobar(estadisticas152.ObtenerEvolucion(1, TipoIndicadorFisico.Cintura).Select(p => p.Valor).SequenceEqual(new decimal?[] { null, 92m, 90m, null }),
    "Las mediciones sin el indicador se conservan como puntos nulos, sin convertirlas en cero ni interpolarlas");
Comprobar(estadisticas152.ObtenerEvolucion(1, TipoIndicadorFisico.Brazo).Count == 4 &&
          estadisticas152.ObtenerEvolucion(1, TipoIndicadorFisico.Brazo).All(p => p.Valor == null),
    "Un indicador nunca medido conserva un punto nulo por medición");
Comprobar(SonPuntos(estadisticas152.ObtenerEvolucion(1, TipoIndicadorFisico.Peso, dia22.AddDays(6), dia22.AddDays(6)), 1, 3),
    "Varias mediciones del mismo día son puntos separados, sin agrupar");
Comprobar(estadisticas152.ObtenerEvolucion(1, TipoIndicadorFisico.Imc).Select(p => p.Valor)
          .SequenceEqual(new decimal?[] { lista155[3].Imc, lista155[1].Imc, lista155[0].Imc, lista155[2].Imc }),
    "La evolución del IMC usa MedicionFisica.Imc de cada medición");
Comprobar(SonPuntos(estadisticas152.ObtenerEvolucion(2, TipoIndicadorFisico.Peso), 5, 6) &&
          SonPuntos(estadisticas152.ObtenerEvolucion(1, TipoIndicadorFisico.Peso, desde: dia22.AddDays(3)), 2, 1, 3),
    "La evolución se filtra por usuario y por período");
peso158.Clear();
Comprobar(estadisticas152.ObtenerEvolucion(1, TipoIndicadorFisico.Peso).Count == 4 &&
          !ReferenceEquals(estadisticas152.ObtenerEvolucion(1, TipoIndicadorFisico.Peso), estadisticas152.ObtenerEvolucion(1, TipoIndicadorFisico.Peso)),
    "Cada consulta de evolución devuelve una colección nueva e independiente");
bool soloLectura158;
try { ((IList<EstadisticaIndicador>)resumen152.Indicadores).Clear(); soloLectura158 = false; }
catch (NotSupportedException) { soloLectura158 = true; }
Comprobar(soloLectura158 && resumen152.Indicadores.Count == 9 &&
          !ReferenceEquals(estadisticas152.ObtenerEstadisticas(1).Indicadores, estadisticas152.ObtenerEstadisticas(1).Indicadores),
    "Los indicadores del resumen están en una colección de solo lectura, nueva en cada consulta");

Console.WriteLine("159. Precisión decimal y valores extremos");
string carpeta159 = Path.Combine(carpeta22, "extremos");
var extremos159 = new EstadisticasProgresoController(SembrarMediciones20(carpeta159,
    Medicion22(1, 1, dia22, 0.01m, 300m, cintura: 0.01m, grasa: 0.01m),
    Medicion22(2, 1, dia22.AddDays(1), 700m, 0.01m, cintura: 300m, grasa: 99.99m),
    Medicion22(3, 2, dia22, 85.55m),
    Medicion22(4, 2, dia22.AddDays(1), 85.56m)));
ResumenProgreso extremo159 = extremos159.ObtenerEstadisticas(1);
Comprobar(Indicador22(extremo159, TipoIndicadorFisico.Peso).Diferencia == 699.99m &&
          Indicador22(extremo159, TipoIndicadorFisico.Estatura).Diferencia == -299.99m &&
          Indicador22(extremo159, TipoIndicadorFisico.Cintura).Diferencia == 299.99m,
    "Las diferencias entre los valores extremos admitidos por MedicionFisica son exactas");
EstadisticaIndicador imc159 = Indicador22(extremo159, TipoIndicadorFisico.Imc);
Comprobar(imc159.ValorInicial == 0m && imc159.ValorFinal == 70000000000m && imc159.Diferencia == 70000000000m,
    "El IMC extremo se obtiene y se resta sin desbordamientos");
Comprobar(Indicador22(extremo159, TipoIndicadorFisico.PorcentajeGrasa).Diferencia == 99.98m,
    "La grasa extrema da una diferencia exacta de 99,98 puntos porcentuales");
Comprobar(Indicador22(extremos159.ObtenerEstadisticas(2), TipoIndicadorFisico.Peso).Diferencia == 0.01m,
    "Una diferencia de 0,01 se conserva exacta, sin redondear");

Console.WriteLine("160. Reinicio, respaldos y ausencia de efectos secundarios");
var reinicio160 = new EstadisticasProgresoController(NuevoMedicionController(carpeta152));
Comprobar(Iguales22(reinicio160.ObtenerEstadisticas(1), resumen152) && SonPuntos(reinicio160.ObtenerEvolucion(1, TipoIndicadorFisico.Peso), 4, 2, 1, 3),
    "Después de reiniciar se obtienen las mismas estadísticas y la misma evolución");
string carpetaRespaldo160 = Path.Combine(carpeta22, "respaldo");
SembrarMediciones20(carpetaRespaldo160, Progreso22());
File.WriteAllText(Path.Combine(carpetaRespaldo160, "mediciones_fisicas.json"), "[ dañado");
string estadoRespaldo160 = EstadoMediciones20(carpetaRespaldo160);
var medicionesRespaldo160 = NuevoMedicionController(carpetaRespaldo160);
var respaldo160 = new EstadisticasProgresoController(medicionesRespaldo160);
Comprobar(respaldo160.DatosRecuperadosDelRespaldo && Iguales22(respaldo160.ObtenerEstadisticas(1), resumen152) &&
          SonPuntos(respaldo160.ObtenerEvolucion(1, TipoIndicadorFisico.Cintura), 4, 2, 1, 3),
    "Con mediciones válidas del respaldo se calculan las estadísticas y la evolución, y se informa su procedencia");
Comprobar(!estadisticas152.DatosRecuperadosDelRespaldo, "Sin respaldos, el indicador es false");
Comprobar(EstadoMediciones20(carpetaRespaldo160) == estadoRespaldo160 && medicionesRespaldo160.ObtenerMediciones().Count == 7,
    "Las consultas con datos del respaldo no reparan, sustituyen ni modifican los archivos");
Comprobar(EstadoMediciones20(carpeta152) == estado152 && Archivos17(carpeta152) == "mediciones_fisicas.json|mediciones_fisicas.json.bak",
    "Las consultas de las secciones 152 a 160 no modificaron archivos, respaldos ni fechas, ni crearon otros archivos");
Comprobar(SonMediciones(mediciones152.ObtenerMediciones(1), 3, 1, 2, 4) && mediciones152.ObtenerMedicion(1, 3).PesoKg == 81m,
    "Invertir el orden para las estadísticas no altera el historial ni las mediciones");
Comprobar(mediciones152.RegistrarMedicion(1, new DatosMedicion(dia22.AddDays(8).AddHours(9), 80m, 170m)).Id == 8,
    "Las estadísticas no alteran el contador de identificadores de las mediciones");
Comprobar(!File.Exists(Path.Combine(rutaReal, "estadisticas_progreso.json")) && !File.Exists(Path.Combine(rutaReal, "mediciones_fisicas.json")),
    "Las pruebas no crean estadisticas_progreso.json ni mediciones en la carpeta real");

// ===================== Etapa 2: UsuarioController con carpeta independiente =====================
// Datos ficticios en una carpeta única de %TEMP%. Los datos reales solo se leen para comparar sus huellas.
string carpeta23 = Path.Combine(Path.GetTempPath(), "BuddyPruebas-" + Guid.NewGuid().ToString("N"));
string carpetaReal23 = Path.GetFullPath(rutaReal) + Path.DirectorySeparatorChar;
DateTime nacimiento23 = Fecha(1995, 1, 1);
string EstadoReal23() => string.Join("|", Directory.GetFiles(rutaReal).Order(StringComparer.Ordinal)
    .Select(ruta => Path.GetFileName(ruta) + ":" + Huella(ruta)));
UsuarioRepository NuevoUsuarioRepository23(string ruta)
{
    // Barreras de seguridad: si algo falla, la ejecución se detiene antes de escribir.
    if ((Path.GetFullPath(ruta) + Path.DirectorySeparatorChar).StartsWith(carpetaReal23, StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Las pruebas de usuarios no pueden utilizar la carpeta real.");
    var repositorio = new UsuarioRepository(ruta);
    if (!Directory.Exists(ruta))
        throw new InvalidOperationException("UsuarioRepository no está utilizando la carpeta indicada.");
    return repositorio;
}
UsuarioController NuevoUsuarioController23(string ruta) => new(NuevoUsuarioRepository23(ruta));
Usuario RegistrarUsuario23(UsuarioController c, string nombreUsuario, string correo, string nombre = "Persona Ficticia") =>
    c.RegistrarUsuario(nombre, nombreUsuario, nacimiento23, 60m, 1.65m, correo);
string estadoReal23 = EstadoReal23();

Console.WriteLine("161. Aislamiento de los datos de usuarios (etapa 2)");
Comprobar(!(carpeta23 + Path.DirectorySeparatorChar).StartsWith(carpetaReal23, StringComparison.OrdinalIgnoreCase),
    "La carpeta temporal de usuarios no es la carpeta real");
Comprobar(LanzaNulo18(() => new UsuarioController(null!)), "El constructor rechaza un repositorio nulo");
void ComprobarAislamiento23()
{
    // Arrange
    string carpetaA = Path.Combine(carpeta23, "aislamiento-a");
    string carpetaB = Path.Combine(carpeta23, "aislamiento-b");
    var controladorA = NuevoUsuarioController23(carpetaA);
    var controladorB = NuevoUsuarioController23(carpetaB);
    Comprobar(controladorA.ObtenerUsuarios().Count == 0 && Directory.GetFiles(carpetaA).Length == 0,
        "Una carpeta nueva comienza sin usuarios y sin archivos");

    // Act
    RegistrarUsuario23(controladorA, "ficticio.a", "a@ejemplo.com");

    // Assert
    Comprobar(Directory.GetFiles(carpetaA).Select(Path.GetFileName).SequenceEqual(new[] { "usuarios.json" }),
        "El primer registro crea únicamente usuarios.json en la carpeta indicada");
    Comprobar(controladorB.ObtenerUsuarios().Count == 0 && Directory.GetFiles(carpetaB).Length == 0 &&
              NuevoUsuarioController23(carpetaB).ObtenerUsuarios().Count == 0,
        "Dos carpetas distintas no comparten usuarios");
}
ComprobarAislamiento23();

Console.WriteLine("162. Registro y actualización de usuarios");
void ComprobarRegistro23()
{
    // Arrange
    var controladorUsuarios = NuevoUsuarioController23(Path.Combine(carpeta23, "registro"));

    // Act
    Usuario registrado = RegistrarUsuario23(controladorUsuarios, "  ficticia.uno  ", "  uno@ejemplo.com  ", "  Persona Uno  ");

    // Assert
    Comprobar(registrado.Id == 1 && registrado.Nombre == "Persona Uno" && registrado.NombreUsuario == "ficticia.uno" &&
              registrado.CorreoElectronico == "uno@ejemplo.com",
        "El registro asigna el ID 1 y elimina los espacios sobrantes");
}
ComprobarRegistro23();

void ComprobarDuplicados23()
{
    // Arrange
    var controladorUsuarios = NuevoUsuarioController23(Path.Combine(carpeta23, "duplicados"));
    RegistrarUsuario23(controladorUsuarios, "ficticia.uno", "uno@ejemplo.com");

    // Act y Assert
    DebeFallar(() => RegistrarUsuario23(controladorUsuarios, "FICTICIA.UNO", "otro@ejemplo.com"),
        "nombre de usuario ya está registrado", "Nombre de usuario duplicado, sin distinguir mayúsculas");
    DebeFallar(() => RegistrarUsuario23(controladorUsuarios, "otro", "UNO@EJEMPLO.COM"),
        "correo electrónico ya está registrado", "Correo duplicado, sin distinguir mayúsculas");
}
ComprobarDuplicados23();

void ComprobarCuentasExternas23()
{
    // Arrange
    var controladorUsuarios = NuevoUsuarioController23(Path.Combine(carpeta23, "externas"));
    controladorUsuarios.ConfigurarCuentasExternas(new UsuariosFicticios(("entrenador.ficticio", "entrenador@ejemplo.com")));

    // Act y Assert
    DebeFallar(() => RegistrarUsuario23(controladorUsuarios, "entrenador.ficticio", "nuevo@ejemplo.com"),
        "nombre de usuario ya está registrado", "Un usuario no puede usar el nombre de una cuenta externa");
}
ComprobarCuentasExternas23();

void ComprobarActualizacion23()
{
    // Arrange
    var controladorUsuarios = NuevoUsuarioController23(Path.Combine(carpeta23, "actualizacion"));
    RegistrarUsuario23(controladorUsuarios, "ficticia.uno", "uno@ejemplo.com");
    RegistrarUsuario23(controladorUsuarios, "ficticio.dos", "dos@ejemplo.com");

    // Act
    controladorUsuarios.ActualizarUsuario(1, "Nombre Nuevo", "ficticia.uno", nacimiento23, 62.5m, 1.66m, "nuevo@ejemplo.com");

    // Assert
    List<Usuario> usuarios = controladorUsuarios.ObtenerUsuarios();
    Comprobar(usuarios.Select(u => u.Id).SequenceEqual(new[] { 1, 2 }) && usuarios[0].Nombre == "Nombre Nuevo" &&
              usuarios[0].PesoKg == 62.5m && usuarios[0].AlturaMetros == 1.66m && usuarios[0].CorreoElectronico == "nuevo@ejemplo.com" &&
              usuarios[1].NombreUsuario == "ficticio.dos",
        "La actualización cambia solo al usuario indicado y conserva su ID");
    DebeFallar(() => controladorUsuarios.ActualizarUsuario(99, "Nadie", "nadie", nacimiento23, 60m, 1.65m, "nadie@ejemplo.com"),
        "El usuario no existe", "No se puede actualizar un usuario inexistente");
}
ComprobarActualizacion23();

Console.WriteLine("163. Persistencia, fallos de guardado y respaldo de usuarios");
void ComprobarReinicio23()
{
    // Arrange
    string carpetaReinicio = Path.Combine(carpeta23, "reinicio");
    var original = NuevoUsuarioController23(carpetaReinicio);
    RegistrarUsuario23(original, "ficticia.uno", "uno@ejemplo.com");
    original.ActualizarUsuario(1, "Nombre Guardado", "ficticia.uno", nacimiento23, 61m, 1.65m, "uno@ejemplo.com");

    // Act
    var reiniciado = NuevoUsuarioController23(carpetaReinicio);

    // Assert
    Comprobar(reiniciado.ObtenerUsuarios().Single().Nombre == "Nombre Guardado" &&
              RegistrarUsuario23(reiniciado, "ficticio.dos", "dos@ejemplo.com").Id == 2,
        "Al reiniciar se conservan los usuarios y continúa la numeración");
}
ComprobarReinicio23();

void ComprobarFalloDeGuardado23()
{
    // Arrange
    string carpetaFallo = Path.Combine(carpeta23, "fallo");
    string archivoFallo = Path.Combine(carpetaFallo, "usuarios.json");
    var controladorUsuarios = NuevoUsuarioController23(carpetaFallo);
    RegistrarUsuario23(controladorUsuarios, "ficticia.uno", "uno@ejemplo.com");
    string huellaAntes = Huella(archivoFallo);
    bool fallaRegistro = false, fallaActualizacion = false;

    // Act
    ConArchivoBloqueado16(archivoFallo, () =>
    {
        fallaRegistro = FallaAlmacenamiento18(() => RegistrarUsuario23(controladorUsuarios, "ficticio.dos", "dos@ejemplo.com"));
        fallaActualizacion = FallaAlmacenamiento18(() => controladorUsuarios.ActualizarUsuario(
            1, "No Guardado", "ficticia.uno", nacimiento23, 60m, 1.65m, "uno@ejemplo.com"));
    });

    // Assert
    Comprobar(fallaRegistro && fallaActualizacion && Huella(archivoFallo) == huellaAntes &&
              controladorUsuarios.ObtenerUsuarios().Single().Nombre == "Persona Ficticia",
        "Si falla el guardado, la memoria y el archivo conservan los datos anteriores");
    Comprobar(RegistrarUsuario23(controladorUsuarios, "ficticio.dos", "dos@ejemplo.com").Id == 2,
        "Un registro fallido no consume el identificador");
}
ComprobarFalloDeGuardado23();

void ComprobarRespaldo23()
{
    // Arrange: el segundo guardado crea el respaldo con el primer usuario.
    string carpetaRespaldo = Path.Combine(carpeta23, "respaldo");
    var original = NuevoUsuarioController23(carpetaRespaldo);
    RegistrarUsuario23(original, "ficticia.uno", "uno@ejemplo.com");
    RegistrarUsuario23(original, "ficticio.dos", "dos@ejemplo.com");
    File.WriteAllText(Path.Combine(carpetaRespaldo, "usuarios.json"), "[ dañado");

    // Act
    UsuarioRepository repositorioRespaldo = NuevoUsuarioRepository23(carpetaRespaldo);
    var recuperado = new UsuarioController(repositorioRespaldo);

    // Assert
    Comprobar(repositorioRespaldo.DatosRecuperadosDelRespaldo && recuperado.ObtenerUsuarios().Single().NombreUsuario == "ficticia.uno",
        "Con el archivo principal dañado se recuperan los usuarios del respaldo");
    DebeFallarOperacion(() => RegistrarUsuario23(recuperado, "ficticio.tres", "tres@ejemplo.com"),
        "copia de respaldo", "Con datos del respaldo se bloquea el registro");
    Comprobar(recuperado.ObtenerUsuarios().Count == 1, "El registro bloqueado no queda en memoria");
}
ComprobarRespaldo23();

Directory.Delete(carpeta23, recursive: true);
Comprobar(!Directory.Exists(carpeta23) && EstadoReal23() == estadoReal23,
    "Se elimina la carpeta temporal y los archivos reales conservan sus nombres y huellas");

Directory.Delete(carpeta, recursive: true);

Console.WriteLine();
Console.WriteLine($"Resultado: {aprobadas} aprobadas, {fallidas} fallidas.");
return fallidas == 0 ? 0 : 1;

// Implementaciones ficticias que usan las comprobaciones anteriores.
namespace PruebasConsola
{
    sealed class AsignacionesFicticias : IAsignacionesRutina
    {
        public List<AsignacionRutina> Asignaciones { get; } = new();
        public List<AsignacionRutina> ObtenerAsignacionesPorRutina(int idRutina) =>
            Asignaciones.Where(a => a.IdRutina == idRutina).ToList();
    }

    sealed class AsignacionesConError : IAsignacionesRutina
    {
        public List<AsignacionRutina> ObtenerAsignacionesPorRutina(int idRutina) =>
            throw new IOException("El archivo de asignaciones no está disponible.");
    }

    sealed class AsignacionesSinResultado : IAsignacionesRutina
    {
        public List<AsignacionRutina> ObtenerAsignacionesPorRutina(int idRutina) => null!;
    }

    sealed class UsuariosFicticios : ICuentasRegistradas
    {
        private readonly (string Usuario, string Correo)[] cuentas;
        public UsuariosFicticios(params (string, string)[] cuentas) => this.cuentas = cuentas;
        public bool ExisteNombreUsuario(string nombreUsuario) =>
            cuentas.Any(c => c.Usuario.Equals(nombreUsuario?.Trim(), StringComparison.OrdinalIgnoreCase));
        public bool ExisteCorreo(string correoElectronico) =>
            cuentas.Any(c => c.Correo.Equals(correoElectronico?.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
