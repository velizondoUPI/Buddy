using System;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Representa los datos de un horario ingresados para registrar
    /// una clase del gimnasio. Cada valor puede ser null si aún no
    /// se ha seleccionado, para que el controlador indique qué falta.
    /// </summary>
    /// <param name="Dia">Día de la semana de la sesión, o null si no se seleccionó.</param>
    /// <param name="HoraInicio">Hora de inicio de la sesión, o null si no se indicó.</param>
    /// <param name="HoraFin">Hora de finalización de la sesión, o null si no se indicó.</param>
    public sealed record DatosHorario(DiaSemana? Dia, TimeOnly? HoraInicio, TimeOnly? HoraFin);
}
