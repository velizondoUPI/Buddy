using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Buddy.Data
{

    /// <summary>
    /// Proporciona una implementación genérica para almacenar
    /// y recuperar registros del sistema Buddy mediante archivos JSON.
    /// Incluye mecanismos de respaldo, recuperación de datos
    /// y protección durante las operaciones de guardado.
    /// </summary>
    /// <typeparam name="T">
    /// Tipo de registro que será almacenado y recuperado.
    /// Debe ser un tipo de referencia.
    /// </typeparam>
    public abstract class RepositorioJson<T> where T : class
    {
        private readonly string rutaArchivo;

        
        private readonly string nombreRegistros;

        private static readonly JsonSerializerOptions opcionesJson = new()
        {
            WriteIndented = true,
            
            Converters = { new JsonStringEnumConverter() }
        };


        /// <summary>
        /// Obtiene un valor que indica si los registros fueron
        /// recuperados desde una copia de respaldo.
        /// Cuando es true, se bloquean las operaciones de guardado
        /// para proteger la información recuperada.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo { get; private set; } = false;



        protected RepositorioJson(
            string nombreArchivo,
            string nombreRegistros,
            string? carpetaDatos = null)
        {
            this.nombreRegistros = nombreRegistros;

            carpetaDatos ??= Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "Buddy"
            );

            Directory.CreateDirectory(carpetaDatos);

            rutaArchivo = Path.Combine(carpetaDatos, nombreArchivo);
        }


        protected List<T> Cargar()
        {
            string rutaRespaldo = rutaArchivo + ".bak";

            
            if (!File.Exists(rutaArchivo) &&
                !File.Exists(rutaRespaldo))
            {
                return new List<T>();
            }

            
            if (File.Exists(rutaArchivo))
            {
                try
                {
                    return Leer(rutaArchivo);
                }
                catch (Exception ex) when (EsErrorDeLectura(ex))
                {
                    // El archivo principal no se pudo leer: se intenta recuperar la copia de respaldo.
                }
            }

           
            if (File.Exists(rutaRespaldo))
            {
                try
                {
                    List<T> recuperados = Leer(rutaRespaldo);

                    DatosRecuperadosDelRespaldo = true;

                    return recuperados;
                }
                catch (Exception ex) when (EsErrorDeLectura(ex))
                {
                    throw new InvalidOperationException(
                        $"No se pudieron recuperar las {nombreRegistros}. " +
                        "El archivo principal y el respaldo " +
                        "no están disponibles o son inválidos.",
                        ex);
                }
            }

            throw new InvalidOperationException(
                $"No se pudieron recuperar las {nombreRegistros} " +
                "y no existe una copia de respaldo.");
        }


        protected void Guardar(List<T> registros)
        {
            if (DatosRecuperadosDelRespaldo)
            {
                throw new InvalidOperationException(
                    $"Las {nombreRegistros} fueron recuperadas desde una copia de respaldo. " +
                    "Por seguridad, no se permite guardar nuevos registros " +
                    "hasta revisar y restaurar el archivo principal.");
            }

            
            string contenido = JsonSerializer.Serialize(registros, opcionesJson);

            
            string rutaTemporal = rutaArchivo + ".tmp";

            try
            {
                
                File.WriteAllText(rutaTemporal, contenido);

                if (File.Exists(rutaArchivo))
                {
                    
                    File.Replace(
                        rutaTemporal,
                        rutaArchivo,
                        rutaArchivo + ".bak"
                    );
                }
                else
                {
                    
                    File.Move(rutaTemporal, rutaArchivo);
                }
            }
            finally
            {
                
                if (File.Exists(rutaTemporal))
                {
                    File.Delete(rutaTemporal);
                }
            }
        }

        private List<T> Leer(string ruta)
        {
            string contenido = File.ReadAllText(ruta);

            if (string.IsNullOrWhiteSpace(contenido))
            {
                throw new JsonException(
                    $"El archivo de {nombreRegistros} está vacío.");
            }

            List<T>? registros = JsonSerializer.Deserialize<List<T>>(contenido, opcionesJson);

            if (registros == null || registros.Exists(r => r is null))
            {
                throw new JsonException(
                    $"El archivo no contiene una lista válida de {nombreRegistros}.");
            }

            return registros;
        }

        private static bool EsErrorDeLectura(Exception ex) =>
            ex is JsonException ||
            ex is IOException ||
            ex is UnauthorizedAccessException ||
            ex is ArgumentException ||
            ex is NotSupportedException;
    }
}
