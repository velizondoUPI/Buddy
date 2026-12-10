using System;
using System.Globalization;
using System.Security.Claims;
using Buddy.Controllers;
using Buddy.Models;

namespace Buddy.Servicios
{
    /// <summary>
    /// Convierte una <see cref="SesionIniciada"/> en los datos (claims) que guarda la cookie de Buddy.Web,
    /// y viceversa. La sesión se identifica por el rol y el ID de la persona.
    /// </summary>
    public static class SesionClaims
    {
        /// <summary>
        /// Crea la identidad que se guarda en la cookie de sesión.
        /// </summary>
        /// <param name="sesion">Sesión iniciada.</param>
        /// <param name="esquemaAutenticacion">Esquema de autenticación de la cookie.</param>
        public static ClaimsPrincipal CrearPrincipal(SesionIniciada sesion, string esquemaAutenticacion)
        {
            ArgumentNullException.ThrowIfNull(sesion);

            Claim[] claims =
            [
                new(ClaimTypes.NameIdentifier, sesion.IdPersona.ToString(CultureInfo.InvariantCulture)),
                new(ClaimTypes.Role, sesion.Rol.ToString()),
                new(ClaimTypes.Name, sesion.Nombre)
            ];

            return new ClaimsPrincipal(new ClaimsIdentity(claims, esquemaAutenticacion));
        }


        /// <summary>
        /// Obtiene la sesión de un usuario autenticado.
        /// </summary>
        /// <returns>La sesión, o null si el usuario no inició sesión o sus datos no son válidos.</returns>
        public static SesionIniciada? ObtenerSesion(ClaimsPrincipal? usuario)
        {
            if (usuario?.Identity?.IsAuthenticated != true)
                return null;

            bool idValido = int.TryParse(usuario.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                NumberStyles.None, CultureInfo.InvariantCulture, out int idPersona);
            bool rolValido = Enum.TryParse(usuario.FindFirst(ClaimTypes.Role)?.Value, out RolAcceso rol) &&
                Enum.IsDefined(rol);

            return idValido && idPersona > 0 && rolValido
                ? new SesionIniciada(idPersona, rol, usuario.Identity.Name ?? string.Empty)
                : null;
        }
    }
}
