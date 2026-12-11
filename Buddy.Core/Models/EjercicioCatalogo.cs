using System;
using System.Text.Json.Serialization;

namespace Buddy.Models
{
    /// <summary>
    /// Representa un ejercicio del catálogo que administra el gimnasio y que los entrenadores seleccionan en sus rutinas.
    /// Valida sus datos al crearse, también cuando se carga desde el JSON, y es inmutable:
    /// editarlo o cambiar su estado produce una nueva instancia.
    /// </summary>
    /// <remarks>
    /// Las rutinas copian el nombre y la descripción al seleccionarlo (<see cref="EjercicioRutina"/>), por lo que
    /// los cambios del catálogo no alteran las rutinas ya creadas.
    /// </remarks>
    public class EjercicioCatalogo
    {
        /// <summary>
        /// Longitud máxima del nombre, igual a la que admiten los ejercicios de las rutinas.
        /// </summary>
        public const int LongitudMaximaNombre = 100;

        /// <summary>
        /// Longitud máxima de la descripción, igual a la que admiten los ejercicios de las rutinas.
        /// </summary>
        public const int LongitudMaximaDescripcion = 500;

        /// <summary>
        /// Obtiene el identificador único del ejercicio en el catálogo.
        /// </summary>
        public int Id { get; private set; }

        /// <summary>
        /// Obtiene el nombre del ejercicio, sin espacios sobrantes.
        /// </summary>
        public string Nombre { get; private set; }

        /// <summary>
        /// Obtiene la descripción o indicación básica de ejecución que se sugiere en las rutinas.
        /// </summary>
        public string Descripcion { get; private set; }

        /// <summary>
        /// Obtiene el estado del ejercicio.
        /// </summary>
        public EstadoEjercicio Estado { get; private set; }

        /// <summary>
        /// Inicializa un ejercicio y valida que sus datos cumplan las reglas establecidas.
        /// Las excepciones se lanzan sin nombre de parámetro para que el mensaje pueda mostrarse al usuario.
        /// </summary>
        /// <param name="id">Identificador único del ejercicio, mayor que cero.</param>
        /// <param name="nombre">Nombre obligatorio de hasta <see cref="LongitudMaximaNombre"/> caracteres.</param>
        /// <param name="descripcion">Descripción obligatoria de hasta <see cref="LongitudMaximaDescripcion"/> caracteres.</param>
        /// <param name="estado">Estado del ejercicio.</param>
        /// <exception cref="ArgumentOutOfRangeException">Se produce cuando el identificador es menor o igual a cero.</exception>
        /// <exception cref="ArgumentException">Se produce cuando algún dato no cumple las reglas del ejercicio.</exception>
        [JsonConstructor]
        public EjercicioCatalogo(int id, string nombre, string descripcion, EstadoEjercicio estado)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));
            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException("Debe ingresar el nombre del ejercicio.");
            if (string.IsNullOrWhiteSpace(descripcion))
                throw new ArgumentException("Debe ingresar la descripción del ejercicio.");
            // Los espacios repetidos entre palabras se reducen a uno.
            string nombreLimpio = string.Join(' ', nombre.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            string descripcionLimpia = descripcion.Trim();
            if (nombreLimpio.Length > LongitudMaximaNombre)
                throw new ArgumentException($"El nombre del ejercicio no puede superar {LongitudMaximaNombre} caracteres.");
            if (descripcionLimpia.Length > LongitudMaximaDescripcion)
                throw new ArgumentException($"La descripción del ejercicio no puede superar {LongitudMaximaDescripcion} caracteres.");
            if (!Enum.IsDefined(estado))
                throw new ArgumentException("El estado del ejercicio no es válido.");
            Id = id;
            Nombre = nombreLimpio;
            Descripcion = descripcionLimpia;
            Estado = estado;
        }
    }
}
