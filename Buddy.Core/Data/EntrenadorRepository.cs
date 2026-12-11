using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Buddy.Models;

namespace Buddy.Data
{

    /// <summary>
    /// Gestiona el almacenamiento y la recuperación de los entrenadores
    /// registrados en Buddy mediante archivos JSON.
    /// Utiliza archivos temporales y copias de respaldo
    /// para proteger la información almacenada.
    /// </summary>
    public class EntrenadorRepository
    {
        private readonly string rutaArchivo;

        private static readonly JsonSerializerOptions opcionesJson = new()
        {
            WriteIndented = true,
            
            Converters = { new JsonStringEnumConverter() }
        };


        /// <summary>
        /// Indica si los datos de los entrenadores fueron recuperados
        /// desde una copia de respaldo debido a un problema
        /// con el archivo principal.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo { get; private set; } = false;



        /// <summary>
        /// Inicializa el repositorio de entrenadores y configura
        /// la carpeta donde se almacenará el archivo JSON.
        /// Si no se proporciona una ruta, utiliza la carpeta
        /// de datos locales de la aplicación Buddy.
        /// </summary>
        /// <param name="carpetaDatos">
        /// Ruta opcional de la carpeta donde se almacenarán los datos.
        /// Si es null, se utiliza la ubicación predeterminada de Buddy.
        /// </param>
        public EntrenadorRepository(string? carpetaDatos = null)
        {
            carpetaDatos ??= Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "Buddy"
            );

            Directory.CreateDirectory(carpetaDatos);

            rutaArchivo = Path.Combine(carpetaDatos, "entrenadores.json");
        }



        /// <summary>
        /// Carga los entrenadores almacenados en el archivo JSON principal.
        /// Si el archivo principal no puede leerse, intenta recuperar
        /// la información desde una copia de respaldo.
        /// Si no existen archivos de datos, devuelve una lista vacía.
        /// </summary>
        /// <returns>
        /// Una lista con los entrenadores recuperados del archivo principal
        /// o del respaldo, o una lista vacía si no existen registros almacenados.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar los datos
        /// desde el archivo principal ni desde una copia de respaldo válida.
        /// </exception>
        public List<Entrenador> CargarEntrenadores()
        {
            string rutaRespaldo = rutaArchivo + ".bak";

           
            if (!File.Exists(rutaArchivo) &&
                !File.Exists(rutaRespaldo))
            {
                return new List<Entrenador>();
            }

            
            if (File.Exists(rutaArchivo))
            {
                try
                {
                    return LeerEntrenadores(rutaArchivo);
                }
                catch (Exception ex) when (
                    ex is JsonException ||
                    ex is IOException ||
                    ex is UnauthorizedAccessException ||
                    ex is ArgumentException)
                {
                    // El archivo principal no se pudo leer: se intenta recuperar la copia de respaldo.
                }
            }

            
            if (File.Exists(rutaRespaldo))
            {
                try
                {
                    List<Entrenador> entrenadoresRecuperados =
                        LeerEntrenadores(rutaRespaldo);

                    DatosRecuperadosDelRespaldo = true;

                    return entrenadoresRecuperados;
                }
                catch (Exception ex) when (
                    ex is JsonException ||
                    ex is IOException ||
                    ex is UnauthorizedAccessException ||
                    ex is ArgumentException)
                {
                    throw new InvalidOperationException(
                        "No se pudieron recuperar los entrenadores. " +
                        "El archivo principal y el respaldo " +
                        "no están disponibles o son inválidos.",
                        ex);
                }
            }

            throw new InvalidOperationException(
                "No se pudieron recuperar los entrenadores " +
                "y no existe una copia de respaldo.");
        }

        private static List<Entrenador> LeerEntrenadores(string ruta)
        {
            string contenido = File.ReadAllText(ruta);

            if (string.IsNullOrWhiteSpace(contenido))
            {
                throw new JsonException(
                    "El archivo de entrenadores está vacío.");
            }

            List<Entrenador>? entrenadores =
                JsonSerializer.Deserialize<List<Entrenador>>(contenido, opcionesJson);

            if (entrenadores == null || entrenadores.Exists(e => e is null))
            {
                throw new JsonException(
                    "El archivo no contiene una lista válida de entrenadores.");
            }

            return entrenadores;
        }


        /// <summary>
        /// Guarda la lista de entrenadores en un archivo JSON.
        /// Primero escribe la información en un archivo temporal
        /// y posteriormente reemplaza el archivo principal,
        /// conservando una copia de respaldo cuando corresponde.
        /// </summary>
        /// <param name="entrenadores">
        /// Lista de entrenadores que se desea almacenar.
        /// </param>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando los datos fueron recuperados desde
        /// una copia de respaldo y el repositorio bloquea
        /// nuevas operaciones de guardado por seguridad.
        /// </exception>
        /// <exception cref="IOException">
        /// Se produce cuando ocurre un error de entrada o salida
        /// durante la escritura o sustitución de archivos.
        /// </exception>
        /// <exception cref="UnauthorizedAccessException">
        /// Se produce cuando no se dispone de los permisos
        /// necesarios para modificar los archivos.
        /// </exception>
        public void GuardarEntrenadores(List<Entrenador> entrenadores)
        {
            if (DatosRecuperadosDelRespaldo)
            {
                throw new InvalidOperationException(
                    "Los entrenadores fueron recuperados desde una copia de respaldo. " +
                    "Por seguridad, no se permite guardar nuevos registros " +
                    "hasta revisar y restaurar el archivo principal.");
            }

            
            string contenido = JsonSerializer.Serialize(entrenadores, opcionesJson);

            
            string rutaTemporal = rutaArchivo + ".tmp";

            try
            {
                
                File.WriteAllText(rutaTemporal, contenido);

                if (File.Exists(rutaArchivo))
                {
                    
                    string rutaRespaldo = rutaArchivo + ".bak";

                    File.Replace(
                        rutaTemporal,
                        rutaArchivo,
                        rutaRespaldo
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
    }
}
