using System;
using System.Linq;
using System.Windows.Forms;
using Buddy.Models;

namespace Buddy.Views
{

    /// <summary>
    /// Proporciona métodos auxiliares para presentar y seleccionar
    /// información relacionada con los entrenadores en los formularios
    /// del sistema Buddy.
    /// Permite convertir valores enumerados en textos legibles,
    /// formatear teléfonos y gestionar opciones de listas desplegables.
    /// </summary>

    internal static class TextosEntrenador
    {

        /// <summary>
        /// Representa la opción utilizada para incluir todos los valores
        /// disponibles en una lista desplegable.
        /// </summary>
        public const string OpcionTodos = "Todos";


        /// <summary>
        /// Obtiene la representación en texto de un tipo de entrenador.
        /// </summary>
        /// <param name="tipo">
        /// Tipo de entrenador que se desea mostrar.
        /// </param>
        /// <returns>
        /// Texto correspondiente al tipo de entrenador.
        /// </returns>
        public static string Texto(TipoEntrenador tipo) => tipo switch
        {
            TipoEntrenador.EntrenadorPersonal => "Entrenador personal",
            TipoEntrenador.InstructorClasesGrupales => "Instructor de clases grupales",
            _ => tipo.ToString()
        };


        /// <summary>
        /// Obtiene la representación en texto de una especialidad
        /// de entrenador.
        /// </summary>
        /// <param name="especialidad">
        /// Especialidad del entrenador que se desea mostrar.
        /// </param>
        /// <returns>
        /// Texto correspondiente a la especialidad del entrenador.
        /// </returns>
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


        /// <summary>
        /// Obtiene la representación en texto del estado
        /// de una cuenta registrada en el sistema.
        /// </summary>
        /// <param name="estado">
        /// Estado de la cuenta que se desea mostrar.
        /// </param>
        /// <returns>
        /// Texto correspondiente al estado de la cuenta.
        /// </returns>
        public static string Texto(EstadoCuenta estado) => estado switch
        {
            EstadoCuenta.Activo => "Activo",
            EstadoCuenta.Inactivo => "Inactivo",
            _ => estado.ToString()
        };



        /// <summary>
        /// Formatea un número telefónico de ocho dígitos
        /// agregando un guion después del cuarto dígito.
        /// Si el número no cumple con el formato esperado,
        /// devuelve el texto original.
        /// </summary>
        /// <param name="telefono">
        /// Número telefónico que se desea formatear.
        /// </param>
        /// <returns>
        /// Número telefónico formateado o su valor original.
        /// Si es nulo, devuelve una cadena vacía.
        /// </returns>
        public static string FormatearTelefono(string telefono)
        {
            if (telefono != null && telefono.Length == 8 && telefono.All(char.IsAsciiDigit))
                return $"{telefono[..4]}-{telefono[4..]}";

            return telefono ?? string.Empty;
        }


        /// <summary>
        /// Llena una lista desplegable con los tipos de entrenadores
        /// disponibles en el sistema.
        /// </summary>
        /// <param name="combo">
        /// Control ComboBox que recibirá las opciones.
        /// </param>
        /// <param name="incluirTodos">
        /// Indica si se debe agregar la opción "Todos"
        /// al inicio de la lista.
        /// </param>
        public static void LlenarTipos(ComboBox combo, bool incluirTodos = false)
        {
            LlenarLista(combo, Enum.GetValues<TipoEntrenador>(), Texto, incluirTodos);
        }



        /// <summary>
        /// Llena una lista desplegable con las especialidades
        /// de entrenadores disponibles en el sistema.
        /// </summary>
        /// <param name="combo">
        /// Control ComboBox que recibirá las especialidades.
        /// </param>
        /// <param name="incluirTodos">
        /// Indica si se debe agregar la opción "Todos"
        /// al inicio de la lista.
        /// </param>
        public static void LlenarEspecialidades(ComboBox combo, bool incluirTodos = false)
        {
            LlenarLista(combo, Enum.GetValues<EspecialidadEntrenador>(), Texto, incluirTodos);
        }


        /// <summary>
        /// Obtiene el valor enumerado asociado a la opción
        /// seleccionada en una lista desplegable.
        /// </summary>
        /// <typeparam name="T">
        /// Tipo de enumeración utilizado por las opciones.
        /// </typeparam>
        /// <param name="combo">
        /// Control ComboBox del cual se obtendrá el valor seleccionado.
        /// </param>
        /// <returns>
        /// Valor enumerado seleccionado o null si no existe
        /// una opción válida seleccionada.
        /// </returns>
        public static T? ValorSeleccionado<T>(ComboBox combo) where T : struct, Enum
        {
            return combo.SelectedItem is OpcionLista<T> opcion ? opcion.Valor : null;
        }


        /// <summary>
        /// Selecciona en una lista desplegable la opción
        /// que corresponde al valor enumerado indicado.
        /// Si no encuentra una coincidencia, elimina la selección.
        /// </summary>
        /// <typeparam name="T">
        /// Tipo de enumeración utilizado por las opciones.
        /// </typeparam>
        /// <param name="combo">
        /// Control ComboBox donde se realizará la selección.
        /// </param>
        /// <param name="valor">
        /// Valor enumerado que se desea seleccionar.
        /// </param>
        public static void SeleccionarValor<T>(ComboBox combo, T valor) where T : struct, Enum
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                if (combo.Items[i] is OpcionLista<T> opcion &&
                    opcion.Valor.Equals(valor))
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }

            combo.SelectedIndex = -1;
        }

        private static void LlenarLista<T>(
            ComboBox combo,
            T[] valores,
            Func<T, string> obtenerTexto,
            bool incluirTodos) where T : struct, Enum
        {
            combo.Items.Clear();

            if (incluirTodos)
                combo.Items.Add(OpcionTodos);

            foreach (T valor in valores)
                combo.Items.Add(new OpcionLista<T>(valor, obtenerTexto(valor)));

            combo.SelectedIndex = incluirTodos ? 0 : -1;
        }
    }



    /// <summary>
    /// Representa una opción de lista desplegable que asocia
    /// un valor enumerado con su descripción en texto.
    /// </summary>
    /// <typeparam name="T">
    /// Tipo de enumeración asociado a la opción.
    /// </typeparam>
    internal sealed class OpcionLista<T> where T : struct, Enum
    {

        /// <summary>
        /// Obtiene el valor enumerado asociado a la opción.
        /// </summary>
        public T Valor { get; }


        /// <summary>
        /// Obtiene el texto que representa la opción
        /// en la lista desplegable.
        /// </summary>
        public string Texto { get; }


        /// <summary>
        /// Inicializa una opción de lista con su valor
        /// enumerado y su descripción en texto.
        /// </summary>
        /// <param name="valor">
        /// Valor enumerado asociado a la opción.
        /// </param>
        /// <param name="texto">
        /// Descripción que se mostrará en la lista desplegable.
        /// </param>
        public OpcionLista(T valor, string texto)
        {
            Valor = valor;
            Texto = texto;
        }


        /// <summary>
        /// Devuelve la descripción en texto de la opción.
        /// </summary>
        /// <returns>
        /// Texto asociado al valor de la opción.
        /// </returns>
        public override string ToString() => Texto;
    }
}
