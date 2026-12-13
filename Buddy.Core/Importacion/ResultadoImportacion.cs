using System;
using System.Collections.Generic;
using System.Linq;

namespace Buddy.Importacion
{
    /// <summary>
    /// Registro de un archivo CSV que se importó correctamente.
    /// </summary>
    /// <param name="Linea">Línea del archivo donde comienza el registro.</param>
    /// <param name="Identificador">Dato que permite reconocer el registro, por ejemplo su nombre de usuario.</param>
    public sealed record RegistroImportado(int Linea, string Identificador);

    /// <summary>
    /// Registro de un archivo CSV que no se importó, con el motivo que puede mostrarse a la persona.
    /// </summary>
    /// <param name="Linea">Línea del archivo donde comienza el registro.</param>
    /// <param name="Identificador">
    /// Dato que permite reconocer el registro, o una cadena vacía si no se pudo obtener.
    /// </param>
    /// <param name="Motivo">Explicación del rechazo.</param>
    public sealed record RegistroRechazado(int Linea, string Identificador, string Motivo);

    /// <summary>
    /// Resumen de una importación: qué registros se aceptaron y cuáles se rechazaron, con su motivo.
    /// Se construye durante la importación y nunca se guarda.
    /// </summary>
    /// <remarks>
    /// No contiene contraseñas ni otros datos sensibles: solo la línea, un identificador y el motivo.
    /// </remarks>
    public sealed class ResultadoImportacion
    {
        private readonly List<RegistroImportado> importados = new();
        private readonly List<RegistroRechazado> rechazados = new();

        /// <summary>Registros importados, ordenados por línea.</summary>
        public IReadOnlyList<RegistroImportado> Importados =>
            importados.OrderBy(r => r.Linea).ToList().AsReadOnly();

        /// <summary>Registros rechazados, ordenados por línea.</summary>
        public IReadOnlyList<RegistroRechazado> Rechazados =>
            rechazados.OrderBy(r => r.Linea).ToList().AsReadOnly();

        /// <summary>Cantidad total de registros procesados, importados o rechazados.</summary>
        public int TotalProcesados => importados.Count + rechazados.Count;

        /// <summary>
        /// Anota un registro importado.
        /// </summary>
        /// <param name="linea">Línea donde comienza el registro, mayor que cero.</param>
        /// <param name="identificador">Dato que permite reconocer el registro.</param>
        /// <exception cref="ArgumentOutOfRangeException">La línea es menor o igual a cero.</exception>
        /// <exception cref="ArgumentNullException">El identificador es null.</exception>
        public void AgregarImportado(int linea, string identificador)
        {
            ValidarLinea(linea);
            ArgumentNullException.ThrowIfNull(identificador);
            importados.Add(new RegistroImportado(linea, identificador.Trim()));
        }

        /// <summary>
        /// Anota un registro rechazado.
        /// </summary>
        /// <param name="linea">Línea donde comienza el registro, mayor que cero.</param>
        /// <param name="identificador">Dato que permite reconocer el registro, o una cadena vacía.</param>
        /// <param name="motivo">Explicación del rechazo; no puede estar vacía.</param>
        /// <exception cref="ArgumentOutOfRangeException">La línea es menor o igual a cero.</exception>
        /// <exception cref="ArgumentNullException">El identificador o el motivo es null.</exception>
        /// <exception cref="ArgumentException">El motivo está vacío.</exception>
        public void AgregarRechazado(int linea, string identificador, string motivo)
        {
            ValidarLinea(linea);
            ArgumentNullException.ThrowIfNull(identificador);
            ArgumentException.ThrowIfNullOrWhiteSpace(motivo);
            rechazados.Add(new RegistroRechazado(linea, identificador.Trim(), motivo.Trim()));
        }

        /// <summary>
        /// Anota los registros que el lector ya rechazó, por ejemplo filas con una cantidad incorrecta de valores.
        /// </summary>
        /// <param name="registros">Registros rechazados por el lector.</param>
        /// <exception cref="ArgumentNullException">La colección es null.</exception>
        public void AgregarRechazados(IEnumerable<RegistroRechazado> registros)
        {
            ArgumentNullException.ThrowIfNull(registros);
            foreach (RegistroRechazado registro in registros)
                AgregarRechazado(registro.Linea, registro.Identificador, registro.Motivo);
        }

        private static void ValidarLinea(int linea)
        {
            if (linea <= 0)
                throw new ArgumentOutOfRangeException(nameof(linea));
        }
    }
}
