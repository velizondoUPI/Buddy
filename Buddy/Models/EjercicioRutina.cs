using System;
using System.Text.Json.Serialization;

namespace Buddy.Models
{


    /// <summary>
    /// Representa un ejercicio individual que forma parte
    /// de una rutina de entrenamiento.
    /// Almacena su descripción, día de ejecución, orden,
    /// series, repeticiones, descanso, peso recomendado
    /// e indicaciones adicionales.
    /// </summary>
    public class EjercicioRutina
    {
        
        public int Id { get; private set; }

        public string Nombre { get; private set; }

        
        public string Descripcion { get; private set; }

        public DiaSemana Dia { get; private set; }

        
        public int Orden { get; private set; }

        public int Series { get; private set; }

        public int Repeticiones { get; private set; }

        public int DescansoSegundos { get; private set; }

        
        public decimal? PesoRecomendadoKg { get; private set; }

        public string? Indicaciones { get; private set; }



        /// <summary>
        /// Inicializa un nuevo ejercicio de rutina y valida
        /// que sus datos cumplan con los requisitos establecidos.
        /// </summary>
        /// <param name="id">
        /// Identificador único del ejercicio, mayor que cero.
        /// </param>
        /// <param name="nombre">
        /// Nombre obligatorio del ejercicio.
        /// </param>
        /// <param name="descripcion">
        /// Descripción obligatoria del ejercicio.
        /// </param>
        /// <param name="dia">
        /// Día de la semana en que se realizará el ejercicio.
        /// </param>
        /// <param name="orden">
        /// Posición del ejercicio dentro de la rutina,
        /// que debe ser mayor que cero.
        /// </param>
        /// <param name="series">
        /// Cantidad de series, que debe ser mayor que cero.
        /// </param>
        /// <param name="repeticiones">
        /// Cantidad de repeticiones por serie,
        /// que debe ser mayor que cero.
        /// </param>
        /// <param name="descansoSegundos">
        /// Tiempo de descanso entre series, en segundos.
        /// No puede ser negativo.
        /// </param>
        /// <param name="pesoRecomendadoKg">
        /// Peso recomendado en kilogramos.
        /// Puede ser nulo, pero no negativo.
        /// </param>
        /// <param name="indicaciones">
        /// Indicaciones adicionales para ejecutar el ejercicio.
        /// </param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Se produce cuando el identificador del ejercicio
        /// es menor o igual a cero.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el nombre o la descripción están vacíos,
        /// el día no es válido, el orden, las series o las repeticiones
        /// no son positivos, o el descanso o el peso son negativos.
        /// </exception>
        [JsonConstructor]
        public EjercicioRutina(
            int id,
            string nombre,
            string descripcion,
            DiaSemana dia,
            int orden,
            int series,
            int repeticiones,
            int descansoSegundos,
            decimal? pesoRecomendadoKg,
            string? indicaciones)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));

            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException(
                    "El nombre del ejercicio es obligatorio.", nameof(nombre));

            if (string.IsNullOrWhiteSpace(descripcion))
                throw new ArgumentException(
                    "La descripción del ejercicio es obligatoria.", nameof(descripcion));

            if (!Enum.IsDefined(dia))
                throw new ArgumentException(
                    "El día del ejercicio no es válido.", nameof(dia));

            if (orden <= 0)
                throw new ArgumentException(
                    "El orden del ejercicio debe ser mayor que cero.", nameof(orden));

            if (series <= 0)
                throw new ArgumentException(
                    "Las series deben ser mayores que cero.", nameof(series));

            if (repeticiones <= 0)
                throw new ArgumentException(
                    "Las repeticiones deben ser mayores que cero.", nameof(repeticiones));

            if (descansoSegundos < 0)
                throw new ArgumentException(
                    "El descanso no puede ser negativo.", nameof(descansoSegundos));

            if (pesoRecomendadoKg < 0)
                throw new ArgumentException(
                    "El peso recomendado no puede ser negativo.", nameof(pesoRecomendadoKg));

            Id = id;
            Nombre = nombre.Trim();
            Descripcion = descripcion.Trim();
            Dia = dia;
            Orden = orden;
            Series = series;
            Repeticiones = repeticiones;
            DescansoSegundos = descansoSegundos;
            PesoRecomendadoKg = pesoRecomendadoKg;
            Indicaciones = string.IsNullOrWhiteSpace(indicaciones)
                ? null
                : indicaciones.Trim();
        }
    }
}
