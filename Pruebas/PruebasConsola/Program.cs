using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;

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

string carpeta = Path.Combine(
    AppContext.BaseDirectory, "datos-prueba", Guid.NewGuid().ToString("N"));
string rutaReal = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Buddy");

Comprobar(!carpeta.StartsWith(rutaReal, StringComparison.OrdinalIgnoreCase),
    $"La carpeta de prueba no es la carpeta real ({carpeta})");

var usuariosFicticios = new UsuariosFicticios(
    ("ana.user", "ana@correo.com"));

var controlador = new EntrenadorController(new EntrenadorRepository(carpeta), usuariosFicticios);

Entrenador Registrar(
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
        fecha ?? new DateTime(1990, 5, 20), correo, usuario, telefono,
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

Entrenador Actualizar(
    EntrenadorController c, int id,
    string nombre = "Ana María", string primerApellido = "Rojas", string? segundoApellido = "Lobo",
    DateTime? fecha = null, string correo = "ana.nueva@buddy.com", string usuario = "amaria",
    string telefono = "7777-6666",
    TipoEntrenador? tipo = TipoEntrenador.InstructorClasesGrupales,
    EspecialidadEntrenador? especialidad = EspecialidadEntrenador.Zumba,
    string? certificaciones = "Zumba Basic 1", int anios = 4) =>
    c.ActualizarEntrenador(id, nombre, primerApellido, segundoApellido,
        fecha ?? new DateTime(1992, 3, 10), correo, usuario, telefono,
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
Comprobar(act.FechaNacimiento == new DateTime(1992, 3, 10), "Fecha de nacimiento actualizada");
int edadEsperada = DateTime.Today.Year - 1992 - (new DateTime(1992, 3, 10) > DateTime.Today.AddYears(-(DateTime.Today.Year - 1992)) ? 1 : 0);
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
Entrenador NuevoEntrenador(int id, string usuario, TipoEntrenador tipo, EstadoCuenta estado) =>
    new Entrenador(id, $"ID-{id}", "Nombre", "Apellido", null, new DateTime(1990, 1, 1),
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

DatosEjercicio Ej(DiaSemana? dia, int orden, string nombre = "Sentadilla", string descripcion = "Espalda recta",
    int series = 4, int reps = 10, int descanso = 90, decimal? peso = null, string? indicaciones = null) =>
    new(nombre, descripcion, dia, orden, series, reps, descanso, peso, indicaciones);

List<DatosEjercicio> EjerciciosBase() => new()
{
    Ej(DiaSemana.Miercoles, 1, nombre: "Plancha", descripcion: "Abdomen firme", series: 3, reps: 1, descanso: 30),
    Ej(DiaSemana.Lunes, 2, nombre: "  Press banca ", descripcion: "Bajar controlado", peso: 40.5m, indicaciones: "Con asistencia"),
    Ej(DiaSemana.Lunes, 1, nombre: "Sentadilla", indicaciones: "  ")
};

Rutina Crear(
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
List<DatosEjercicio> ConCambio(int indice, DatosEjercicio cambio)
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
EjercicioRutina EjModelo(int id, DiaSemana dia) => new(id, $"Ejercicio {id}", "Descripción", dia, 1, 3, 10, 60, null, null);
Rutina RutinaModelo(int id, string nombre, EstadoRutina estado, params DiaSemana[] dias) =>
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
    [1] = new Usuario(1, "Ana Pérez", "anap", new DateTime(1995, 1, 1), 60m, 1.65m, "ana.p@correo.com"),
    [2] = new Usuario(2, "Luis Mora", "luism", new DateTime(1990, 6, 15), 80m, 1.80m, "luis@correo.com")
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
DateTime i0 = new DateTime(2026, 1, 10), f0 = new DateTime(2026, 1, 20);
Comprobar(AsignacionRutina.CalcularEstado(i0, f0, new DateTime(2026, 1, 9)) == EstadoAsignacion.Programada, "Antes del inicio: Programada");
Comprobar(AsignacionRutina.CalcularEstado(i0, f0, i0) == EstadoAsignacion.Activa, "El día de inicio: Activa");
Comprobar(AsignacionRutina.CalcularEstado(i0, f0, f0.AddHours(23)) == EstadoAsignacion.Activa, "El día de finalización: Activa");
Comprobar(AsignacionRutina.CalcularEstado(i0, f0, new DateTime(2026, 1, 21)) == EstadoAsignacion.Finalizada, "Después del fin: Finalizada");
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
Rutina RutinaConsulta(int id, string nombre, ObjetivoRutina objetivo, EstadoRutina estado = EstadoRutina.Activa) =>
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
int[] Ids(List<Rutina> lista) => lista.Select(r => r.Id).ToArray();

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

Directory.Delete(carpeta, recursive: true);

Console.WriteLine();
Console.WriteLine($"Resultado: {aprobadas} aprobadas, {fallidas} fallidas.");
return fallidas == 0 ? 0 : 1;

sealed class UsuariosFicticios : ICuentasRegistradas
{
    private readonly (string Usuario, string Correo)[] cuentas;
    public UsuariosFicticios(params (string, string)[] cuentas) => this.cuentas = cuentas;
    public bool ExisteNombreUsuario(string n) =>
        cuentas.Any(c => c.Usuario.Equals(n?.Trim(), StringComparison.OrdinalIgnoreCase));
    public bool ExisteCorreo(string c) =>
        cuentas.Any(x => x.Correo.Equals(c?.Trim(), StringComparison.OrdinalIgnoreCase));
}
