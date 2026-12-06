using System;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Valores ingresados para registrar un grupo de series de un ejercicio. No contiene el identificador, el
    /// usuario, la rutina, el nombre del ejercicio ni la fecha de registro, que se generan u obtienen del sistema;
    /// las reglas de los valores se validan en <see cref="RegistroPesoEntrenamiento"/>.
    /// </summary>
    /// <param name="IdAsignacionRutina">Asignación del usuario en la que se realizó el entrenamiento.</param>
    /// <param name="IdEjercicioRutina">Identificador del ejercicio dentro de la rutina de la asignación.</param>
    /// <param name="FechaEntrenamiento">Fecha y hora en que se realizó el entrenamiento.</param>
    /// <param name="PesoKg">Carga externa realizada, en kilogramos; cero si no hubo carga externa adicional.</param>
    /// <param name="Series">Series realizadas con este peso y estas repeticiones.</param>
    /// <param name="Repeticiones">Repeticiones realizadas en cada serie.</param>
    public sealed record DatosPesoEntrenamiento(
        int IdAsignacionRutina,
        int IdEjercicioRutina,
        DateTime FechaEntrenamiento,
        decimal PesoKg,
        int Series,
        int Repeticiones);
}
