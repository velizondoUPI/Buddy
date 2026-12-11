using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Identifica a quien inició sesión mediante su rol y el ID de la persona:
    /// la cuenta del administrador, el entrenador o el socio.
    /// </summary>
    /// <param name="IdPersona">ID del administrador, del entrenador o del socio, según el rol.</param>
    /// <param name="Rol">Rol con el que inició sesión.</param>
    /// <param name="Nombre">Nombre que se muestra en la interfaz.</param>
    /// <param name="Version">
    /// Versión de sesión de la cuenta al iniciar sesión. Si la cuenta cambia de versión, la sesión deja de ser válida.
    /// </param>
    public sealed record SesionIniciada(int IdPersona, RolAcceso Rol, string Nombre, int Version = 0);
}
