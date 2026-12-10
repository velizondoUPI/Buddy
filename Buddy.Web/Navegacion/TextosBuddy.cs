using Buddy.Controllers;
using Buddy.Models;

namespace Buddy.Web.Navegacion;

/// <summary>
/// Textos en español de los valores que se muestran en las pantallas.
/// Son los mismos que usa Windows Forms (TextosEntrenador, TextosRutina y TextosAsignacion),
/// que Buddy.Web no puede referenciar.
/// </summary>
public static class TextosBuddy
{
    public static string Texto(TipoEntrenador tipo) => tipo switch
    {
        TipoEntrenador.EntrenadorPersonal => "Entrenador personal",
        TipoEntrenador.InstructorClasesGrupales => "Instructor de clases grupales",
        _ => tipo.ToString()
    };

    public static string Texto(EspecialidadEntrenador especialidad) => especialidad switch
    {
        EspecialidadEntrenador.EntrenamientoFuerza => "Entrenamiento de fuerza",
        EspecialidadEntrenador.AcondicionamientoFisico => "Acondicionamiento físico",
        EspecialidadEntrenador.Yoga => "Yoga",
        EspecialidadEntrenador.Zumba => "Zumba",
        EspecialidadEntrenador.Spinning => "Spinning",
        EspecialidadEntrenador.Crossfit => "Crossfit",
        _ => especialidad.ToString()
    };

    public static string Texto(EstadoCuenta estado) => estado switch
    {
        EstadoCuenta.Activo => "Activo",
        EstadoCuenta.Inactivo => "Inactivo",
        _ => estado.ToString()
    };

    public static string Texto(EstadoClase estado) => estado switch
    {
        EstadoClase.Activa => "Activa",
        EstadoClase.Inactiva => "Inactiva",
        _ => estado.ToString()
    };

    /// <summary>Estado de la cuenta de acceso de un socio; null significa que no tiene cuenta.</summary>
    public static string TextoCuentaSocio(EstadoCuenta? estado) => estado switch
    {
        null => "Sin cuenta",
        EstadoCuenta.Activo => "Activa",
        _ => "Inactiva"
    };

    public static string Texto(DiaSemana dia) => RutinaController.NombreDia(dia);

    public static string Texto(HorarioClase horario) =>
        $"{Texto(horario.Dia)} {horario.HoraInicio:HH\\:mm}–{horario.HoraFin:HH\\:mm}";

    public static string Texto(ObjetivoRutina objetivo) => objetivo switch
    {
        ObjetivoRutina.AumentoMasaMuscular => "Aumento de masa muscular",
        ObjetivoRutina.PerdidaGrasa => "Pérdida de grasa",
        ObjetivoRutina.MejoraResistencia => "Mejora de resistencia",
        ObjetivoRutina.DesarrolloFuerza => "Desarrollo de fuerza",
        ObjetivoRutina.AcondicionamientoGeneral => "Acondicionamiento general",
        _ => objetivo.ToString()
    };

    public static string Texto(NivelDificultad dificultad) => dificultad switch
    {
        NivelDificultad.Principiante => "Principiante",
        NivelDificultad.Intermedio => "Intermedio",
        NivelDificultad.Avanzado => "Avanzado",
        _ => dificultad.ToString()
    };

    public static string Texto(EstadoRutina estado) => estado switch
    {
        EstadoRutina.Activa => "Activa",
        EstadoRutina.Eliminada => "Eliminada",
        _ => estado.ToString()
    };

    public static string Texto(EstadoAsignacion estado) => estado switch
    {
        EstadoAsignacion.Programada => "Programada",
        EstadoAsignacion.Activa => "Activa",
        EstadoAsignacion.Finalizada => "Finalizada",
        _ => estado.ToString()
    };

    /// <summary>Días de una rutina separados por comas, por ejemplo "lunes, miércoles".</summary>
    public static string Dias(IEnumerable<DiaSemana> dias) => string.Join(", ", dias.Select(Texto));

    /// <summary>Peso con hasta dos decimales y la unidad, o un guion si no se indicó.</summary>
    public static string Peso(decimal? pesoKg) => pesoKg.HasValue ? $"{pesoKg.Value:0.##} kg" : "—";

    /// <summary>Período de una asignación, por ejemplo "01/12/2026 – 31/12/2026".</summary>
    public static string Periodo(DateTime inicio, DateTime fin) => $"{inicio:dd/MM/yyyy} – {fin:dd/MM/yyyy}";
}
