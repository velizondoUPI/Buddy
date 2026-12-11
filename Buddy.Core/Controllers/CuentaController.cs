using System;
using System.Collections.Generic;
using System.Linq;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Gestiona el inicio de sesión de los tres roles y la administración de sus cuentas.
    /// <list type="bullet">
    /// <item>Los administradores y socios usan las cuentas de cuentas_acceso.json.</item>
    /// <item>Los entrenadores usan las credenciales que ya tienen en su registro, que guarda
    /// <see cref="EntrenadorController"/>.</item>
    /// <item>Las contraseñas se calculan y verifican con <see cref="ServicioContrasenas"/>.</item>
    /// </list>
    /// Las operaciones de administración reciben la sesión de quien las solicita y comprueban
    /// que sea un administrador activo. Ninguna permite desactivar la cuenta del administrador,
    /// para que el sistema nunca quede sin acceso administrativo.
    /// <para>
    /// Cada cuenta guarda una versión de sesión que aumenta al cambiar su contraseña o su estado. La sesión
    /// recuerda la versión con la que se inició, por lo que las anteriores dejan de ser válidas y no
    /// recuperan el acceso aunque la cuenta se reactive o la aplicación se reinicie.
    /// </para>
    /// </summary>
    public class CuentaController : ICuentasRegistradas
    {
        /// <summary>Mensaje cuando la sesión no tiene permiso o ya no es válida.</summary>
        public const string MensajeSinPermiso = "No tiene permiso para realizar esta operación.";

        private const int LongitudMaximaNombreUsuario = 50;

        private readonly List<CuentaAcceso> cuentas;
        private readonly CuentaAccesoRepository repositorio;
        private readonly UsuarioController usuarioController;
        // De los entrenadores solo se cambian la contraseña y el estado de la cuenta.
        private EntrenadorController? entrenadorController;


        /// <summary>
        /// Inicializa el controlador y carga las cuentas guardadas.
        /// </summary>
        /// <exception cref="InvalidOperationException">El archivo de cuentas no es consistente.</exception>
        public CuentaController(CuentaAccesoRepository repositorio, UsuarioController usuarioController)
        {
            this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
            this.usuarioController = usuarioController ?? throw new ArgumentNullException(nameof(usuarioController));

            cuentas = repositorio.CargarCuentas();
            ValidarConsistencia(cuentas);
        }


        /// <summary>
        /// Indica si las cuentas se recuperaron desde la copia de respaldo.
        /// En ese caso se pueden consultar, pero no modificar.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo => repositorio.DatosRecuperadosDelRespaldo;


        /// <summary>
        /// Configura los entrenadores. Se hace después de crearlos porque, a su vez,
        /// ellos consultan los nombres de usuario de los administradores.
        /// </summary>
        public void ConfigurarEntrenadores(EntrenadorController entrenadores)
        {
            entrenadorController = entrenadores ?? throw new ArgumentNullException(nameof(entrenadores));
        }


        // ===================== Inicio de sesión =====================

        /// <summary>
        /// Comprueba las credenciales. El mensaje de error debe ser el mismo en todos los casos
        /// para no revelar qué cuentas existen.
        /// </summary>
        /// <returns>La sesión iniciada, o null si las credenciales no son válidas o la cuenta está inactiva.</returns>
        public SesionIniciada? IniciarSesion(string nombreUsuario, string contrasena)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario) || string.IsNullOrEmpty(contrasena))
                return null;

            string nombre = nombreUsuario.Trim();

            return IniciarComoAdministrador(nombre, contrasena)
                ?? IniciarComoEntrenador(nombre, contrasena)
                ?? IniciarComoUsuario(nombre, contrasena);
        }


        /// <summary>
        /// Indica si la sesión sigue siendo válida: la persona existe, su cuenta está activa y conserva la
        /// versión de sesión con la que se inició.
        /// Se consulta en cada operación protegida y periódicamente en las sesiones abiertas.
        /// </summary>
        public bool EstaActiva(SesionIniciada sesion)
        {
            ArgumentNullException.ThrowIfNull(sesion);

            return sesion.Rol switch
            {
                RolAcceso.Administrador => EsVigente(BuscarAdministrador(sesion.IdPersona), sesion),
                RolAcceso.Entrenador => ObtenerEntrenadores().ObtenerEntrenadorPorId(sesion.IdPersona) is Entrenador entrenador &&
                                        entrenador.Estado == EstadoCuenta.Activo &&
                                        entrenador.VersionSesion == sesion.Version,
                RolAcceso.Usuario => BuscarUsuario(sesion.IdPersona) != null &&
                                     EsVigente(BuscarCuentaDeUsuario(sesion.IdPersona), sesion),
                _ => false
            };
        }


        // ===================== Administrador inicial =====================

        /// <summary>Indica si ya existe una cuenta de administrador.</summary>
        public bool HayAdministrador() => cuentas.Any(c => c.Rol == RolAcceso.Administrador);


        /// <summary>
        /// Crea la primera cuenta de administrador. Solo se permite mientras no exista ninguna.
        /// </summary>
        /// <exception cref="InvalidOperationException">Ya existe un administrador.</exception>
        /// <exception cref="ArgumentException">El nombre de usuario o la contraseña no son válidos.</exception>
        public void CrearAdministradorInicial(string nombreUsuario, string contrasena, string confirmacion)
        {
            if (HayAdministrador())
                throw new InvalidOperationException("Ya existe una cuenta de administrador.");

            string nombre = ValidarNombreUsuarioDisponible(nombreUsuario);
            ValidarContrasenaNueva(contrasena, confirmacion);

            (string hash, string sal) = ServicioContrasenas.GenerarHash(contrasena);
            Agregar(new CuentaAcceso(SiguienteId(), RolAcceso.Administrador, nombre, null, hash, sal,
                EstadoCuenta.Activo, DateTime.Now));
        }


        // ===================== Cuentas de socios (solo administradores) =====================

        /// <summary>
        /// Crea la cuenta de acceso de un socio registrado. Inicia sesión con su nombre de usuario.
        /// </summary>
        /// <exception cref="UnauthorizedAccessException">Quien lo solicita no es un administrador activo.</exception>
        /// <exception cref="ArgumentException">El socio no existe, ya tiene cuenta o la contraseña no es válida.</exception>
        public void CrearCuentaUsuario(SesionIniciada administrador, int idUsuario, string contrasena, string confirmacion)
        {
            VerificarAdministrador(administrador);

            if (BuscarUsuario(idUsuario) == null)
                throw new ArgumentException("El usuario seleccionado no existe.");

            if (BuscarCuentaDeUsuario(idUsuario) != null)
                throw new ArgumentException("El usuario ya tiene una cuenta de acceso.");

            ValidarContrasenaNueva(contrasena, confirmacion);

            (string hash, string sal) = ServicioContrasenas.GenerarHash(contrasena);
            Agregar(new CuentaAcceso(SiguienteId(), RolAcceso.Usuario, null, idUsuario, hash, sal,
                EstadoCuenta.Activo, DateTime.Now));
        }


        /// <summary>
        /// Asigna una contraseña nueva a la cuenta de un socio, por ejemplo cuando la olvidó.
        /// Sus sesiones abiertas dejan de ser válidas.
        /// </summary>
        /// <exception cref="UnauthorizedAccessException">Quien lo solicita no es un administrador activo.</exception>
        /// <exception cref="ArgumentException">El socio no tiene cuenta o la contraseña no es válida.</exception>
        public void RestablecerContrasenaUsuario(SesionIniciada administrador, int idUsuario, string contrasena, string confirmacion)
        {
            VerificarAdministrador(administrador);
            CuentaAcceso cuenta = ObtenerCuentaDeUsuario(idUsuario);
            ValidarContrasenaNueva(contrasena, confirmacion);

            (string hash, string sal) = ServicioContrasenas.GenerarHash(contrasena);
            Reemplazar(cuenta.ConContrasena(hash, sal));
        }


        /// <summary>
        /// Permite de nuevo el acceso de un socio.
        /// </summary>
        public void ActivarCuentaUsuario(SesionIniciada administrador, int idUsuario) =>
            CambiarEstadoCuentaUsuario(administrador, idUsuario, EstadoCuenta.Activo);


        /// <summary>
        /// Impide el acceso de un socio. Sus sesiones abiertas dejan de ser válidas.
        /// </summary>
        public void DesactivarCuentaUsuario(SesionIniciada administrador, int idUsuario) =>
            CambiarEstadoCuentaUsuario(administrador, idUsuario, EstadoCuenta.Inactivo);


        /// <summary>
        /// Obtiene el estado de la cuenta de un socio.
        /// </summary>
        /// <returns>El estado, o null si el socio no tiene cuenta.</returns>
        public EstadoCuenta? ObtenerEstadoCuentaUsuario(int idUsuario) => BuscarCuentaDeUsuario(idUsuario)?.Estado;


        // ===================== Cuentas de entrenadores (solo administradores) =====================

        /// <summary>
        /// Asigna una contraseña nueva a un entrenador, sin pedir la anterior.
        /// Sus sesiones abiertas dejan de ser válidas.
        /// </summary>
        /// <exception cref="UnauthorizedAccessException">Quien lo solicita no es un administrador activo.</exception>
        /// <exception cref="ArgumentException">El entrenador no existe o la contraseña no es válida.</exception>
        public void RestablecerContrasenaEntrenador(SesionIniciada administrador, int idEntrenador, string contrasena, string confirmacion)
        {
            VerificarAdministrador(administrador);
            ObtenerEntrenadores().RestablecerContrasena(idEntrenador, contrasena, confirmacion);
        }


        /// <summary>
        /// Permite de nuevo el acceso de un entrenador.
        /// </summary>
        public void ActivarCuentaEntrenador(SesionIniciada administrador, int idEntrenador) =>
            CambiarEstadoCuentaEntrenador(administrador, idEntrenador, EstadoCuenta.Activo);


        /// <summary>
        /// Impide el acceso de un entrenador. Sus sesiones abiertas dejan de ser válidas
        /// y sus clases, rutinas y asignaciones se conservan.
        /// </summary>
        public void DesactivarCuentaEntrenador(SesionIniciada administrador, int idEntrenador) =>
            CambiarEstadoCuentaEntrenador(administrador, idEntrenador, EstadoCuenta.Inactivo);


        // ===================== Nombres de usuario de los administradores =====================

        /// <summary>
        /// Indica si un administrador usa el nombre de usuario indicado.
        /// Los socios y entrenadores lo consultan al registrarse o actualizarse.
        /// </summary>
        public bool ExisteNombreUsuario(string nombreUsuario) =>
            !string.IsNullOrWhiteSpace(nombreUsuario) && BuscarAdministrador(nombreUsuario.Trim()) != null;


        /// <summary>
        /// Los administradores no registran correo electrónico.
        /// </summary>
        public bool ExisteCorreo(string correoElectronico) => false;


        // ===================== Métodos privados =====================

        private SesionIniciada? IniciarComoAdministrador(string nombre, string contrasena)
        {
            CuentaAcceso? cuenta = BuscarAdministrador(nombre);

            return cuenta != null && EsValida(cuenta, contrasena)
                ? new SesionIniciada(cuenta.Id, RolAcceso.Administrador, cuenta.NombreUsuario!, cuenta.VersionSesion)
                : null;
        }


        private SesionIniciada? IniciarComoEntrenador(string nombre, string contrasena)
        {
            Entrenador? entrenador = ObtenerEntrenadores().ObtenerEntrenadores()
                .FirstOrDefault(e => e.NombreUsuario.Equals(nombre, StringComparison.OrdinalIgnoreCase));

            bool valido = entrenador != null &&
                entrenador.Estado == EstadoCuenta.Activo &&
                ServicioContrasenas.VerificarContrasena(contrasena, entrenador.ContrasenaHash, entrenador.ContrasenaSalt);

            return valido
                ? new SesionIniciada(entrenador!.Id, RolAcceso.Entrenador,
                    $"{entrenador.Nombre} {entrenador.PrimerApellido}", entrenador.VersionSesion)
                : null;
        }


        private SesionIniciada? IniciarComoUsuario(string nombre, string contrasena)
        {
            Usuario? usuario = usuarioController.ObtenerUsuarios()
                .FirstOrDefault(u => u.NombreUsuario.Equals(nombre, StringComparison.OrdinalIgnoreCase));
            CuentaAcceso? cuenta = usuario == null ? null : BuscarCuentaDeUsuario(usuario.Id);

            return cuenta != null && EsValida(cuenta, contrasena)
                ? new SesionIniciada(usuario!.Id, RolAcceso.Usuario, usuario.Nombre, cuenta.VersionSesion)
                : null;
        }


        private static bool EsVigente(CuentaAcceso? cuenta, SesionIniciada sesion) =>
            cuenta != null && cuenta.Estado == EstadoCuenta.Activo && cuenta.VersionSesion == sesion.Version;


        private static bool EsValida(CuentaAcceso cuenta, string contrasena) =>
            cuenta.Estado == EstadoCuenta.Activo &&
            ServicioContrasenas.VerificarContrasena(contrasena, cuenta.ContrasenaHash, cuenta.ContrasenaSal);


        private void CambiarEstadoCuentaUsuario(SesionIniciada administrador, int idUsuario, EstadoCuenta estado)
        {
            VerificarAdministrador(administrador);
            CuentaAcceso cuenta = ObtenerCuentaDeUsuario(idUsuario);

            if (cuenta.Estado != estado)
                Reemplazar(cuenta.ConEstado(estado));
        }


        private void CambiarEstadoCuentaEntrenador(SesionIniciada administrador, int idEntrenador, EstadoCuenta estado)
        {
            VerificarAdministrador(administrador);
            ObtenerEntrenadores().CambiarEstado(idEntrenador, estado);
        }


        private void VerificarAdministrador(SesionIniciada sesion)
        {
            ArgumentNullException.ThrowIfNull(sesion);

            if (sesion.Rol != RolAcceso.Administrador || !EstaActiva(sesion))
                throw new UnauthorizedAccessException(MensajeSinPermiso);
        }


        // Los nombres de usuario no se repiten entre administradores, entrenadores y socios.
        private string ValidarNombreUsuarioDisponible(string nombreUsuario)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario))
                throw new ArgumentException("Debe ingresar el nombre de usuario.");

            string nombre = nombreUsuario.Trim();

            if (nombre.Length > LongitudMaximaNombreUsuario)
                throw new ArgumentException(
                    $"El nombre de usuario admite como máximo {LongitudMaximaNombreUsuario} caracteres.");

            if (ExisteNombreUsuario(nombre) ||
                usuarioController.ExisteNombreUsuario(nombre) ||
                ObtenerEntrenadores().ExisteNombreUsuario(nombre))
                throw new ArgumentException("El nombre de usuario ya está registrado.");

            return nombre;
        }


        // Misma regla que usa EntrenadorController para las contraseñas.
        private static void ValidarContrasenaNueva(string contrasena, string confirmacion)
        {
            if (string.IsNullOrEmpty(contrasena) || contrasena.Length < EntrenadorController.LongitudMinimaContrasena)
                throw new ArgumentException(
                    $"La contraseña debe tener al menos {EntrenadorController.LongitudMinimaContrasena} caracteres.");

            if (!string.Equals(contrasena, confirmacion, StringComparison.Ordinal))
                throw new ArgumentException("La confirmación no coincide con la contraseña.");
        }


        private EntrenadorController ObtenerEntrenadores() =>
            entrenadorController ?? throw new InvalidOperationException(
                "Los entrenadores no están configurados en el controlador de cuentas.");


        private CuentaAcceso? BuscarAdministrador(string nombreUsuario) =>
            cuentas.FirstOrDefault(c => c.Rol == RolAcceso.Administrador &&
                c.NombreUsuario!.Equals(nombreUsuario, StringComparison.OrdinalIgnoreCase));


        private CuentaAcceso? BuscarAdministrador(int id) =>
            cuentas.FirstOrDefault(c => c.Rol == RolAcceso.Administrador && c.Id == id);


        private CuentaAcceso? BuscarCuentaDeUsuario(int idUsuario) =>
            cuentas.FirstOrDefault(c => c.Rol == RolAcceso.Usuario && c.IdUsuario == idUsuario);


        private CuentaAcceso ObtenerCuentaDeUsuario(int idUsuario) =>
            BuscarCuentaDeUsuario(idUsuario) ?? throw new ArgumentException("El usuario no tiene una cuenta de acceso.");


        private Usuario? BuscarUsuario(int idUsuario) =>
            usuarioController.ObtenerUsuarios().FirstOrDefault(u => u.Id == idUsuario);


        private int SiguienteId() => cuentas.Count == 0 ? 1 : cuentas.Max(c => c.Id) + 1;


        // Guarda primero una copia; la memoria solo cambia si el guardado tuvo éxito.
        private void Agregar(CuentaAcceso nueva)
        {
            List<CuentaAcceso> actualizadas = new(cuentas) { nueva };
            repositorio.GuardarCuentas(actualizadas);
            cuentas.Add(nueva);
        }


        private void Reemplazar(CuentaAcceso actualizada)
        {
            List<CuentaAcceso> actualizadas = cuentas.Select(c => c.Id == actualizada.Id ? actualizada : c).ToList();
            repositorio.GuardarCuentas(actualizadas);
            cuentas[cuentas.FindIndex(c => c.Id == actualizada.Id)] = actualizada;
        }


        private static void ValidarConsistencia(List<CuentaAcceso> cargadas)
        {
            bool idsRepetidos = cargadas.Select(c => c.Id).Distinct().Count() != cargadas.Count;

            bool administradoresRepetidos = cargadas
                .Where(c => c.Rol == RolAcceso.Administrador)
                .GroupBy(c => c.NombreUsuario!, StringComparer.OrdinalIgnoreCase)
                .Any(g => g.Count() > 1);

            bool sociosRepetidos = cargadas
                .Where(c => c.Rol == RolAcceso.Usuario)
                .GroupBy(c => c.IdUsuario)
                .Any(g => g.Count() > 1);

            if (idsRepetidos || administradoresRepetidos || sociosRepetidos)
                throw new InvalidOperationException("El archivo de cuentas de acceso contiene cuentas repetidas.");
        }
    }
}
