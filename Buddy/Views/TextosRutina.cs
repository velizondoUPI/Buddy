using System;
using System.Windows.Forms;
using Buddy.Models;

namespace Buddy.Views
{

    /// <summary>
    /// Proporciona métodos auxiliares para presentar información
    /// relacionada con las rutinas de entrenamiento en Buddy.
    /// Permite convertir objetivos, niveles de dificultad y días
    /// de entrenamiento en textos legibles, llenar controles
    /// de selección y formatear pesos recomendados.
    /// </summary>
    internal static class TextosRutina
    {

        /// <summary>
        /// Obtiene la representación en texto del objetivo
        /// de una rutina de entrenamiento.
        /// </summary>
        /// <param name="objetivo">
        /// Objetivo de la rutina que se desea mostrar.
        /// </param>
        /// <returns>
        /// Texto correspondiente al objetivo de entrenamiento.
        /// </returns>
        public static string Texto(ObjetivoRutina objetivo) => objetivo switch
        {
            ObjetivoRutina.AumentoMasaMuscular => "Aumento de masa muscular",
            ObjetivoRutina.PerdidaGrasa => "Pérdida de grasa",
            ObjetivoRutina.MejoraResistencia => "Mejora de resistencia",
            ObjetivoRutina.DesarrolloFuerza => "Desarrollo de fuerza",
            ObjetivoRutina.AcondicionamientoGeneral => "Acondicionamiento general",
            _ => objetivo.ToString()
        };


        /// <summary>
        /// Obtiene la representación en texto del nivel
        /// de dificultad de una rutina.
        /// </summary>
        /// <param name="dificultad">
        /// Nivel de dificultad que se desea mostrar.
        /// </param>
        /// <returns>
        /// Texto correspondiente al nivel de dificultad.
        /// </returns>
        public static string Texto(NivelDificultad dificultad) => dificultad switch
        {
            NivelDificultad.Principiante => "Principiante",
            NivelDificultad.Intermedio => "Intermedio",
            NivelDificultad.Avanzado => "Avanzado",
            _ => dificultad.ToString()
        };


        /// <summary>
        /// Obtiene el nombre en español de un día
        /// de la semana utilizado en las rutinas.
        /// </summary>
        /// <param name="dia">
        /// Día de la semana que se desea mostrar.
        /// </param>
        /// <returns>
        /// Nombre del día de la semana en español.
        /// </returns>
        public static string Texto(DiaSemana dia) => dia switch
        {
            DiaSemana.Lunes => "Lunes",
            DiaSemana.Martes => "Martes",
            DiaSemana.Miercoles => "Miércoles",
            DiaSemana.Jueves => "Jueves",
            DiaSemana.Viernes => "Viernes",
            DiaSemana.Sabado => "Sábado",
            DiaSemana.Domingo => "Domingo",
            _ => dia.ToString()
        };


        /// <summary>
        /// Llena una lista desplegable con los objetivos
        /// de entrenamiento disponibles en el sistema.
        /// Limpia las opciones anteriores y deja la lista
        /// sin una selección inicial.
        /// </summary>
        /// <param name="combo">
        /// Control ComboBox que recibirá los objetivos de entrenamiento.
        /// </param>
        public static void LlenarObjetivos(ComboBox combo)
        {
            combo.Items.Clear();
            foreach (ObjetivoRutina objetivo in Enum.GetValues<ObjetivoRutina>())
                combo.Items.Add(new OpcionLista<ObjetivoRutina>(objetivo, Texto(objetivo)));
            combo.SelectedIndex = -1;
        }


        /// <summary>
        /// Llena una lista desplegable con los niveles
        /// de dificultad disponibles para las rutinas.
        /// Limpia las opciones anteriores y deja la lista
        /// sin una selección inicial.
        /// </summary>
        /// <param name="combo">
        /// Control ComboBox que recibirá los niveles de dificultad.
        /// </param>
        public static void LlenarDificultades(ComboBox combo)
        {
            combo.Items.Clear();
            foreach (NivelDificultad dificultad in Enum.GetValues<NivelDificultad>())
                combo.Items.Add(new OpcionLista<NivelDificultad>(dificultad, Texto(dificultad)));
            combo.SelectedIndex = -1;
        }


        /// <summary>
        /// Llena una lista de selección múltiple con los días
        /// de la semana disponibles para programar entrenamientos.
        /// Limpia las opciones anteriores antes de agregar los días.
        /// </summary>
        /// <param name="lista">
        /// Control CheckedListBox que recibirá los días de entrenamiento.
        /// </param>
        public static void LlenarDias(CheckedListBox lista)
        {
            lista.Items.Clear();
            foreach (DiaSemana dia in Enum.GetValues<DiaSemana>())
                lista.Items.Add(new OpcionLista<DiaSemana>(dia, Texto(dia)));
        }


        /// <summary>
        /// Formatea un peso recomendado en kilogramos
        /// para mostrarlo en los formularios de rutinas.
        /// </summary>
        /// <param name="pesoKg">
        /// Peso recomendado en kilogramos, que puede ser nulo.
        /// </param>
        /// <returns>
        /// Peso formateado con hasta dos decimales y la unidad "kg",
        /// o un guion largo si no se especificó un peso.
        /// </returns>
        public static string FormatearPeso(decimal? pesoKg) =>
            pesoKg.HasValue ? $"{pesoKg.Value:0.##} kg" : "—";
    }
}
