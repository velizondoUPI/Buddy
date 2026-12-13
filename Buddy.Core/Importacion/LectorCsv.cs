using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Buddy.Importacion
{
    /// <summary>
    /// Lee archivos CSV de la carga inicial y verifica su estructura antes de procesar cualquier registro.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Formato admitido: UTF-8, con o sin BOM; valores separados por comas; una primera fila con los
    /// encabezados; valores entre comillas dobles cuando contienen comas, comillas o saltos de línea, y las
    /// comillas internas escritas dobles (""), según la norma RFC 4180. Las líneas en blanco se ignoran.
    /// </para>
    /// <para>
    /// Un problema de estructura del archivo (vacío, demasiado grande, mal codificado, con encabezados
    /// incorrectos, sin registros, con demasiados registros o con comillas mal cerradas) lanza
    /// <see cref="ArgumentException"/> con un mensaje que puede mostrarse: el archivo completo se rechaza.
    /// Una fila con una cantidad incorrecta de valores solo rechaza esa fila.
    /// </para>
    /// <para>No lee ni escribe archivos del disco: recibe el contenido ya cargado.</para>
    /// </remarks>
    public static class LectorCsv
    {
        /// <summary>Tamaño máximo del archivo: 1 MB.</summary>
        public const int TamanoMaximoBytes = 1_048_576;

        /// <summary>Cantidad máxima de registros por archivo, sin contar los encabezados.</summary>
        public const int MaximoRegistros = 1000;

        /// <summary>Mensaje para un archivo sin contenido.</summary>
        public const string MensajeArchivoVacio = "El archivo está vacío.";

        /// <summary>Mensaje para un archivo que solo tiene los encabezados.</summary>
        public const string MensajeSinRegistros = "El archivo no contiene registros: solo tiene la fila de encabezados.";

        /// <summary>Mensaje para un archivo que no está codificado en UTF-8.</summary>
        public const string MensajeCodificacionInvalida =
            "El archivo no está codificado en UTF-8. Guárdelo como \"CSV UTF-8 (delimitado por comas)\".";

        /// <summary>Mensaje para un archivo separado por punto y coma.</summary>
        public const string MensajeSeparadorPuntoYComa =
            "El archivo usa punto y coma como separador. Guárdelo como \"CSV UTF-8 (delimitado por comas)\".";

        private static readonly byte[] marcaUtf8 = { 0xEF, 0xBB, 0xBF };

        // Lanza una excepción ante bytes que no son UTF-8 válido, en lugar de reemplazarlos por "�".
        private static readonly UTF8Encoding utf8Estricto = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        /// <summary>
        /// Lee el contenido de un archivo CSV y verifica que su encabezado tenga exactamente las columnas indicadas,
        /// en cualquier orden y sin distinguir mayúsculas.
        /// </summary>
        /// <param name="contenido">Bytes del archivo.</param>
        /// <param name="columnas">Columnas obligatorias del archivo; no se admiten otras.</param>
        /// <returns>Las filas de datos y las filas rechazadas por tener una cantidad incorrecta de valores.</returns>
        /// <exception cref="ArgumentNullException">El contenido o las columnas son null.</exception>
        /// <exception cref="ArgumentException">
        /// El archivo tiene un problema de estructura, o la definición de columnas está vacía o repetida.
        /// </exception>
        public static ArchivoCsv Leer(byte[] contenido, IReadOnlyList<string> columnas)
        {
            ArgumentNullException.ThrowIfNull(contenido);
            ValidarDefinicion(columnas);

            List<RegistroCsv> registros = AnalizadorCsv.Analizar(Decodificar(contenido));
            if (registros.Count == 0)
                throw new ArgumentException(MensajeArchivoVacio);

            string[] nombres = UbicarColumnas(registros[0].Valores, columnas);
            List<RegistroCsv> datos = registros.Skip(1).ToList();

            if (datos.Count == 0)
                throw new ArgumentException(MensajeSinRegistros);
            if (datos.Count > MaximoRegistros)
                throw new ArgumentException(
                    $"El archivo tiene {datos.Count} registros; el máximo permitido es {MaximoRegistros}.");

            List<FilaCsv> filas = new();
            List<RegistroRechazado> rechazadas = new();
            foreach (RegistroCsv registro in datos)
            {
                if (registro.Valores.Count == nombres.Length)
                    filas.Add(new FilaCsv(registro.Linea, nombres.Zip(registro.Valores).ToDictionary(p => p.First, p => p.Second)));
                else
                    rechazadas.Add(new RegistroRechazado(registro.Linea, string.Empty,
                        $"La fila tiene {registro.Valores.Count} valores y el encabezado define {nombres.Length} columnas."));
            }

            return new ArchivoCsv(filas.AsReadOnly(), rechazadas.AsReadOnly());
        }

        private static void ValidarDefinicion(IReadOnlyList<string> columnas)
        {
            ArgumentNullException.ThrowIfNull(columnas);
            if (columnas.Count == 0 || columnas.Any(string.IsNullOrWhiteSpace) ||
                columnas.Distinct(StringComparer.OrdinalIgnoreCase).Count() != columnas.Count)
                throw new ArgumentException("La definición de columnas no es válida.", nameof(columnas));
        }

        // Comprueba el tamaño, quita el BOM y rechaza los bytes que no son UTF-8.
        private static string Decodificar(byte[] contenido)
        {
            if (contenido.Length == 0)
                throw new ArgumentException(MensajeArchivoVacio);
            if (contenido.Length > TamanoMaximoBytes)
                throw new ArgumentException("El archivo supera el tamaño máximo permitido de 1 MB.");

            int inicio = contenido.AsSpan().StartsWith(marcaUtf8) ? marcaUtf8.Length : 0;
            try
            {
                return utf8Estricto.GetString(contenido, inicio, contenido.Length - inicio);
            }
            catch (DecoderFallbackException)
            {
                throw new ArgumentException(MensajeCodificacionInvalida);
            }
        }

        // Verifica el encabezado y devuelve, para cada posición del archivo, el nombre de la columna tal como se definió.
        private static string[] UbicarColumnas(IReadOnlyList<string> encabezado, IReadOnlyList<string> columnas)
        {
            List<string> nombres = encabezado.Select(n => n.Trim()).ToList();

            if (nombres.Count == 1 && nombres[0].Contains(';'))
                throw new ArgumentException(MensajeSeparadorPuntoYComa);

            int sinNombre = nombres.FindIndex(string.IsNullOrEmpty);
            if (sinNombre >= 0)
                throw new ArgumentException($"La columna {sinNombre + 1} del encabezado no tiene nombre.");

            string? repetida = nombres.GroupBy(n => n, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault(g => g.Count() > 1)?.Key;
            if (repetida != null)
                throw new ArgumentException($"El encabezado repite la columna \"{repetida}\".");

            List<string> faltantes = columnas.Where(c => !nombres.Contains(c, StringComparer.OrdinalIgnoreCase)).ToList();
            if (faltantes.Count > 0)
                throw new ArgumentException($"Faltan columnas obligatorias en el encabezado: {string.Join(", ", faltantes)}.");

            List<string> desconocidas = nombres.Where(n => !columnas.Contains(n, StringComparer.OrdinalIgnoreCase)).ToList();
            if (desconocidas.Count > 0)
                throw new ArgumentException($"El encabezado contiene columnas no reconocidas: {string.Join(", ", desconocidas)}.");

            return nombres.Select(n => columnas.First(c => c.Equals(n, StringComparison.OrdinalIgnoreCase))).ToArray();
        }

        // Registro del archivo: la línea donde comienza y sus valores sin procesar.
        private sealed record RegistroCsv(int Linea, IReadOnlyList<string> Valores);

        /// <summary>
        /// Separa el texto en registros y valores siguiendo la norma RFC 4180, y lleva la cuenta de las líneas
        /// para que los mensajes indiquen dónde está cada problema.
        /// </summary>
        private sealed class AnalizadorCsv
        {
            private const string MensajeComillaInterna =
                "hay una comilla dentro de un valor. Encierre el valor entre comillas y escriba las comillas internas dobles (\"\").";

            private readonly string texto;
            private readonly List<RegistroCsv> registros = new();
            private readonly List<string> valores = new();
            private readonly StringBuilder campo = new();
            private int posicion;
            private int linea = 1;
            private int lineaRegistro = 1;
            private int lineaComilla;
            private bool enComillas;
            private bool campoEntreComillas;
            private bool comillaCerrada;

            private AnalizadorCsv(string texto) => this.texto = texto;

            public static List<RegistroCsv> Analizar(string texto)
            {
                AnalizadorCsv analizador = new(texto);
                analizador.Recorrer();
                return analizador.registros;
            }

            private void Recorrer()
            {
                while (posicion < texto.Length)
                {
                    char actual = texto[posicion++];
                    if (enComillas)
                        LeerEntreComillas(actual);
                    else
                        LeerFueraDeComillas(actual);
                }

                if (enComillas)
                    throw Error(lineaComilla, "hay una comilla que no se cerró.");

                TerminarRegistro();
            }

            private char Siguiente() => posicion < texto.Length ? texto[posicion] : '\0';

            private void LeerEntreComillas(char actual)
            {
                if (actual == '"')
                {
                    if (Siguiente() == '"')
                    {
                        campo.Append('"');
                        posicion++;
                    }
                    else
                    {
                        enComillas = false;
                        comillaCerrada = true;
                    }
                    return;
                }

                // Un salto de línea dentro de un valor entre comillas forma parte del valor.
                if (actual == '\n' || (actual == '\r' && Siguiente() != '\n'))
                    linea++;
                campo.Append(actual);
            }

            private void LeerFueraDeComillas(char actual)
            {
                switch (actual)
                {
                    case ',':
                        TerminarCampo();
                        break;
                    case '\r':
                        if (Siguiente() == '\n')
                            posicion++;
                        TerminarLinea();
                        break;
                    case '\n':
                        TerminarLinea();
                        break;
                    case '"':
                        AbrirComillas();
                        break;
                    default:
                        AgregarCaracter(actual);
                        break;
                }
            }

            // Una comilla solo puede abrir un valor; se admiten espacios antes de ella.
            private void AbrirComillas()
            {
                if (comillaCerrada || campoEntreComillas || !string.IsNullOrWhiteSpace(campo.ToString()))
                    throw Error(linea, MensajeComillaInterna);

                campo.Clear();
                enComillas = true;
                campoEntreComillas = true;
                lineaComilla = linea;
            }

            // Después de cerrar las comillas solo se admiten espacios hasta la coma o el salto de línea.
            private void AgregarCaracter(char actual)
            {
                if (comillaCerrada)
                {
                    if (actual is ' ' or '\t')
                        return;
                    throw Error(linea, "después de un valor entre comillas debe seguir una coma o un salto de línea.");
                }

                campo.Append(actual);
            }

            private void TerminarCampo()
            {
                valores.Add(campo.ToString());
                campo.Clear();
                campoEntreComillas = false;
                comillaCerrada = false;
            }

            private void TerminarLinea()
            {
                TerminarRegistro();
                linea++;
                lineaRegistro = linea;
            }

            // Una línea en blanco o con solo espacios no forma un registro.
            private void TerminarRegistro()
            {
                bool lineaEnBlanco = valores.Count == 0 && !campoEntreComillas && string.IsNullOrWhiteSpace(campo.ToString());
                TerminarCampo();
                if (!lineaEnBlanco)
                    registros.Add(new RegistroCsv(lineaRegistro, valores.ToList().AsReadOnly()));
                valores.Clear();
            }

            private static ArgumentException Error(int numeroLinea, string mensaje) =>
                new($"Línea {numeroLinea}: {mensaje}");
        }
    }
}
