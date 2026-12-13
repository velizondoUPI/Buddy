using System;
using System.Collections.Generic;

namespace Buddy.Importacion
{
    /// <summary>
    /// Contenido de un archivo CSV con la estructura ya verificada por <see cref="LectorCsv"/>.
    /// </summary>
    /// <param name="Filas">Filas de datos con todos sus valores, en el orden del archivo.</param>
    /// <param name="FilasRechazadas">
    /// Filas que no se pueden procesar porque no tienen la cantidad de valores que define el encabezado.
    /// </param>
    public sealed record ArchivoCsv(IReadOnlyList<FilaCsv> Filas, IReadOnlyList<RegistroRechazado> FilasRechazadas);

    /// <summary>
    /// Fila de datos de un archivo CSV. Sus valores se obtienen por el nombre de la columna, sin distinguir
    /// mayúsculas, y se conservan tal como venían en el archivo: <see cref="CamposCsv"/> los limpia y valida.
    /// </summary>
    public sealed class FilaCsv
    {
        private readonly Dictionary<string, string> valores;

        /// <summary>
        /// Crea una fila con sus valores.
        /// </summary>
        /// <param name="linea">Línea del archivo donde comienza la fila, mayor que cero.</param>
        /// <param name="valores">Valor de cada columna, identificado por el nombre de la columna.</param>
        /// <exception cref="ArgumentOutOfRangeException">La línea es menor o igual a cero.</exception>
        /// <exception cref="ArgumentNullException">Los valores son null.</exception>
        public FilaCsv(int linea, IReadOnlyDictionary<string, string> valores)
        {
            if (linea <= 0)
                throw new ArgumentOutOfRangeException(nameof(linea));
            ArgumentNullException.ThrowIfNull(valores);

            Linea = linea;
            this.valores = new Dictionary<string, string>(valores, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Línea del archivo donde comienza la fila.</summary>
        public int Linea { get; }

        /// <summary>
        /// Obtiene el valor de una columna tal como aparece en el archivo.
        /// </summary>
        /// <param name="columna">Nombre de la columna.</param>
        /// <returns>El valor, que puede ser una cadena vacía.</returns>
        /// <exception cref="KeyNotFoundException">
        /// La columna no forma parte del archivo. Indica un error de programación, no un dato inválido.
        /// </exception>
        public string Valor(string columna) =>
            valores.TryGetValue(columna, out string? valor)
                ? valor
                : throw new KeyNotFoundException($"La columna \"{columna}\" no forma parte del archivo.");
    }
}
