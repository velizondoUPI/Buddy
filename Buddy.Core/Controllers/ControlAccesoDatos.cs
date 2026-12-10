using System;
using System.Linq;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Decide qué datos de socios puede consultar o modificar cada sesión:
    /// <list type="bullet">
    /// <item>Administrador: todos los socios.</item>
    /// <item>Entrenador: los socios a los que les asignó alguna rutina.</item>
    /// <item>Usuario: solo sus propios datos.</item>
    /// </list>
    /// Las operaciones lo consultan antes de trabajar con los datos de un socio,
    /// así la restricción no depende solo del menú.
    /// </summary>
    public class ControlAccesoDatos
    {
        private readonly CuentaController cuentaController;
        private readonly AsignacionRutinaController asignacionController;


        /// <summary>
        /// Inicializa el control con las cuentas y las asignaciones que determinan los permisos.
        /// </summary>
        public ControlAccesoDatos(CuentaController cuentaController, AsignacionRutinaController asignacionController)
        {
            this.cuentaController = cuentaController ?? throw new ArgumentNullException(nameof(cuentaController));
            this.asignacionController = asignacionController ?? throw new ArgumentNullException(nameof(asignacionController));
        }


        /// <summary>
        /// Indica si la sesión puede acceder a los datos del socio indicado.
        /// Una sesión cuya cuenta ya no está activa nunca tiene acceso.
        /// </summary>
        public bool PuedeAccederAUsuario(SesionIniciada sesion, int idUsuario)
        {
            ArgumentNullException.ThrowIfNull(sesion);

            if (idUsuario <= 0 || !cuentaController.EstaActiva(sesion))
                return false;

            return sesion.Rol switch
            {
                RolAcceso.Administrador => true,
                RolAcceso.Usuario => sesion.IdPersona == idUsuario,
                RolAcceso.Entrenador => EsSocioDelEntrenador(sesion.IdPersona, idUsuario),
                _ => false
            };
        }


        /// <summary>
        /// Comprueba el acceso antes de una operación.
        /// </summary>
        /// <exception cref="UnauthorizedAccessException">La sesión no puede acceder a ese socio.</exception>
        public void VerificarAccesoAUsuario(SesionIniciada sesion, int idUsuario)
        {
            if (!PuedeAccederAUsuario(sesion, idUsuario))
                throw new UnauthorizedAccessException(CuentaController.MensajeSinPermiso);
        }


        private bool EsSocioDelEntrenador(int idEntrenador, int idUsuario) =>
            asignacionController.ObtenerAsignacionesPorEntrenador(idEntrenador).Any(a => a.IdUsuario == idUsuario);
    }
}
