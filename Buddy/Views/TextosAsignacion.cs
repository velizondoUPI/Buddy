using System.Linq;
using Buddy.Models;

namespace Buddy.Views
{

    /// <summary>
    /// Proporciona métodos auxiliares para convertir y presentar
    /// información relacionada con las asignaciones de rutinas
    /// en los formularios del sistema Buddy.
    /// </summary>
    internal static class TextosAsignacion
    {

        /// <summary>
        /// Obtiene la representación en texto del estado de una asignación de rutina.
        /// </summary>
        /// <param name="estado">
        /// Estado de la asignación que se desea mostrar.
        /// </param>
        /// <returns>
        /// Texto correspondiente al estado de la asignación.
        /// </returns>
        public static string Texto(EstadoAsignacion estado) => estado switch
        {
            EstadoAsignacion.Programada => "Programada",
            EstadoAsignacion.Activa => "Activa",
            EstadoAsignacion.Finalizada => "Finalizada",
            _ => estado.ToString()
        };


        /// <summary>
        /// Obtiene una descripción del usuario que incluye
        /// su nombre y nombre de usuario.
        /// </summary>
        /// <param name="usuario">
        /// Usuario que se desea describir.
        /// </param>
        /// <returns>
        /// Descripción del usuario o un mensaje indicando
        /// que no se encuentra disponible.
        /// </returns>
        public static string Describir(Usuario? usuario) =>
            usuario == null ? "(usuario no disponible)" : $"{usuario.Nombre} ({usuario.NombreUsuario})";


        /// <summary>
        /// Obtiene una descripción del entrenador que incluye
        /// su nombre completo y nombre de usuario.
        /// </summary>
        /// <param name="entrenador">
        /// Entrenador que se desea describir.
        /// </param>
        /// <returns>
        /// Descripción del entrenador o un mensaje indicando
        /// que no se encuentra disponible.
        /// </returns>
        public static string Describir(Entrenador? entrenador) =>
            entrenador == null ? "(entrenador no disponible)" : $"{entrenador.NombreCompleto} ({entrenador.NombreUsuario})";


        /// <summary>
        /// Obtiene el nombre de una rutina de entrenamiento.
        /// </summary>
        /// <param name="rutina">
        /// Rutina que se desea describir.
        /// </param>
        /// <returns>
        /// Nombre de la rutina o un mensaje indicando
        /// que no se encuentra disponible.
        /// </returns>
        public static string Describir(Rutina? rutina) =>
            rutina == null ? "(rutina no disponible)" : rutina.Nombre;


        /// <summary>
        /// Obtiene los días de entrenamiento de una rutina
        /// y los presenta como una lista de texto separada por comas.
        /// </summary>
        /// <param name="rutina">
        /// Rutina de la cual se obtendrán los días de entrenamiento.
        /// </param>
        /// <returns>
        /// Cadena de texto con los días de entrenamiento de la rutina.
        /// </returns>
        public static string DiasRutina(Rutina rutina) =>
            string.Join(", ", rutina.DiasEntrenamiento.Select(TextosRutina.Texto));
    }
}
