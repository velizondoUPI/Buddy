using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Text.RegularExpressions;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Controllers
{

    /// <summary>
    /// Inicializa el controlador de entrenadores utilizando
    /// un repositorio nuevo y el servicio de consulta de cuentas
    /// de usuarios proporcionado.
    /// </summary>
    /// <param name="cuentasUsuarios">
    /// Servicio utilizado para verificar nombres de usuario
    /// y correos electrónicos registrados en otras cuentas.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Se produce cuando el servicio de cuentas recibido es nulo.
    /// </exception>
    public class EntrenadorController : ICuentasRegistradas
    {
        public const int LongitudMinimaContrasena = 8;
        public const int LongitudMaximaIdentificacion = 20;

        // Límite de tiempo de las expresiones regulares, como protección ante entradas anómalas.
        private static readonly TimeSpan tiempoMaximoValidacion = TimeSpan.FromSeconds(1);

        private static readonly Regex formatoIdentificacion =
            new(@"^[A-Za-z0-9-]+$", RegexOptions.None, tiempoMaximoValidacion);


        private static readonly Regex formatoTelefono =
            new(@"^(\+506 ?)?([0-9]{4})-?([0-9]{4})$", RegexOptions.None, tiempoMaximoValidacion);

        private readonly List<Entrenador> entrenadores;
        private readonly EntrenadorRepository repositorio;

        
        private readonly ICuentasRegistradas cuentasUsuarios;

        private int siguienteId;

       
        private sealed record DatosPersonales(
            string Nombre,
            string PrimerApellido,
            string? SegundoApellido,
            DateTime FechaNacimiento,
            string CorreoElectronico,
            string NombreUsuario,
            string Telefono);

        
        private sealed record DatosProfesionales(
            TipoEntrenador Tipo,
            EspecialidadEntrenador Especialidad,
            string? Certificaciones,
            int AniosExperiencia);


        /// <summary>
        /// Inicializa el controlador de entrenadores con el repositorio
        /// y el servicio de cuentas proporcionados.
        /// Carga los entrenadores existentes y determina
        /// el siguiente identificador disponible.
        /// </summary>
        /// <param name="repositorio">
        /// Repositorio encargado de cargar y guardar los entrenadores.
        /// </param>
        /// <param name="cuentasUsuarios">
        /// Servicio utilizado para verificar nombres de usuario
        /// y correos electrónicos registrados en otras cuentas.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Se produce cuando el repositorio o el servicio
        /// de cuentas recibido es nulo.
        /// </exception>

        public EntrenadorController(ICuentasRegistradas cuentasUsuarios)
            : this(new EntrenadorRepository(), cuentasUsuarios)
        {
        }

        public EntrenadorController(
            EntrenadorRepository repositorio,
            ICuentasRegistradas cuentasUsuarios)
        {
            this.repositorio = repositorio
                ?? throw new ArgumentNullException(nameof(repositorio));
            this.cuentasUsuarios = cuentasUsuarios
                ?? throw new ArgumentNullException(nameof(cuentasUsuarios));

            
            entrenadores = repositorio.CargarEntrenadores();

           
            siguienteId = entrenadores.Count > 0
                ? entrenadores.Max(e => e.Id) + 1
                : 1;
        }

        /// <summary>
        /// Indica si los entrenadores se recuperaron desde la copia de respaldo.
        /// En ese caso el repositorio no permite guardar cambios.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo => repositorio.DatosRecuperadosDelRespaldo;






        /// <summary>
        /// Registra un nuevo entrenador en el sistema.
        /// Valida sus datos personales, profesionales y credenciales,
        /// comprueba que no existan cuentas duplicadas y guarda
        /// la información mediante el repositorio.
        /// </summary>
        /// <param name="identificacion">Identificación del entrenador.</param>
        /// <param name="nombre">Nombre del entrenador.</param>
        /// <param name="primerApellido">Primer apellido del entrenador.</param>
        /// <param name="segundoApellido">Segundo apellido opcional del entrenador.</param>
        /// <param name="fechaNacimiento">Fecha de nacimiento del entrenador.</param>
        /// <param name="correoElectronico">Correo electrónico del entrenador.</param>
        /// <param name="nombreUsuario">Nombre de usuario para acceder al sistema.</param>
        /// <param name="telefono">Número de teléfono del entrenador.</param>
        /// <param name="contrasena">Contraseña de acceso del entrenador.</param>
        /// <param name="confirmacionContrasena">Confirmación de la contraseña.</param>
        /// <param name="tipo">Tipo de entrenador seleccionado.</param>
        /// <param name="especialidad">Especialidad profesional del entrenador.</param>
        /// <param name="certificaciones">Certificaciones profesionales opcionales.</param>
        /// <param name="aniosExperiencia">Cantidad de años de experiencia.</param>
        /// <returns>
        /// El objeto Entrenador creado y registrado correctamente.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando los datos ingresados son inválidos,
        /// las contraseñas no cumplen los requisitos o existe
        /// una identificación, nombre de usuario o correo duplicado.
        /// </exception>
        public Entrenador RegistrarEntrenador(
            string identificacion,
            string nombre,
            string primerApellido,
            string? segundoApellido,
            DateTime fechaNacimiento,
            string correoElectronico,
            string nombreUsuario,
            string telefono,
            string contrasena,
            string confirmacionContrasena,
            TipoEntrenador? tipo,
            EspecialidadEntrenador? especialidad,
            string? certificaciones,
            int aniosExperiencia)
        {
            
            if (string.IsNullOrWhiteSpace(identificacion))
                throw new ArgumentException("Debe ingresar la identificación.");

            identificacion = identificacion.Trim();

            if (identificacion.Length > LongitudMaximaIdentificacion ||
                !formatoIdentificacion.IsMatch(identificacion))
                throw new ArgumentException(
                    "La identificación solo puede contener letras, números y " +
                    $"guiones, con un máximo de {LongitudMaximaIdentificacion} caracteres.");

            DatosPersonales personales = ValidarDatosPersonales(
                nombre, primerApellido, segundoApellido, fechaNacimiento,
                correoElectronico, nombreUsuario, telefono);

            ValidarContrasenaNueva(contrasena, confirmacionContrasena);

            DatosProfesionales profesionales = ValidarDatosProfesionales(
                tipo, especialidad, certificaciones, aniosExperiencia);

            
            string identificacionNormalizada = NormalizarIdentificacion(identificacion);

            if (entrenadores.Any(e =>
                NormalizarIdentificacion(e.Identificacion) == identificacionNormalizada))
                throw new ArgumentException("La identificación ya está registrada.");

            ValidarDuplicados(
                idExcluido: null, personales.NombreUsuario, personales.CorreoElectronico);

            
            (string hash, string sal) = ServicioContrasenas.GenerarHash(contrasena);

            
            Entrenador nuevoEntrenador = new Entrenador(
                siguienteId,
                identificacion,
                personales.Nombre,
                personales.PrimerApellido,
                personales.SegundoApellido,
                personales.FechaNacimiento,
                personales.CorreoElectronico,
                personales.NombreUsuario,
                personales.Telefono,
                hash,
                sal,
                profesionales.Tipo,
                profesionales.Especialidad,
                profesionales.Certificaciones,
                profesionales.AniosExperiencia,
                Entrenador.RolEntrenador,
                EstadoCuenta.Activo,
                DateTime.Now);

            entrenadores.Add(nuevoEntrenador);

            try
            {
                
                repositorio.GuardarEntrenadores(entrenadores);
            }
            catch
            {
                
                entrenadores.Remove(nuevoEntrenador);
                throw;
            }

            siguienteId++;

            return nuevoEntrenador;
        }

        /// <summary>
        /// Obtiene la lista de entrenadores registrados en Buddy.
        /// Devuelve una nueva lista para evitar modificaciones
        /// directas a la colección interna del controlador.
        /// </summary>
        /// <returns>
        /// Una lista con los entrenadores registrados.
        /// </returns>
        public List<Entrenador> ObtenerEntrenadores()
        {
            return new List<Entrenador>(entrenadores);
        }





        /// <summary>
        /// Busca un entrenador registrado mediante su identificador único.
        /// </summary>
        /// <param name="id">
        /// Identificador del entrenador que se desea consultar.
        /// </param>
        /// <returns>
        /// El entrenador correspondiente al identificador indicado,
        /// o null si no existe ningún entrenador con ese ID.
        /// </returns>
        public Entrenador? ObtenerEntrenadorPorId(int id)
        {
            return entrenadores.FirstOrDefault(e => e.Id == id);
        }





        /// <summary>
        /// Actualiza la información personal y profesional de un entrenador
        /// registrado. Valida los nuevos datos, comprueba que
        /// no existan cuentas duplicadas y guarda los cambios,
        /// conservando la identificación, las credenciales y los demás
        /// datos que no forman parte de la actualización.
        /// </summary>
        /// <param name="id">Identificador del entrenador que se desea actualizar.</param>
        /// <param name="nombre">Nuevo nombre del entrenador.</param>
        /// <param name="primerApellido">Nuevo primer apellido del entrenador.</param>
        /// <param name="segundoApellido">Segundo apellido opcional del entrenador.</param>
        /// <param name="fechaNacimiento">Fecha de nacimiento del entrenador.</param>
        /// <param name="correoElectronico">Nuevo correo electrónico del entrenador.</param>
        /// <param name="nombreUsuario">Nuevo nombre de usuario del entrenador.</param>
        /// <param name="telefono">Nuevo número de teléfono del entrenador.</param>
        /// <param name="tipo">Tipo de entrenador seleccionado.</param>
        /// <param name="especialidad">Especialidad profesional del entrenador.</param>
        /// <param name="certificaciones">Certificaciones profesionales opcionales.</param>
        /// <param name="aniosExperiencia">Cantidad de años de experiencia.</param>
        /// <returns>
        /// El objeto Entrenador con la información actualizada.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el entrenador no existe, los datos
        /// ingresados son inválidos o existe un nombre de usuario
        /// o correo electrónico duplicado.
        /// </exception>
        public Entrenador ActualizarEntrenador(
            int id,
            string nombre,
            string primerApellido,
            string? segundoApellido,
            DateTime fechaNacimiento,
            string correoElectronico,
            string nombreUsuario,
            string telefono,
            TipoEntrenador? tipo,
            EspecialidadEntrenador? especialidad,
            string? certificaciones,
            int aniosExperiencia)
        {
            
            Entrenador actual = ObtenerEntrenadorPorId(id)
                ?? throw new ArgumentException("El entrenador no existe.");

            DatosPersonales personales = ValidarDatosPersonales(
                nombre, primerApellido, segundoApellido, fechaNacimiento,
                correoElectronico, nombreUsuario, telefono);

            DatosProfesionales profesionales = ValidarDatosProfesionales(
                tipo, especialidad, certificaciones, aniosExperiencia);

            
            ValidarDuplicados(
                idExcluido: id, personales.NombreUsuario, personales.CorreoElectronico);

            
            Entrenador actualizado = new Entrenador(
                actual.Id,
                actual.Identificacion,
                personales.Nombre,
                personales.PrimerApellido,
                personales.SegundoApellido,
                personales.FechaNacimiento,
                personales.CorreoElectronico,
                personales.NombreUsuario,
                personales.Telefono,
                actual.ContrasenaHash,
                actual.ContrasenaSalt,
                profesionales.Tipo,
                profesionales.Especialidad,
                profesionales.Certificaciones,
                profesionales.AniosExperiencia,
                actual.Rol,
                actual.Estado,
                actual.FechaRegistro,
                actual.VersionSesion);

            ReemplazarYGuardar(actualizado);

            return actualizado;
        }







        /// <summary>
        /// Cambia la contraseña de acceso de un entrenador registrado.
        /// Verifica la contraseña actual, valida la nueva contraseña
        /// y genera un nuevo hash y una nueva sal antes de guardar
        /// la información actualizada.
        /// </summary>
        /// <param name="id">
        /// Identificador del entrenador cuya contraseña se desea cambiar.
        /// </param>
        /// <param name="contrasenaActual">
        /// Contraseña actual del entrenador.
        /// </param>
        /// <param name="contrasenaNueva">
        /// Nueva contraseña que se desea establecer.
        /// </param>
        /// <param name="confirmacionContrasena">
        /// Confirmación de la nueva contraseña.
        /// </param>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el entrenador no existe, la contraseña
        /// actual es incorrecta, la nueva contraseña no cumple
        /// los requisitos o la confirmación no coincide.
        /// También se produce cuando ambas contraseñas son iguales.
        /// </exception>
        public void CambiarContrasena(
            int id,
            string contrasenaActual,
            string contrasenaNueva,
            string confirmacionContrasena)
        {
            Entrenador actual = ObtenerEntrenadorPorId(id)
                ?? throw new ArgumentException("El entrenador no existe.");

            if (string.IsNullOrEmpty(contrasenaActual))
                throw new ArgumentException("Debe ingresar la contraseña actual.");

            if (!ServicioContrasenas.VerificarContrasena(
                    contrasenaActual, actual.ContrasenaHash, actual.ContrasenaSalt))
                throw new ArgumentException("La contraseña actual no es correcta.");

            ValidarContrasenaNueva(contrasenaNueva, confirmacionContrasena);

            if (string.Equals(contrasenaNueva, contrasenaActual, StringComparison.Ordinal))
                throw new ArgumentException(
                    "La contraseña nueva debe ser distinta de la contraseña actual.");

            
            (string hash, string sal) = ServicioContrasenas.GenerarHash(contrasenaNueva);

            ReemplazarYGuardar(actual.ConContrasena(hash, sal));
        }


        /// <summary>
        /// Asigna una contraseña nueva sin pedir la actual.
        /// Es interno porque solo <see cref="CuentaController"/> puede usarlo, después de comprobar
        /// que lo solicita un administrador activo.
        /// </summary>
        /// <exception cref="ArgumentException">El entrenador no existe o la contraseña no es válida.</exception>
        internal void RestablecerContrasena(int id, string contrasenaNueva, string confirmacion)
        {
            Entrenador actual = ObtenerEntrenadorPorId(id)
                ?? throw new ArgumentException("El entrenador no existe.");

            ValidarContrasenaNueva(contrasenaNueva, confirmacion);

            (string hash, string sal) = ServicioContrasenas.GenerarHash(contrasenaNueva);
            ReemplazarYGuardar(actual.ConContrasena(hash, sal));
        }


        /// <summary>
        /// Activa o desactiva la cuenta de un entrenador sin cambiar sus demás datos.
        /// Es interno por el mismo motivo que <see cref="RestablecerContrasena"/>.
        /// </summary>
        /// <exception cref="ArgumentException">El entrenador no existe.</exception>
        internal void CambiarEstado(int id, EstadoCuenta estado)
        {
            Entrenador actual = ObtenerEntrenadorPorId(id)
                ?? throw new ArgumentException("El entrenador no existe.");

            if (actual.Estado != estado)
                ReemplazarYGuardar(actual.ConEstado(estado));
        }





        /// <summary>
        /// Comprueba si un nombre de usuario ya se encuentra
        /// registrado entre los entrenadores de Buddy.
        /// La comparación no distingue entre mayúsculas y minúsculas.
        /// </summary>
        /// <param name="nombreUsuario">
        /// Nombre de usuario que se desea verificar.
        /// </param>
        /// <returns>
        /// true si el nombre de usuario ya está registrado;
        /// false si no existe o el valor recibido está vacío.
        /// </returns>
        public bool ExisteNombreUsuario(string nombreUsuario)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario))
                return false;

            string buscado = nombreUsuario.Trim();

            return entrenadores.Any(e =>
                e.NombreUsuario.Equals(buscado, StringComparison.OrdinalIgnoreCase));
        }





        /// <summary>
        /// Comprueba si un correo electrónico ya se encuentra
        /// registrado entre los entrenadores.
        /// La comparación no distingue entre mayúsculas y minúsculas.
        /// </summary>
        /// <param name="correoElectronico">
        /// Correo electrónico que se desea verificar.
        /// </param>
        /// <returns>
        /// true si el correo electrónico ya está registrado;
        /// false si no existe o el valor recibido está vacío.
        /// </returns>
        public bool ExisteCorreo(string correoElectronico)
        {
            if (string.IsNullOrWhiteSpace(correoElectronico))
                return false;

            string buscado = correoElectronico.Trim();

            return entrenadores.Any(e =>
                e.CorreoElectronico.Equals(buscado, StringComparison.OrdinalIgnoreCase));
        }




        /// <summary>
        /// Normaliza un número de teléfono de Costa Rica,
        /// eliminando el prefijo internacional y los separadores
        /// permitidos para obtener un número de ocho dígitos.
        /// </summary>
        /// <param name="telefono">
        /// Número de teléfono que se desea normalizar.
        /// </param>
        /// <returns>
        /// El número de teléfono normalizado de ocho dígitos,
        /// o null si el formato recibido no es válido.
        /// </returns>
        public static string? NormalizarTelefono(string telefono)
        {
            if (string.IsNullOrWhiteSpace(telefono))
                return null;

            Match coincidencia = formatoTelefono.Match(telefono.Trim());

            return coincidencia.Success
                ? coincidencia.Groups[2].Value + coincidencia.Groups[3].Value
                : null;
        }



        /// <summary>
        /// Normaliza una identificación eliminando los guiones
        /// y los espacios al inicio y al final, y convirtiendo
        /// los caracteres a mayúsculas.
        /// </summary>
        /// <param name="identificacion">
        /// Identificación que se desea normalizar.
        /// </param>
        /// <returns>
        /// La identificación normalizada para facilitar
        /// su comparación con otros registros.
        /// </returns>
        public static string NormalizarIdentificacion(string identificacion)
        {
            return identificacion
                .Replace("-", string.Empty)
                .Trim()
                .ToUpperInvariant();
        }

        private static DatosPersonales ValidarDatosPersonales(
            string nombre,
            string primerApellido,
            string? segundoApellido,
            DateTime fechaNacimiento,
            string correoElectronico,
            string nombreUsuario,
            string telefono)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException("Debe ingresar el nombre.");

            if (string.IsNullOrWhiteSpace(primerApellido))
                throw new ArgumentException("Debe ingresar el primer apellido.");

            if (fechaNacimiento.Date >= DateTime.Today)
                throw new ArgumentException(
                    "La fecha de nacimiento debe ser anterior a hoy.");

            
            if (string.IsNullOrWhiteSpace(correoElectronico))
                throw new ArgumentException("Debe ingresar un correo electrónico.");

            correoElectronico = correoElectronico.Trim();

            if (!EsCorreoValido(correoElectronico))
                throw new ArgumentException(
                    "Debe ingresar un correo electrónico válido.");

            
            if (string.IsNullOrWhiteSpace(nombreUsuario))
                throw new ArgumentException("Debe ingresar un nombre de usuario.");

            
            if (string.IsNullOrWhiteSpace(telefono))
                throw new ArgumentException("Debe ingresar el número de teléfono.");

            string telefonoNormalizado = NormalizarTelefono(telefono)
                ?? throw new ArgumentException(
                    "El teléfono debe tener 8 dígitos, por ejemplo 8888-1234 " +
                    "o +506 8888-1234.");

            return new DatosPersonales(
                nombre.Trim(),
                primerApellido.Trim(),
                string.IsNullOrWhiteSpace(segundoApellido) ? null : segundoApellido.Trim(),
                fechaNacimiento.Date,
                correoElectronico,
                nombreUsuario.Trim(),
                telefonoNormalizado);
        }

        private static DatosProfesionales ValidarDatosProfesionales(
            TipoEntrenador? tipo,
            EspecialidadEntrenador? especialidad,
            string? certificaciones,
            int aniosExperiencia)
        {
            if (tipo == null || !Enum.IsDefined(tipo.Value))
                throw new ArgumentException("Debe seleccionar el tipo de entrenador.");

            if (especialidad == null || !Enum.IsDefined(especialidad.Value))
                throw new ArgumentException("Debe seleccionar una especialidad.");

            if (aniosExperiencia < 0)
                throw new ArgumentException(
                    "Los años de experiencia deben ser un número entero mayor o igual a cero.");

            return new DatosProfesionales(
                tipo.Value,
                especialidad.Value,
                string.IsNullOrWhiteSpace(certificaciones) ? null : certificaciones.Trim(),
                aniosExperiencia);
        }

        // Interno para que la carga inicial valide la contraseña antes de leer el archivo, con la misma regla.
        internal static void ValidarContrasenaNueva(string contrasena, string confirmacion)
        {
            if (string.IsNullOrEmpty(contrasena) ||
                contrasena.Length < LongitudMinimaContrasena)
                throw new ArgumentException(
                    $"La contraseña debe tener al menos {LongitudMinimaContrasena} caracteres.");

            if (!string.Equals(contrasena, confirmacion, StringComparison.Ordinal))
                throw new ArgumentException(
                    "La confirmación no coincide con la contraseña.");
        }

        
        private void ValidarDuplicados(int? idExcluido, string nombreUsuario, string correoElectronico)
        {
            if (entrenadores.Any(e =>
                    e.Id != idExcluido &&
                    e.NombreUsuario.Equals(nombreUsuario, StringComparison.OrdinalIgnoreCase)) ||
                cuentasUsuarios.ExisteNombreUsuario(nombreUsuario))
                throw new ArgumentException("El nombre de usuario ya está registrado.");

            if (entrenadores.Any(e =>
                    e.Id != idExcluido &&
                    e.CorreoElectronico.Equals(correoElectronico, StringComparison.OrdinalIgnoreCase)) ||
                cuentasUsuarios.ExisteCorreo(correoElectronico))
                throw new ArgumentException("El correo electrónico ya está registrado.");
        }

       
        private void ReemplazarYGuardar(Entrenador actualizado)
        {
            List<Entrenador> entrenadoresActualizados = entrenadores
                .Select(e => e.Id == actualizado.Id ? actualizado : e)
                .ToList();

            repositorio.GuardarEntrenadores(entrenadoresActualizados);

            int indice = entrenadores.FindIndex(e => e.Id == actualizado.Id);
            entrenadores[indice] = actualizado;
        }

        
        private static bool EsCorreoValido(string correoElectronico)
        {
            try
            {
                var direccion = new MailAddress(correoElectronico);

                return direccion.Address.Equals(
                    correoElectronico,
                    StringComparison.OrdinalIgnoreCase);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
