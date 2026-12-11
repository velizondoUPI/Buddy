using System;
using System.Text.Json.Serialization;

namespace Buddy.Models
{
    /// <summary>
    /// Cuenta para iniciar sesión como administrador o como usuario (socio).
    /// <para>
    /// La cuenta de un administrador guarda su propio nombre de usuario.
    /// La cuenta de un socio solo guarda su ID: el nombre de usuario se toma del socio,
    /// así sigue siendo válido aunque el socio lo cambie.
    /// Los entrenadores no usan esta clase: sus credenciales ya están en <see cref="Entrenador"/>.
    /// </para>
    /// </summary>
    public class CuentaAcceso
    {
        /// <summary>Identificador de la cuenta.</summary>
        public int Id { get; private set; }

        /// <summary>Administrador o Usuario.</summary>
        public RolAcceso Rol { get; private set; }

        /// <summary>Nombre de usuario; solo en cuentas de administrador.</summary>
        public string? NombreUsuario { get; private set; }

        /// <summary>ID del socio; solo en cuentas de usuario.</summary>
        public int? IdUsuario { get; private set; }

        /// <summary>Hash de la contraseña generado con <c>ServicioContrasenas</c>.</summary>
        public string ContrasenaHash { get; private set; }

        /// <summary>Sal utilizada para generar el hash.</summary>
        public string ContrasenaSal { get; private set; }

        /// <summary>Una cuenta inactiva no puede iniciar sesión ni realizar operaciones.</summary>
        public EstadoCuenta Estado { get; private set; }

        /// <summary>Fecha en que se creó la cuenta.</summary>
        public DateTime FechaCreacion { get; private set; }

        /// <summary>
        /// Aumenta al cambiar la contraseña o el estado, para invalidar las sesiones anteriores.
        /// Vale 0 en las cuentas guardadas antes de existir este dato.
        /// </summary>
        public int VersionSesion { get; private set; }


        /// <summary>
        /// Crea una cuenta y valida que sus datos correspondan a su rol.
        /// </summary>
        /// <exception cref="ArgumentException">Algún dato no es válido.</exception>
        [JsonConstructor]
        public CuentaAcceso(
            int id,
            RolAcceso rol,
            string? nombreUsuario,
            int? idUsuario,
            string contrasenaHash,
            string contrasenaSal,
            EstadoCuenta estado,
            DateTime fechaCreacion,
            int versionSesion = 0)
        {
            if (id <= 0)
                throw new ArgumentException("El ID de la cuenta debe ser mayor que cero.", nameof(id));

            if (rol == RolAcceso.Administrador && (string.IsNullOrWhiteSpace(nombreUsuario) || idUsuario != null))
                throw new ArgumentException("La cuenta de administrador requiere nombre de usuario y no un socio.", nameof(rol));

            if (rol == RolAcceso.Usuario && (idUsuario == null || idUsuario <= 0 || nombreUsuario != null))
                throw new ArgumentException("La cuenta de usuario requiere el ID del socio y no un nombre de usuario.", nameof(rol));

            if (rol != RolAcceso.Administrador && rol != RolAcceso.Usuario)
                throw new ArgumentException("Solo se guardan cuentas de administradores y de usuarios.", nameof(rol));

            if (string.IsNullOrWhiteSpace(contrasenaHash) || string.IsNullOrWhiteSpace(contrasenaSal))
                throw new ArgumentException("La contraseña de la cuenta es obligatoria.", nameof(contrasenaHash));

            if (!Enum.IsDefined(estado))
                throw new ArgumentException("El estado de la cuenta no es válido.", nameof(estado));

            if (versionSesion < 0)
                throw new ArgumentException("La versión de sesión no es válida.", nameof(versionSesion));

            Id = id;
            Rol = rol;
            NombreUsuario = nombreUsuario?.Trim();
            IdUsuario = idUsuario;
            ContrasenaHash = contrasenaHash;
            ContrasenaSal = contrasenaSal;
            Estado = estado;
            FechaCreacion = fechaCreacion;
            VersionSesion = versionSesion;
        }


        /// <summary>Devuelve una copia de la cuenta con otra contraseña y la siguiente versión de sesión.</summary>
        public CuentaAcceso ConContrasena(string hash, string sal) =>
            new(Id, Rol, NombreUsuario, IdUsuario, hash, sal, Estado, FechaCreacion, VersionSesion + 1);

        /// <summary>Devuelve una copia de la cuenta con otro estado y la siguiente versión de sesión.</summary>
        public CuentaAcceso ConEstado(EstadoCuenta estado) =>
            new(Id, Rol, NombreUsuario, IdUsuario, ContrasenaHash, ContrasenaSal, estado, FechaCreacion, VersionSesion + 1);
    }
}
