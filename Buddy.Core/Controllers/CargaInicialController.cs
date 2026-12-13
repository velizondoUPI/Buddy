using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Buddy.Importacion;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Importa la carga inicial de socios, entrenadores y rutinas desde archivos CSV.
    /// </summary>
    /// <remarks>
    /// <para>Solo puede usarlo un administrador activo. Cada importación sigue estos pasos:</para>
    /// <list type="number">
    /// <item>Verifica la estructura del archivo con <see cref="LectorCsv"/>. Un error de estructura rechaza el
    /// archivo completo y no guarda nada.</item>
    /// <item>Lee cada fila con <see cref="CamposCsv"/> y rechaza las que tienen datos con formato incorrecto o
    /// repiten un nombre de usuario, correo o identificación de una fila anterior del archivo. En este paso
    /// no se guarda nada.</item>
    /// <item>Registra las filas restantes, en orden, con los mismos métodos que usan las pantallas de registro
    /// (<see cref="UsuarioController.RegistrarUsuario"/> y <see cref="EntrenadorController.RegistrarEntrenador"/>),
    /// que aplican todas las reglas de negocio y rechazan los duplicados contra los registros existentes de
    /// cualquier rol. Una fila que no cumple una regla se rechaza sin afectar a las demás.</item>
    /// </list>
    /// <para>
    /// Nunca modifica ni reemplaza registros existentes. Si un error de guardado interrumpe el tercer paso, lanza
    /// <see cref="ImportacionInterrumpidaException"/> con el resumen de lo que sí se importó.
    /// </para>
    /// </remarks>
    public class CargaInicialController
    {
        /// <summary>Columnas del archivo de socios.</summary>
        public static IReadOnlyList<string> ColumnasUsuarios { get; } = Array.AsReadOnly(
            ["nombre", "nombre_usuario", "fecha_nacimiento", "peso_kg", "altura_m", "correo"]);

        /// <summary>Columnas del archivo de entrenadores. No incluye contraseñas.</summary>
        public static IReadOnlyList<string> ColumnasEntrenadores { get; } = Array.AsReadOnly(
            ["identificacion", "nombre", "primer_apellido", "segundo_apellido", "fecha_nacimiento", "correo",
             "nombre_usuario", "telefono", "tipo", "especialidad", "certificaciones", "anios_experiencia"]);

        /// <summary>
        /// Columnas del archivo de rutinas. La clave identifica la rutina dentro de los dos archivos y el
        /// entrenador se indica con su nombre de usuario.
        /// </summary>
        public static IReadOnlyList<string> ColumnasRutinas { get; } = Array.AsReadOnly(
            ["clave", "entrenador", "nombre", "objetivo", "dificultad", "descripcion", "duracion_minutos"]);

        /// <summary>
        /// Columnas del archivo de ejercicios de las rutinas. Los días de cada rutina son los días de sus ejercicios.
        /// </summary>
        public static IReadOnlyList<string> ColumnasEjerciciosRutina { get; } = Array.AsReadOnly(
            ["clave_rutina", "dia", "orden", "ejercicio", "series", "repeticiones", "descanso_segundos", "peso_kg", "indicaciones"]);

        /// <summary>Motivo de la fila que no se pudo guardar cuando se interrumpe la importación.</summary>
        public const string MotivoErrorDeGuardado = "No se pudo guardar el registro por un error al guardar los datos.";

        /// <summary>Motivo de un ejercicio cuya clave no corresponde a ninguna rutina del archivo de rutinas.</summary>
        public const string MotivoEjercicioSinRutina = "la clave no corresponde a ninguna rutina del archivo de rutinas.";

        private const string ColumnaNombreUsuario = "nombre_usuario";
        private const string ColumnaCorreo = "correo";
        private const string ColumnaIdentificacion = "identificacion";
        private const string ColumnaFechaNacimiento = "fecha_nacimiento";
        private const string ColumnaNombre = "nombre";
        private const string ColumnaClave = "clave";
        private const string ColumnaClaveRutina = "clave_rutina";

        private readonly CuentaController cuentas;
        private readonly UsuarioController usuarios;
        private readonly EntrenadorController entrenadores;
        private readonly RutinaController rutinas;
        private readonly CatalogoEjerciciosController catalogo;

        /// <summary>
        /// Inicializa el controlador con los controladores que verifican la sesión y registran los datos.
        /// </summary>
        /// <exception cref="ArgumentNullException">Alguno de los controladores es null.</exception>
        public CargaInicialController(
            CuentaController cuentas,
            UsuarioController usuarios,
            EntrenadorController entrenadores,
            RutinaController rutinas,
            CatalogoEjerciciosController catalogo)
        {
            this.cuentas = cuentas ?? throw new ArgumentNullException(nameof(cuentas));
            this.usuarios = usuarios ?? throw new ArgumentNullException(nameof(usuarios));
            this.entrenadores = entrenadores ?? throw new ArgumentNullException(nameof(entrenadores));
            this.rutinas = rutinas ?? throw new ArgumentNullException(nameof(rutinas));
            this.catalogo = catalogo ?? throw new ArgumentNullException(nameof(catalogo));
        }

        /// <summary>
        /// Importa socios desde un archivo CSV con las columnas de <see cref="ColumnasUsuarios"/>.
        /// Los socios importados quedan sin cuenta de acceso, igual que al registrarlos desde la pantalla.
        /// </summary>
        /// <param name="administrador">Sesión de quien realiza la importación.</param>
        /// <param name="contenido">Bytes del archivo CSV.</param>
        /// <returns>Los registros importados y los rechazados, con la línea y el motivo.</returns>
        /// <exception cref="ArgumentNullException">La sesión o el contenido son null.</exception>
        /// <exception cref="UnauthorizedAccessException">Quien importa no es un administrador activo.</exception>
        /// <exception cref="InvalidOperationException">
        /// Los socios se recuperaron desde una copia de respaldo; no se importa nada.
        /// </exception>
        /// <exception cref="ArgumentException">El archivo tiene un error de estructura; no se importa nada.</exception>
        /// <exception cref="ImportacionInterrumpidaException">Un error de guardado detuvo la importación.</exception>
        public ResultadoImportacion ImportarUsuarios(SesionIniciada administrador, byte[] contenido)
        {
            VerificarAdministrador(administrador);
            VerificarRespaldo(usuarios.DatosRecuperadosDelRespaldo, "Los socios fueron recuperados");

            ArchivoCsv archivo = LectorCsv.Leer(contenido, ColumnasUsuarios);
            ControlDuplicados duplicados = new();

            return Importar(archivo, IdentificadorPersona, fila => LeerUsuario(fila, duplicados), RegistrarUsuario);
        }

        /// <summary>
        /// Importa entrenadores desde un archivo CSV con las columnas de <see cref="ColumnasEntrenadores"/>.
        /// Todos reciben la contraseña inicial indicada, guardada con un hash y una sal propios de cada cuenta.
        /// </summary>
        /// <param name="administrador">Sesión de quien realiza la importación.</param>
        /// <param name="contenido">Bytes del archivo CSV.</param>
        /// <param name="contrasenaInicial">
        /// Contraseña inicial de los entrenadores importados. No se guarda ni se muestra; cada entrenador
        /// debería cambiarla después.
        /// </param>
        /// <param name="confirmacion">Confirmación de la contraseña inicial.</param>
        /// <returns>Los registros importados y los rechazados, con la línea y el motivo.</returns>
        /// <exception cref="ArgumentNullException">La sesión o el contenido son null.</exception>
        /// <exception cref="UnauthorizedAccessException">Quien importa no es un administrador activo.</exception>
        /// <exception cref="InvalidOperationException">
        /// Los entrenadores se recuperaron desde una copia de respaldo; no se importa nada.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// La contraseña inicial no es válida o el archivo tiene un error de estructura; no se importa nada.
        /// </exception>
        /// <exception cref="ImportacionInterrumpidaException">Un error de guardado detuvo la importación.</exception>
        public ResultadoImportacion ImportarEntrenadores(
            SesionIniciada administrador, byte[] contenido, string contrasenaInicial, string confirmacion)
        {
            VerificarAdministrador(administrador);
            VerificarRespaldo(entrenadores.DatosRecuperadosDelRespaldo, "Los entrenadores fueron recuperados");
            EntrenadorController.ValidarContrasenaNueva(contrasenaInicial, confirmacion);

            ArchivoCsv archivo = LectorCsv.Leer(contenido, ColumnasEntrenadores);
            ControlDuplicados duplicados = new();

            return Importar(
                archivo,
                IdentificadorPersona,
                fila => LeerEntrenador(fila, duplicados),
                datos => RegistrarEntrenador(datos, contrasenaInicial));
        }

        /// <summary>
        /// Importa rutinas desde dos archivos CSV: uno con los datos generales (<see cref="ColumnasRutinas"/>) y otro
        /// con sus ejercicios (<see cref="ColumnasEjerciciosRutina"/>), unidos por la clave de la rutina.
        /// Cada rutina se crea con <see cref="RutinaController.CrearRutina"/>, como desde la pantalla de rutinas.
        /// </summary>
        /// <remarks>
        /// La unidad que se importa o se rechaza es la rutina completa, con todos sus ejercicios. Se rechaza si el
        /// entrenador no existe o no es un entrenador personal activo, si algún ejercicio tiene un error o no está
        /// activo en el catálogo, o si su entrenador ya tiene una rutina activa con un nombre equivalente.
        /// Los ejercicios cuya clave no corresponde a ninguna rutina del archivo se informan como rechazados.
        /// </remarks>
        /// <param name="administrador">Sesión de quien realiza la importación.</param>
        /// <param name="contenidoRutinas">Bytes del archivo CSV de rutinas.</param>
        /// <param name="contenidoEjercicios">Bytes del archivo CSV de ejercicios.</param>
        /// <returns>Las rutinas importadas y los registros rechazados, con la línea y el motivo.</returns>
        /// <exception cref="ArgumentNullException">La sesión o algún contenido son null.</exception>
        /// <exception cref="UnauthorizedAccessException">Quien importa no es un administrador activo.</exception>
        /// <exception cref="InvalidOperationException">
        /// Los entrenadores, las rutinas o el catálogo se recuperaron desde una copia de respaldo; no se importa nada.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Alguno de los archivos tiene un error de estructura; no se importa nada.
        /// </exception>
        /// <exception cref="ImportacionInterrumpidaException">Un error de guardado detuvo la importación.</exception>
        public ResultadoImportacion ImportarRutinas(
            SesionIniciada administrador, byte[] contenidoRutinas, byte[] contenidoEjercicios)
        {
            VerificarAdministrador(administrador);
            VerificarRespaldo(entrenadores.DatosRecuperadosDelRespaldo, "Los entrenadores fueron recuperados");
            VerificarRespaldo(rutinas.DatosRecuperadosDelRespaldo, "Las rutinas fueron recuperadas");
            VerificarRespaldo(catalogo.DatosRecuperadosDelRespaldo, "Los ejercicios del catálogo fueron recuperados");

            ArchivoCsv archivoRutinas = LeerArchivo(contenidoRutinas, ColumnasRutinas, "rutinas");
            ArchivoCsv archivoEjercicios = LeerArchivo(contenidoEjercicios, ColumnasEjerciciosRutina, "ejercicios");

            // Una fila de ejercicios mal formada no se puede asociar a su rutina: se rechazan ambos archivos
            // para no importar una rutina incompleta.
            RegistroRechazado? malFormada = archivoEjercicios.FilasRechazadas.FirstOrDefault();
            if (malFormada != null)
                throw new ArgumentException($"Archivo de ejercicios, línea {malFormada.Linea}: {malFormada.Motivo}");

            ILookup<string, FilaCsv> ejerciciosPorClave = archivoEjercicios.Filas.ToLookup(
                f => f.Valor(ColumnaClaveRutina).Trim(), StringComparer.OrdinalIgnoreCase);
            HashSet<string> claves = archivoRutinas.Filas
                .Select(f => f.Valor(ColumnaClave).Trim())
                .Where(c => c.Length > 0)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            ControlDuplicados duplicados = new();

            ResultadoImportacion resultado = Importar(
                archivoRutinas,
                fila => fila.Valor(ColumnaClave).Trim(),
                fila => LeerRutina(fila, ejerciciosPorClave, duplicados),
                RegistrarRutina);

            // Sus líneas son del archivo de ejercicios; el motivo lo indica para no confundirlas con las de rutinas.
            foreach (FilaCsv huerfana in archivoEjercicios.Filas.Where(f => !claves.Contains(f.Valor(ColumnaClaveRutina).Trim())))
                resultado.AgregarRechazado(huerfana.Linea, huerfana.Valor(ColumnaClaveRutina).Trim(),
                    $"Archivo de ejercicios, línea {huerfana.Linea}: {MotivoEjercicioSinRutina}");

            return resultado;
        }

        // ===================== Proceso común =====================

        private static ArchivoCsv LeerArchivo(byte[] contenido, IReadOnlyList<string> columnas, string nombre)
        {
            try
            {
                return LectorCsv.Leer(contenido, columnas);
            }
            catch (ArgumentException ex) when (ex is not ArgumentNullException)
            {
                throw new ArgumentException($"Archivo de {nombre}: {ex.Message}", ex);
            }
        }

        private static ResultadoImportacion Importar<T>(
            ArchivoCsv archivo, Func<FilaCsv, string> identificador, Func<FilaCsv, T> leer, Action<T> registrar)
        {
            ResultadoImportacion resultado = new();
            resultado.AgregarRechazados(archivo.FilasRechazadas);

            // Primero se leen todas las filas, sin guardar nada.
            List<(FilaCsv Fila, T Datos)> leidas = new();
            foreach (FilaCsv fila in archivo.Filas)
            {
                try
                {
                    leidas.Add((fila, leer(fila)));
                }
                catch (ArgumentException ex)
                {
                    resultado.AgregarRechazado(fila.Linea, identificador(fila), Motivo(ex));
                }
            }

            // Después se registran en orden; cada registro se guarda por separado.
            for (int i = 0; i < leidas.Count; i++)
            {
                FilaCsv fila = leidas[i].Fila;
                try
                {
                    registrar(leidas[i].Datos);
                    resultado.AgregarImportado(fila.Linea, identificador(fila));
                }
                catch (ArgumentException ex)
                {
                    resultado.AgregarRechazado(fila.Linea, identificador(fila), Motivo(ex));
                }
                catch (Exception ex) when (EsErrorDeGuardado(ex))
                {
                    resultado.AgregarRechazado(fila.Linea, identificador(fila), MotivoErrorDeGuardado);
                    foreach ((FilaCsv pendiente, _) in leidas.Skip(i + 1))
                        resultado.AgregarRechazado(pendiente.Linea, identificador(pendiente),
                            $"No se procesó porque la importación se detuvo en la línea {fila.Linea}.");

                    throw new ImportacionInterrumpidaException(resultado, fila.Linea, ex);
                }
            }

            return resultado;
        }

        private static bool EsErrorDeGuardado(Exception ex) =>
            ex is IOException or UnauthorizedAccessException or InvalidOperationException;

        private static string IdentificadorPersona(FilaCsv fila) =>
            CamposCsv.TextoOpcional(fila, ColumnaNombreUsuario) ?? string.Empty;

        // Los modelos indican a veces el parámetro inválido; ese detalle técnico no forma parte del motivo.
        private static string Motivo(ArgumentException ex)
        {
            if (ex.ParamName == null)
                return ex.Message;

            string detalleTecnico = new ArgumentException(string.Empty, ex.ParamName).Message;
            return ex.Message.EndsWith(detalleTecnico, StringComparison.Ordinal)
                ? ex.Message[..^detalleTecnico.Length]
                : ex.Message;
        }

        private void VerificarAdministrador(SesionIniciada sesion)
        {
            ArgumentNullException.ThrowIfNull(sesion);

            if (sesion.Rol != RolAcceso.Administrador || !cuentas.EstaActiva(sesion))
                throw new UnauthorizedAccessException(CuentaController.MensajeSinPermiso);
        }

        private static void VerificarRespaldo(bool recuperados, string registros)
        {
            if (recuperados)
                throw new InvalidOperationException(
                    $"{registros} desde una copia de respaldo. Por seguridad, no se permite importar " +
                    "registros hasta revisar y restaurar el archivo principal.");
        }

        // ===================== Socios =====================

        private sealed record DatosUsuario(
            string Nombre, string NombreUsuario, DateTime FechaNacimiento, decimal PesoKg, decimal AlturaMetros, string Correo);

        private static DatosUsuario LeerUsuario(FilaCsv fila, ControlDuplicados duplicados)
        {
            DatosUsuario datos = new(
                CamposCsv.Texto(fila, ColumnaNombre),
                CamposCsv.Texto(fila, ColumnaNombreUsuario),
                CamposCsv.Fecha(fila, ColumnaFechaNacimiento),
                CamposCsv.Decimal(fila, "peso_kg"),
                CamposCsv.Decimal(fila, "altura_m"),
                CamposCsv.Texto(fila, ColumnaCorreo));

            duplicados.Verificar(fila.Linea, (ColumnaNombreUsuario, datos.NombreUsuario), (ColumnaCorreo, datos.Correo));
            return datos;
        }

        private void RegistrarUsuario(DatosUsuario datos) =>
            usuarios.RegistrarUsuario(
                datos.Nombre, datos.NombreUsuario, datos.FechaNacimiento, datos.PesoKg, datos.AlturaMetros, datos.Correo);

        // ===================== Entrenadores =====================

        private sealed record DatosEntrenador(
            string Identificacion,
            string Nombre,
            string PrimerApellido,
            string? SegundoApellido,
            DateTime FechaNacimiento,
            string Correo,
            string NombreUsuario,
            string Telefono,
            TipoEntrenador Tipo,
            EspecialidadEntrenador Especialidad,
            string? Certificaciones,
            int AniosExperiencia);

        private static DatosEntrenador LeerEntrenador(FilaCsv fila, ControlDuplicados duplicados)
        {
            DatosEntrenador datos = new(
                CamposCsv.Texto(fila, ColumnaIdentificacion),
                CamposCsv.Texto(fila, ColumnaNombre),
                CamposCsv.Texto(fila, "primer_apellido"),
                CamposCsv.TextoOpcional(fila, "segundo_apellido"),
                CamposCsv.Fecha(fila, ColumnaFechaNacimiento),
                CamposCsv.Texto(fila, ColumnaCorreo),
                CamposCsv.Texto(fila, ColumnaNombreUsuario),
                CamposCsv.Texto(fila, "telefono"),
                CamposCsv.Enumerado<TipoEntrenador>(fila, "tipo"),
                CamposCsv.Enumerado<EspecialidadEntrenador>(fila, "especialidad"),
                CamposCsv.TextoOpcional(fila, "certificaciones"),
                CamposCsv.Entero(fila, "anios_experiencia"));

            duplicados.Verificar(
                fila.Linea,
                (ColumnaIdentificacion, EntrenadorController.NormalizarIdentificacion(datos.Identificacion)),
                (ColumnaNombreUsuario, datos.NombreUsuario),
                (ColumnaCorreo, datos.Correo));
            return datos;
        }

        private void RegistrarEntrenador(DatosEntrenador datos, string contrasenaInicial) =>
            entrenadores.RegistrarEntrenador(
                datos.Identificacion, datos.Nombre, datos.PrimerApellido, datos.SegundoApellido, datos.FechaNacimiento,
                datos.Correo, datos.NombreUsuario, datos.Telefono, contrasenaInicial, contrasenaInicial,
                datos.Tipo, datos.Especialidad, datos.Certificaciones, datos.AniosExperiencia);

        // ===================== Rutinas =====================

        private sealed record DatosRutina(
            string Entrenador,
            string Nombre,
            ObjetivoRutina Objetivo,
            NivelDificultad Dificultad,
            string Descripcion,
            int DuracionMinutos,
            List<DatosEjercicio> Ejercicios);

        private static DatosRutina LeerRutina(
            FilaCsv fila, ILookup<string, FilaCsv> ejerciciosPorClave, ControlDuplicados duplicados)
        {
            string clave = CamposCsv.Texto(fila, ColumnaClave);
            DatosRutina datos = new(
                CamposCsv.Texto(fila, "entrenador"),
                CamposCsv.Texto(fila, ColumnaNombre),
                CamposCsv.Enumerado<ObjetivoRutina>(fila, "objetivo"),
                CamposCsv.Enumerado<NivelDificultad>(fila, "dificultad"),
                CamposCsv.Texto(fila, "descripcion"),
                CamposCsv.Entero(fila, "duracion_minutos"),
                ejerciciosPorClave[clave].Select(LeerEjercicio).OrderBy(e => e.Dia).ThenBy(e => e.Orden).ToList());

            if (datos.Ejercicios.Count == 0)
                throw new ArgumentException("La rutina no tiene ejercicios en el archivo de ejercicios.");

            duplicados.Verificar(
                fila.Linea,
                (ColumnaClave, clave),
                ("entrenador y nombre", $"{datos.Entrenador}|{datos.Nombre}"));
            return datos;
        }

        // La descripción se toma del catálogo al registrar la rutina.
        private static DatosEjercicio LeerEjercicio(FilaCsv fila)
        {
            try
            {
                return new DatosEjercicio(
                    CamposCsv.Texto(fila, "ejercicio"),
                    string.Empty,
                    CamposCsv.Enumerado<DiaSemana>(fila, "dia"),
                    CamposCsv.Entero(fila, "orden"),
                    CamposCsv.Entero(fila, "series"),
                    CamposCsv.Entero(fila, "repeticiones"),
                    CamposCsv.Entero(fila, "descanso_segundos"),
                    CamposCsv.DecimalOpcional(fila, "peso_kg"),
                    CamposCsv.TextoOpcional(fila, "indicaciones"));
            }
            catch (ArgumentException ex)
            {
                throw new ArgumentException($"Archivo de ejercicios, línea {fila.Linea}: {ex.Message}", ex);
            }
        }

        // Usa las mismas reglas que la pantalla de rutinas: el catálogo comprueba los ejercicios y
        // RutinaController valida al entrenador, los datos generales, los días y cada ejercicio.
        private void RegistrarRutina(DatosRutina datos)
        {
            Entrenador creador = entrenadores.ObtenerEntrenadores().FirstOrDefault(
                    e => string.Equals(e.NombreUsuario, datos.Entrenador, StringComparison.OrdinalIgnoreCase))
                ?? throw new ArgumentException($"No existe un entrenador con el nombre de usuario \"{datos.Entrenador}\".");

            if (rutinas.ObtenerRutinasDisponibles().Exists(r =>
                    r.IdEntrenadorCreador == creador.Id && CatalogoEjerciciosController.SonEquivalentes(r.Nombre, datos.Nombre)))
                throw new ArgumentException("El entrenador ya tiene una rutina activa con ese nombre.");

            List<EjercicioCatalogo> activos = catalogo.ObtenerEjercicios(EstadoEjercicio.Activo);
            List<DatosEjercicio> ejercicios = catalogo.PrepararSeleccion(
                datos.Ejercicios.Select(e => e with
                {
                    Descripcion = activos.Find(a => CatalogoEjerciciosController.SonEquivalentes(a.Nombre, e.Nombre))
                        ?.Descripcion ?? string.Empty
                }).ToList(),
                rutinaGuardada: null);

            rutinas.CrearRutina(
                creador.Id, datos.Nombre, datos.Objetivo, datos.Dificultad, datos.Descripcion, datos.DuracionMinutos,
                ejercicios.Select(e => e.Dia!.Value).Distinct(), ejercicios);
        }
    }
}
