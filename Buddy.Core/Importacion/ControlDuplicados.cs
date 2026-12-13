using System;
using System.Collections.Generic;

namespace Buddy.Importacion
{
    /// <summary>
    /// Detecta los valores que se repiten dentro de un mismo archivo CSV, por ejemplo dos filas con el mismo
    /// nombre de usuario. Solo compara las filas del archivo entre sí: los duplicados contra los registros
    /// ya guardados los siguen detectando los controladores.
    /// </summary>
    /// <remarks>
    /// Los valores se comparan sin espacios al inicio ni al final y sin distinguir mayúsculas, igual que
    /// los controladores. Una fila rechazada no reserva sus valores, así que no impide importar otra fila.
    /// </remarks>
    public sealed class ControlDuplicados
    {
        // Para cada columna, la línea donde apareció por primera vez cada valor.
        private readonly Dictionary<string, Dictionary<string, int>> lineasPorColumna = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Comprueba que ninguno de los valores de la fila haya aparecido en una fila anterior y,
        /// si no se repiten, los reserva para las filas siguientes.
        /// </summary>
        /// <param name="linea">Línea donde comienza la fila.</param>
        /// <param name="valores">Columna y valor de cada dato que no puede repetirse.</param>
        /// <exception cref="ArgumentNullException">Los valores son null.</exception>
        /// <exception cref="ArgumentException">
        /// Algún valor ya aparece en una fila anterior; el mensaje indica la columna y la línea.
        /// En ese caso no se reserva ningún valor de la fila.
        /// </exception>
        public void Verificar(int linea, params (string Columna, string Valor)[] valores)
        {
            ArgumentNullException.ThrowIfNull(valores);

            foreach ((string columna, string valor) in valores)
            {
                if (lineasPorColumna.TryGetValue(columna, out Dictionary<string, int>? lineas) &&
                    lineas.TryGetValue(valor.Trim(), out int anterior))
                    throw new ArgumentException(
                        $"El valor de la columna \"{columna}\" se repite en el archivo: ya aparece en la línea {anterior}.");
            }

            foreach ((string columna, string valor) in valores)
            {
                if (!lineasPorColumna.TryGetValue(columna, out Dictionary<string, int>? lineas))
                {
                    lineas = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    lineasPorColumna.Add(columna, lineas);
                }

                lineas.TryAdd(valor.Trim(), linea);
            }
        }
    }
}
