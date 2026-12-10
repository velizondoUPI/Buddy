using Buddy.Controllers;
using Buddy.Models;

namespace Buddy.Web.Navegacion;

/// <summary>
/// Textos en español de los valores que se muestran en las pantallas.
/// Son los mismos que usa Windows Forms (TextosEntrenador), que Buddy.Web no puede referenciar.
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
}
