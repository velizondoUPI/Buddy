using Buddy.Controllers;
using Buddy.Models;

namespace Buddy.Web.Navegacion;

/// <summary>
/// Textos en español de los valores que se muestran en las pantallas.
/// Los de los catálogos son los mismos que usa Windows Forms (TextosEntrenador, TextosRutina y TextosAsignacion),
/// que Buddy.Web no puede referenciar. Los números usan la cultura configurada para Buddy.Web.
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

    public static string Texto(EstadoEjercicio estado) => estado switch
    {
        EstadoEjercicio.Activo => "Activo",
        EstadoEjercicio.Inactivo => "Inactivo",
        _ => estado.ToString()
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

    public static string Texto(EstadoMeta estado) => estado switch
    {
        EstadoMeta.EnProgreso => "En progreso",
        EstadoMeta.Cumplida => "Cumplida",
        EstadoMeta.Vencida => "Vencida",
        _ => estado.ToString()
    };

    public static string Texto(SentidoMeta sentido) => sentido switch
    {
        SentidoMeta.Ascendente => "Aumentar",
        SentidoMeta.Descendente => "Reducir",
        _ => sentido.ToString()
    };

    public static string Texto(TipoInsignia tipo) => tipo switch
    {
        TipoInsignia.Logro => "Por logro",
        TipoInsignia.Incumplimiento => "Por incumplimiento",
        _ => tipo.ToString()
    };

    public static string Texto(EstadoMensualidad estado) => estado switch
    {
        EstadoMensualidad.SinPagos => "Sin pagos",
        EstadoMensualidad.AlDia => "Al día",
        EstadoMensualidad.PorVencer => "Por vencer",
        EstadoMensualidad.Atrasado => "Atrasado",
        _ => estado.ToString()
    };

    /// <summary>Estado de la cuenta de acceso de un socio; null significa que no tiene cuenta.</summary>
    public static string TextoCuentaSocio(EstadoCuenta? estado) => estado switch
    {
        null => "Sin cuenta",
        EstadoCuenta.Activo => "Activa",
        _ => "Inactiva"
    };

    /// <summary>Color de la etiqueta con la que se muestra el estado de una mensualidad.</summary>
    public static string ClaseEstado(EstadoMensualidad estado) => estado switch
    {
        EstadoMensualidad.AlDia => "text-bg-success",
        EstadoMensualidad.PorVencer => "text-bg-warning",
        EstadoMensualidad.Atrasado => "text-bg-danger",
        _ => "text-bg-secondary"
    };

    /// <summary>Días que faltan para el vencimiento de una mensualidad, o días de atraso si ya venció.</summary>
    public static string Vencimiento(int? diasRestantes) => diasRestantes switch
    {
        null => "—",
        0 => "Vence hoy",
        1 => "Falta 1 día",
        -1 => "1 día de atraso",
        > 1 => $"Faltan {diasRestantes} días",
        _ => $"{-diasRestantes} días de atraso"
    };

    /// <summary>Monto en colones costarricenses, por ejemplo "₡20 000,00".</summary>
    public static string Monto(decimal monto) => $"₡{monto:N2}";

    /// <summary>Días de una rutina separados por comas, por ejemplo "lunes, miércoles".</summary>
    public static string Dias(IEnumerable<DiaSemana> dias) => string.Join(", ", dias.Select(Texto));

    /// <summary>Peso con hasta dos decimales y la unidad, o un guion si no se indicó.</summary>
    public static string Peso(decimal? pesoKg) => pesoKg.HasValue ? $"{pesoKg.Value:0.##} kg" : "—";

    /// <summary>Período de una asignación, por ejemplo "01/12/2026 – 31/12/2026".</summary>
    public static string Periodo(DateTime inicio, DateTime fin) => $"{inicio:dd/MM/yyyy} – {fin:dd/MM/yyyy}";

    /// <summary>Fecha con hora, por ejemplo "10/12/2026 08:30".</summary>
    public static string FechaHora(DateTime fecha) => fecha.ToString("dd/MM/yyyy HH:mm");

    /// <summary>Valor de una medida con hasta dos decimales, o un guion si no se registró.</summary>
    public static string Medida(decimal? valor) => valor.HasValue ? valor.Value.ToString("0.##") : "—";

    /// <summary>Valor de una medida con su unidad, por ejemplo "72,5 kg", o un guion si no se registró.</summary>
    public static string Medida(decimal? valor, string unidad) => valor.HasValue ? $"{Medida(valor)} {unidad}" : "—";

    /// <summary>
    /// Diferencia entre el valor final y el inicial con su signo, por ejemplo "+1,5 kg" o "−2 cm".
    /// Solo informa el cambio: no lo califica como mejora o empeoramiento.
    /// </summary>
    public static string Diferencia(decimal? diferencia, string unidad) => diferencia switch
    {
        null => "—",
        > 0 => $"+{Medida(diferencia)} {unidad}",
        < 0 => $"−{Medida(-diferencia)} {unidad}",
        _ => $"0 {unidad}"
    };
}
