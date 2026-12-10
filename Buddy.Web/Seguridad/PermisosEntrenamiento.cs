using Buddy.Controllers;
using Buddy.Models;
using Buddy.Servicios;

namespace Buddy.Web.Seguridad;

/// <summary>
/// Reglas de permisos del área de entrenamiento que dependen de quién usa la página.
/// Las páginas las aplican dentro de cada operación de <see cref="AccesoBuddy"/>,
/// no solo para mostrar u ocultar botones.
/// <list type="bullet">
/// <item>El entrenador actúa siempre en su propio nombre; el administrador elige al entrenador responsable.</item>
/// <item>El entrenador modifica y elimina solo las rutinas que creó; el administrador, todas.</item>
/// <item>El entrenador ve solo las asignaciones que realizó; el administrador, todas.</item>
/// </list>
/// </summary>
public static class PermisosEntrenamiento
{
    /// <summary>
    /// Entrenador responsable de una operación con rutinas o asignaciones.
    /// </summary>
    /// <param name="sesion">Sesión de la persona que realiza la operación.</param>
    /// <param name="idElegido">Entrenador elegido en el formulario; solo se usa para el administrador.</param>
    /// <returns>El identificador del entrenador, o null si el administrador no eligió ninguno.</returns>
    public static int? Responsable(SesionIniciada sesion, int? idElegido) =>
        sesion.Rol == RolAcceso.Entrenador ? sesion.IdPersona : idElegido;


    /// <summary>
    /// Indica si la sesión puede modificar o eliminar la rutina.
    /// </summary>
    public static bool PuedeEditarRutina(SesionIniciada sesion, Rutina rutina) =>
        sesion.Rol == RolAcceso.Administrador ||
        (sesion.Rol == RolAcceso.Entrenador && rutina.IdEntrenadorCreador == sesion.IdPersona);


    /// <summary>
    /// Comprueba que la sesión pueda modificar o eliminar la rutina antes de hacerlo.
    /// </summary>
    /// <exception cref="UnauthorizedAccessException">La rutina pertenece a otro entrenador.</exception>
    public static void VerificarEdicionRutina(SesionIniciada sesion, Rutina rutina)
    {
        if (!PuedeEditarRutina(sesion, rutina))
            throw new UnauthorizedAccessException(CuentaController.MensajeSinPermiso);
    }


    /// <summary>
    /// Asignaciones que puede consultar la sesión. El socio no consulta este módulo:
    /// ve sus rutinas en el historial.
    /// </summary>
    public static List<AsignacionRutina> AsignacionesVisibles(ContextoBuddy contexto, SesionIniciada sesion) =>
        sesion.Rol switch
        {
            RolAcceso.Administrador => contexto.Asignaciones.ObtenerAsignaciones(),
            RolAcceso.Entrenador => contexto.Asignaciones.ObtenerAsignacionesPorEntrenador(sesion.IdPersona),
            _ => []
        };
}
