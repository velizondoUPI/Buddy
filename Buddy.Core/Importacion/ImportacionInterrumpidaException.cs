using System;

namespace Buddy.Importacion
{
    /// <summary>
    /// Indica que una importación se detuvo porque no se pudieron guardar los datos (por ejemplo, un archivo
    /// bloqueado o un disco lleno). Los registros anteriores al error ya quedaron guardados.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="Resultado"/> contiene el resumen completo: los registros importados, la fila que no se pudo
    /// guardar y las filas que no llegaron a procesarse, cada una con su motivo.
    /// </para>
    /// <para>
    /// El mensaje puede mostrarse: no contiene rutas ni detalles internos. El error original se conserva en
    /// <see cref="Exception.InnerException"/> para registrarlo, no para mostrarlo.
    /// </para>
    /// </remarks>
    public sealed class ImportacionInterrumpidaException : InvalidOperationException
    {
        /// <summary>
        /// Crea la excepción con el resumen de lo ocurrido hasta el error.
        /// </summary>
        /// <param name="resultado">Resumen de la importación hasta el error.</param>
        /// <param name="linea">Línea de la fila que no se pudo guardar.</param>
        /// <param name="causa">Error original al guardar.</param>
        /// <exception cref="ArgumentNullException">El resultado o la causa son null.</exception>
        public ImportacionInterrumpidaException(ResultadoImportacion resultado, int linea, Exception causa)
            : base(CrearMensaje(resultado, linea), causa ?? throw new ArgumentNullException(nameof(causa)))
        {
            Resultado = resultado;
            Linea = linea;
        }

        /// <summary>Resumen de la importación hasta el error.</summary>
        public ResultadoImportacion Resultado { get; }

        /// <summary>Línea de la fila que no se pudo guardar.</summary>
        public int Linea { get; }

        private static string CrearMensaje(ResultadoImportacion resultado, int linea)
        {
            ArgumentNullException.ThrowIfNull(resultado);
            return $"La importación se detuvo en la línea {linea} porque no se pudieron guardar los datos. " +
                $"Se importaron {resultado.Importados.Count} registros antes del error; " +
                "las filas siguientes no se procesaron.";
        }
    }
}
