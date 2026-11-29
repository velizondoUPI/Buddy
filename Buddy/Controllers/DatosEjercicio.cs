using System;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Representa los datos de un ejercicio de entrenamiento
    /// utilizados por el sistema Buddy.
    /// Agrupa la información descriptiva y los parámetros
    /// necesarios para registrar o procesar un ejercicio.
    /// </summary>
    /// <param name="Nombre">
    /// Nombre del ejercicio de entrenamiento.
    /// </param>
    /// <param name="Descripcion">
    /// Descripción del ejercicio.
    /// </param>
    /// <param name="Dia">
    /// Día de la semana asignado al ejercicio.
    /// Puede ser null si no se ha seleccionado un día.
    /// </param>
    /// <param name="Orden">
    /// Posición del ejercicio dentro del día de entrenamiento.
    /// </param>
    /// <param name="Series">
    /// Cantidad de series del ejercicio.
    /// </param>
    /// <param name="Repeticiones">
    /// Cantidad de repeticiones del ejercicio.
    /// </param>
    /// <param name="DescansoSegundos">
    /// Tiempo de descanso entre series, expresado en segundos.
    /// </param>
    /// <param name="PesoRecomendadoKg">
    /// Peso recomendado para el ejercicio, expresado en kilogramos.
    /// Puede ser null si no se especifica un peso.
    /// </param>
    /// <param name="Indicaciones">
    /// Indicaciones adicionales opcionales para realizar el ejercicio.
    /// </param>
    /// <param name="Id">
    /// Identificador de un ejercicio existente que se desea conservar
    /// al modificar una rutina. Es null para los ejercicios nuevos.
    /// </param>
    public sealed record DatosEjercicio(
        string Nombre,
        string Descripcion,
        DiaSemana? Dia,
        int Orden,
        int Series,
        int Repeticiones,
        int DescansoSegundos,
        decimal? PesoRecomendadoKg,
        string? Indicaciones,
        int? Id = null);


    /// <summary>
    /// Representa un error de validación relacionado con
    /// los datos de un ejercicio de entrenamiento.
    /// Permite identificar el índice del ejercicio
    /// asociado al error.
    /// </summary>
    public class ValidacionEjercicioException : ArgumentException
    {

        /// <summary>
        /// Obtiene el índice del ejercicio relacionado
        /// con el error de validación.
        /// </summary>
        public int IndiceEjercicio { get; }


        /// <summary>
        /// Inicializa una nueva excepción de validación
        /// de ejercicio con el índice correspondiente
        /// y un mensaje descriptivo del error.
        /// </summary>
        /// <param name="indiceEjercicio">
        /// Índice del ejercicio relacionado con el error.
        /// </param>
        /// <param name="mensaje">
        /// Mensaje que describe el error de validación.
        /// </param>
        public ValidacionEjercicioException(int indiceEjercicio, string mensaje)
            : base(mensaje)
        {
            IndiceEjercicio = indiceEjercicio;
        }
    }
}
