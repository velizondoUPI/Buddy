using System;
using System.Globalization;
using System.Linq;

namespace Buddy.Importacion
{
    /// <summary>
    /// Convierte los valores de una <see cref="FilaCsv"/> en textos, números, fechas y enumerados,
    /// con las mismas reglas para todos los archivos de la carga inicial.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Formatos admitidos, independientes de la configuración regional del equipo: números enteros sin
    /// separador de miles; decimales con punto (61.5); fechas con formato año-mes-día (1998-04-12);
    /// enumerados con su nombre interno, sin distinguir mayúsculas (EntrenadorPersonal).
    /// </para>
    /// <para>
    /// Un valor ausente o con formato incorrecto lanza <see cref="ArgumentException"/> con un mensaje que
    /// nombra la columna y puede mostrarse: el importador lo anota como motivo de rechazo de la fila.
    /// Las reglas propias de cada registro (rangos, longitudes, duplicados) las siguen aplicando los
    /// controladores y los modelos.
    /// </para>
    /// </remarks>
    public static class CamposCsv
    {
        /// <summary>Formato de las fechas en los archivos CSV.</summary>
        public const string FormatoFecha = "yyyy-MM-dd";

        /// <summary>
        /// Obtiene un texto obligatorio sin espacios al inicio ni al final.
        /// </summary>
        /// <param name="fila">Fila que contiene el valor.</param>
        /// <param name="columna">Nombre de la columna.</param>
        /// <returns>El texto limpio.</returns>
        /// <exception cref="ArgumentException">El valor está vacío.</exception>
        public static string Texto(FilaCsv fila, string columna)
        {
            string? valor = TextoOpcional(fila, columna);
            return valor ?? throw ValorObligatorio(columna);
        }

        /// <summary>
        /// Obtiene un texto opcional sin espacios al inicio ni al final.
        /// </summary>
        /// <param name="fila">Fila que contiene el valor.</param>
        /// <param name="columna">Nombre de la columna.</param>
        /// <returns>El texto limpio, o null si el valor está vacío.</returns>
        public static string? TextoOpcional(FilaCsv fila, string columna)
        {
            ArgumentNullException.ThrowIfNull(fila);
            string valor = fila.Valor(columna).Trim();
            return valor.Length == 0 ? null : valor;
        }

        /// <summary>
        /// Obtiene un número entero obligatorio, por ejemplo 12 o -3.
        /// </summary>
        /// <param name="fila">Fila que contiene el valor.</param>
        /// <param name="columna">Nombre de la columna.</param>
        /// <returns>El número leído.</returns>
        /// <exception cref="ArgumentException">El valor está vacío o no es un número entero.</exception>
        public static int Entero(FilaCsv fila, string columna)
        {
            string valor = Texto(fila, columna);
            if (!int.TryParse(valor, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int numero))
                throw new ArgumentException($"La columna \"{columna}\" debe contener un número entero, por ejemplo 12.");
            return numero;
        }

        /// <summary>
        /// Obtiene un número decimal obligatorio con punto decimal, por ejemplo 61.5.
        /// </summary>
        /// <param name="fila">Fila que contiene el valor.</param>
        /// <param name="columna">Nombre de la columna.</param>
        /// <returns>El número leído.</returns>
        /// <exception cref="ArgumentException">El valor está vacío o no es un número decimal válido.</exception>
        public static decimal Decimal(FilaCsv fila, string columna) =>
            DecimalOpcional(fila, columna) ?? throw ValorObligatorio(columna);

        /// <summary>
        /// Obtiene un número decimal opcional con punto decimal, por ejemplo 61.5.
        /// </summary>
        /// <param name="fila">Fila que contiene el valor.</param>
        /// <param name="columna">Nombre de la columna.</param>
        /// <returns>El número leído, o null si el valor está vacío.</returns>
        /// <exception cref="ArgumentException">El valor no es un número decimal válido.</exception>
        public static decimal? DecimalOpcional(FilaCsv fila, string columna)
        {
            string? valor = TextoOpcional(fila, columna);
            if (valor == null)
                return null;

            if (decimal.TryParse(valor, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out decimal numero))
                return numero;

            string mensaje = valor.Contains(',')
                ? $"La columna \"{columna}\" debe usar punto decimal, por ejemplo 61.5."
                : $"La columna \"{columna}\" debe contener un número, por ejemplo 61.5.";
            throw new ArgumentException(mensaje);
        }

        /// <summary>
        /// Obtiene una fecha obligatoria con formato año-mes-día, por ejemplo 1998-04-12.
        /// </summary>
        /// <param name="fila">Fila que contiene el valor.</param>
        /// <param name="columna">Nombre de la columna.</param>
        /// <returns>La fecha leída, sin hora.</returns>
        /// <exception cref="ArgumentException">El valor está vacío, no tiene el formato indicado o no es una fecha real.</exception>
        public static DateTime Fecha(FilaCsv fila, string columna)
        {
            string valor = Texto(fila, columna);
            if (!DateTime.TryParseExact(valor, FormatoFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime fecha))
                throw new ArgumentException(
                    $"La columna \"{columna}\" debe contener una fecha válida con formato año-mes-día, por ejemplo 1998-04-12.");
            return fecha;
        }

        /// <summary>
        /// Obtiene un valor obligatorio de una enumeración a partir de su nombre, sin distinguir mayúsculas.
        /// No se aceptan números, para que un valor como "7" no se confunda con un valor válido.
        /// </summary>
        /// <typeparam name="T">Enumeración esperada.</typeparam>
        /// <param name="fila">Fila que contiene el valor.</param>
        /// <param name="columna">Nombre de la columna.</param>
        /// <returns>El valor de la enumeración.</returns>
        /// <exception cref="ArgumentException">El valor está vacío o no es un nombre de la enumeración.</exception>
        public static T Enumerado<T>(FilaCsv fila, string columna) where T : struct, Enum
        {
            string valor = Texto(fila, columna);
            string? nombre = Enum.GetNames<T>().FirstOrDefault(n => n.Equals(valor, StringComparison.OrdinalIgnoreCase));
            if (nombre == null)
                throw new ArgumentException(
                    $"La columna \"{columna}\" tiene un valor no válido. Valores permitidos: {string.Join(", ", Enum.GetNames<T>())}.");
            return Enum.Parse<T>(nombre);
        }

        private static ArgumentException ValorObligatorio(string columna) =>
            new($"La columna \"{columna}\" es obligatoria.");
    }
}
