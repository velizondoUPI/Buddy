using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Buddy.Importacion;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Importa la carga inicial de socios y entrenadores desde archivos CSV.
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

        /// <summary>Motivo de la fila que no se pudo guardar cuando se interrumpe la importación.</summary>
        public const string MotivoErrorDeGuardado = "No se pudo guardar el registro por un error al guardar los datos.";

        private const string ColumnaNombreUsuario = "nombre_usuario";
        private const string ColumnaCorreo = "correo";
        private const string ColumnaIdentificacion = "identificacion";
        private const string ColumnaFechaNacimiento = "fecha_nacimiento";
        private const string ColumnaNombre = "nombre";

        private readonly CuentaController cuentas;
        private readonly UsuarioController usuarios;
        private readonly EntrenadorController entrenadores;

        /// <summary>
        /// Inicializa el controlador con los controladores que verifican la sesión y registran los datos.
        /// </summary>
        /// <exception cref="ArgumentNullException">Alguno de los controladores es null.</exception>
        public CargaInicialController(CuentaController cuentas, UsuarioController usuarios, EntrenadorController entrenadores)
        {
            this.cuentas = cuentas ?? throw new ArgumentNullException(nameof(cuentas));
            this.usuarios = usuarios ?? throw new ArgumentNullException(nameof(usuarios));
            this.entrenadores = entrenadores ?? throw new ArgumentNullException(nameof(entrenadores));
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

            return Importar(archivo, fila => LeerUsuario(fila, duplicados), RegistrarUsuario);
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
                fila => LeerEntrenador(fila, duplicados),
                datos => RegistrarEntrenador(datos, contrasenaInicial));
        }

        // ===================== Proceso común =====================

        private static ResultadoImportacion Importar<T>(ArchivoCsv archivo, Func<FilaCsv, T> leer, Action<T> registrar)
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
                    resultado.AgregarRechazado(fila.Linea, Identificador(fila), Motivo(ex));
                }
            }

            // Después se registran en orden; cada registro se guarda por separado.
            for (int i = 0; i < leidas.Count; i++)
            {
                FilaCsv fila = leidas[i].Fila;
                try
                {
                    registrar(leidas[i].Datos);
                    resultado.AgregarImportado(fila.Linea, Identificador(fila));
                }
                catch (ArgumentException ex)
                {
                    resultado.AgregarRechazado(fila.Linea, Identificador(fila), Motivo(ex));
                }
                catch (Exception ex) when (EsErrorDeGuardado(ex))
                {
                    resultado.AgregarRechazado(fila.Linea, Identificador(fila), MotivoErrorDeGuardado);
                    foreach ((FilaCsv pendiente, _) in leidas.Skip(i + 1))
                        resultado.AgregarRechazado(pendiente.Linea, Identificador(pendiente),
                            $"No se procesó porque la importación se detuvo en la línea {fila.Linea}.");

                    throw new ImportacionInterrumpidaException(resultado, fila.Linea, ex);
                }
            }

            return resultado;
        }

        private static bool EsErrorDeGuardado(Exception ex) =>
            ex is IOException or UnauthorizedAccessException or InvalidOperationException;

        private static string Identificador(FilaCsv fila) =>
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
    }
}
