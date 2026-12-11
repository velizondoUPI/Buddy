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



        /// <summary>
        /// Inicializa el repositorio JSON y establece la ubicación
        /// del archivo utilizado para almacenar los registros.
        /// Si no se proporciona una carpeta, utiliza la carpeta
        /// Buddy dentro de los datos locales de la aplicación.
        /// </summary>
        /// <param name="nombreArchivo">
        /// Nombre del archivo JSON que almacenará los registros.
        /// </param>
        /// <param name="nombreRegistros">
        /// Descripción de los registros utilizada en los mensajes de error.
        /// </param>
        /// <param name="carpetaDatos">
        /// Ruta opcional de la carpeta donde se almacenarán los archivos.
        /// Si es null, se utiliza la ubicación predeterminada de Buddy.
        /// </param>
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


        /// <summary>
        /// Carga los registros almacenados en el archivo JSON principal.
        /// Si el archivo principal no puede leerse, intenta recuperar
        /// la información desde una copia de respaldo.
        /// Si no existen archivos, devuelve una lista vacía.
        /// </summary>
        /// <returns>
        /// Lista de registros recuperados del archivo principal
        /// o de su respaldo, o una lista vacía si ambos archivos
        /// no existen.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar los registros
        /// desde el archivo principal ni desde una copia de respaldo.
        /// </exception>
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


        /// <summary>
        /// Guarda una lista de registros en formato JSON.
        /// Primero escribe los datos en un archivo temporal
        /// y posteriormente reemplaza o crea el archivo principal.
        /// Cuando reemplaza un archivo existente, conserva una
        /// copia de respaldo para facilitar la recuperación.
        /// </summary>
        /// <param name="registros">
        /// Lista de registros que se desea almacenar.
        /// </param>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando los datos fueron recuperados desde
        /// una copia de respaldo y el guardado está bloqueado
        /// por seguridad.
        /// </exception>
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
