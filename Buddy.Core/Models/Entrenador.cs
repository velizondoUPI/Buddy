using System;
using System.Text.Json.Serialization;

namespace Buddy.Models
{


    /// <summary>
    /// Representa a un entrenador registrado en el sistema.
    /// Almacena su información personal, profesional, credenciales
    /// de acceso y estado de la cuenta.
    /// </summary>
    public class Entrenador
    {

        /// <summary>
        /// Define el nombre del rol asignado a los entrenadores
        /// registrados en el sistema.
        /// </summary>
        public const string RolEntrenador = "Entrenador";


        /// <summary>
        /// Obtiene el identificador único del entrenador.
        /// </summary>
        public int Id { get; private set; }


        /// <summary>
        /// Obtiene la identificación del entrenador.
        /// </summary>
        public string Identificacion { get; private set; }


        /// <summary>
        /// Obtiene el nombre del entrenador.
        /// </summary>
        public string Nombre { get; private set; }

        /// <summary>
        /// Obtiene el primer apellido del entrenador.
        /// </summary>
        public string PrimerApellido { get; private set; }

        public string? SegundoApellido { get; private set; }

        public DateTime FechaNacimiento { get; private set; }

        public string CorreoElectronico { get; private set; }

        public string NombreUsuario { get; private set; }

        public string Telefono { get; private set; }


        /// <summary>
        /// Obtiene el hash generado a partir de la contraseña del entrenador.
        /// </summary>
        public string ContrasenaHash { get; private set; }


        /// <summary>
        /// Obtiene la sal utilizada para generar y verificar
        /// el hash de la contraseña del entrenador.
        /// </summary>
        public string ContrasenaSalt { get; private set; }

        public TipoEntrenador Tipo { get; private set; }

        public EspecialidadEntrenador Especialidad { get; private set; }

        public string? Certificaciones { get; private set; }

        public int AniosExperiencia { get; private set; }

        public string Rol { get; private set; }

        public EstadoCuenta Estado { get; private set; }

        public DateTime FechaRegistro { get; private set; }

        /// <summary>
        /// Aumenta al cambiar la contraseña o el estado, para invalidar las sesiones anteriores.
        /// Vale 0 en los entrenadores guardados antes de existir este dato.
        /// </summary>
        public int VersionSesion { get; private set; }


        /// <summary>
        /// Calcula la edad actual del entrenador en años
        /// a partir de su fecha de nacimiento.
        /// </summary>
        [JsonIgnore]
        public int Edad
        {
            get
            {
                int edad = DateTime.Today.Year - FechaNacimiento.Year;

                if (FechaNacimiento.Date > DateTime.Today.AddYears(-edad))
                {
                    edad--;
                }

                return edad;
            }
        }


        /// <summary>
        /// Obtiene el nombre completo del entrenador,
        /// combinando su nombre y apellidos registrados.
        /// Omite el segundo apellido cuando no está disponible.
        /// </summary>
        [JsonIgnore]
        public string NombreCompleto =>
            string.IsNullOrWhiteSpace(SegundoApellido)
                ? $"{Nombre} {PrimerApellido}"
                : $"{Nombre} {PrimerApellido} {SegundoApellido}";


        /// <summary>Devuelve una copia del entrenador con otra contraseña y la siguiente versión de sesión.</summary>
        public Entrenador ConContrasena(string hash, string sal) =>
            new(Id, Identificacion, Nombre, PrimerApellido, SegundoApellido, FechaNacimiento, CorreoElectronico,
                NombreUsuario, Telefono, hash, sal, Tipo, Especialidad, Certificaciones, AniosExperiencia,
                Rol, Estado, FechaRegistro, VersionSesion + 1);


        /// <summary>Devuelve una copia del entrenador con otro estado de cuenta y la siguiente versión de sesión.</summary>
        public Entrenador ConEstado(EstadoCuenta estado) =>
            new(Id, Identificacion, Nombre, PrimerApellido, SegundoApellido, FechaNacimiento, CorreoElectronico,
                NombreUsuario, Telefono, ContrasenaHash, ContrasenaSalt, Tipo, Especialidad, Certificaciones,
                AniosExperiencia, Rol, estado, FechaRegistro, VersionSesion + 1);



        /// <summary>
        /// Inicializa una nueva instancia de la clase Entrenador.
        /// Valida los datos personales, profesionales y de la cuenta,
        /// y asigna los valores correspondientes a sus propiedades.
        /// </summary>
        /// <param name="id">Identificador único del entrenador.</param>
        /// <param name="identificacion">Identificación del entrenador.</param>
        /// <param name="nombre">Nombre del entrenador.</param>
        /// <param name="primerApellido">Primer apellido del entrenador.</param>
        /// <param name="segundoApellido">Segundo apellido opcional del entrenador.</param>
        /// <param name="fechaNacimiento">Fecha de nacimiento del entrenador.</param>
        /// <param name="correoElectronico">Correo electrónico del entrenador.</param>
        /// <param name="nombreUsuario">Nombre de usuario para acceder al sistema.</param>
        /// <param name="telefono">Número de teléfono del entrenador.</param>
        /// <param name="contrasenaHash">Hash de la contraseña del entrenador.</param>
        /// <param name="contrasenaSalt">Sal utilizada para generar el hash de la contraseña.</param>
        /// <param name="tipo">Tipo de entrenador registrado.</param>
        /// <param name="especialidad">Especialidad profesional del entrenador.</param>
        /// <param name="certificaciones">Certificaciones profesionales opcionales.</param>
        /// <param name="aniosExperiencia">Cantidad de años de experiencia.</param>
        /// <param name="rol">Rol asignado a la cuenta del entrenador.</param>
        /// <param name="estado">Estado de la cuenta del entrenador.</param>
        /// <param name="fechaRegistro">Fecha y hora del registro del entrenador.</param>
        /// <param name="versionSesion">Versión de sesión de la cuenta; 0 si no se indica.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Se produce cuando el identificador es menor o igual a cero.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando los datos obligatorios están vacíos,
        /// la fecha de nacimiento es inválida, los valores de las
        /// enumeraciones no están definidos, los años de experiencia
        /// son negativos o la fecha de registro no es válida.
        /// </exception>
        [JsonConstructor]
        public Entrenador(
            int id,
            string identificacion,
            string nombre,
            string primerApellido,
            string? segundoApellido,
            DateTime fechaNacimiento,
            string correoElectronico,
            string nombreUsuario,
            string telefono,
            string contrasenaHash,
            string contrasenaSalt,
            TipoEntrenador tipo,
            EspecialidadEntrenador especialidad,
            string? certificaciones,
            int aniosExperiencia,
            string rol,
            EstadoCuenta estado,
            DateTime fechaRegistro,
            int versionSesion = 0)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));

            if (string.IsNullOrWhiteSpace(identificacion))
                throw new ArgumentException(
                    "La identificación es obligatoria.", nameof(identificacion));

            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException(
                    "El nombre es obligatorio.", nameof(nombre));

            if (string.IsNullOrWhiteSpace(primerApellido))
                throw new ArgumentException(
                    "El primer apellido es obligatorio.", nameof(primerApellido));

            if (fechaNacimiento.Date >= DateTime.Today)
                throw new ArgumentException(
                    "La fecha de nacimiento debe ser anterior a hoy.",
                    nameof(fechaNacimiento));

            if (string.IsNullOrWhiteSpace(correoElectronico))
                throw new ArgumentException(
                    "El correo electrónico es obligatorio.",
                    nameof(correoElectronico));

            if (string.IsNullOrWhiteSpace(nombreUsuario))
                throw new ArgumentException(
                    "El nombre de usuario es obligatorio.", nameof(nombreUsuario));

            if (string.IsNullOrWhiteSpace(telefono))
                throw new ArgumentException(
                    "El teléfono es obligatorio.", nameof(telefono));

            if (string.IsNullOrWhiteSpace(contrasenaHash) ||
                string.IsNullOrWhiteSpace(contrasenaSalt))
                throw new ArgumentException(
                    "La contraseña del entrenador no es válida.",
                    nameof(contrasenaHash));

            if (!Enum.IsDefined(tipo))
                throw new ArgumentException(
                    "El tipo de entrenador no es válido.", nameof(tipo));

            if (!Enum.IsDefined(especialidad))
                throw new ArgumentException(
                    "La especialidad no es válida.", nameof(especialidad));

            if (aniosExperiencia < 0)
                throw new ArgumentException(
                    "Los años de experiencia no pueden ser negativos.",
                    nameof(aniosExperiencia));

            if (string.IsNullOrWhiteSpace(rol))
                throw new ArgumentException(
                    "El rol es obligatorio.", nameof(rol));

            if (!Enum.IsDefined(estado))
                throw new ArgumentException(
                    "El estado de la cuenta no es válido.", nameof(estado));

            if (fechaRegistro == default)
                throw new ArgumentException(
                    "La fecha de registro es obligatoria.", nameof(fechaRegistro));

            if (versionSesion < 0)
                throw new ArgumentException(
                    "La versión de sesión no es válida.", nameof(versionSesion));

            Id = id;
            Identificacion = identificacion.Trim();
            Nombre = nombre.Trim();
            PrimerApellido = primerApellido.Trim();
            SegundoApellido = string.IsNullOrWhiteSpace(segundoApellido)
                ? null
                : segundoApellido.Trim();
            FechaNacimiento = fechaNacimiento.Date;
            CorreoElectronico = correoElectronico.Trim();
            NombreUsuario = nombreUsuario.Trim();
            Telefono = telefono.Trim();
            ContrasenaHash = contrasenaHash;
            ContrasenaSalt = contrasenaSalt;
            Tipo = tipo;
            Especialidad = especialidad;
            Certificaciones = string.IsNullOrWhiteSpace(certificaciones)
                ? null
                : certificaciones.Trim();
            AniosExperiencia = aniosExperiencia;
            Rol = rol.Trim();
            Estado = estado;
            FechaRegistro = fechaRegistro;
            VersionSesion = versionSesion;
        }
    }
}
