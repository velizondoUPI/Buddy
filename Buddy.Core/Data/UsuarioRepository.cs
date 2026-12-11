
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Buddy.Models;
using System.Linq;

namespace Buddy.Data
{

    /// <summary>
    /// Administra el almacenamiento y la recuperación de usuarios
    /// del sistema Buddy mediante archivos JSON.
    /// Gestiona copias de respaldo para proteger la información
    /// ante posibles errores de lectura o escritura.
    /// </summary>
    public class UsuarioRepository
    {
        private readonly string rutaArchivo;


        /// <summary>
        /// Indica si los usuarios fueron recuperados desde una copia
        /// de respaldo debido a un problema con el archivo principal.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo { get; private set; } = false;


        /// <summary>
        /// Inicializa el repositorio de usuarios, crea la carpeta
        /// de almacenamiento si no existe y establece
        /// la ruta del archivo usuarios.json.
        /// </summary>
        /// <param name="carpetaDatos">
        /// Ruta opcional de la carpeta donde se almacenarán los datos.
        /// Si es null, se utiliza la ubicación predeterminada de Buddy.
        /// </param>
        public UsuarioRepository(string? carpetaDatos = null)
        {
            carpetaDatos ??= Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "Buddy"
            );

            Directory.CreateDirectory(carpetaDatos);

            rutaArchivo = Path.Combine(carpetaDatos, "usuarios.json");
        }




        /// <summary>
        /// Carga los usuarios almacenados en el archivo JSON principal.
        /// Si ocurre un error de lectura, intenta recuperar los datos
        /// desde una copia de respaldo.
        /// </summary>
        /// <returns>
        /// Una lista con los usuarios recuperados o una lista vacía
        /// cuando no existen archivos de datos.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar los usuarios
        /// desde el archivo principal ni desde el respaldo.
        /// </exception>
        public List<Usuario> CargarUsuarios()
        {
            string rutaRespaldo = rutaArchivo + ".bak";

           
            if (!File.Exists(rutaArchivo) &&
                !File.Exists(rutaRespaldo))
            {
                return new List<Usuario>();
            }

            
            if (File.Exists(rutaArchivo))
            {
                try
                {
                    return LeerUsuarios(rutaArchivo);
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
                    List<Usuario> usuariosRecuperados =
                        LeerUsuarios(rutaRespaldo);

                    DatosRecuperadosDelRespaldo = true;

                    return usuariosRecuperados;
                }

                catch (Exception ex) when (
                    ex is JsonException ||
                    ex is IOException ||
                    ex is UnauthorizedAccessException ||
                    ex is ArgumentException)
                {
                    throw new InvalidOperationException(
                        "No se pudieron recuperar los usuarios. " +
                        "El archivo principal y el respaldo " +
                        "no están disponibles o son inválidos.",
                        ex);
                }
            }

            throw new InvalidOperationException(
                "No se pudieron recuperar los usuarios " +
                "y no existe una copia de respaldo.");
        }







        private static List<Usuario> LeerUsuarios(string ruta)
        {
            string contenido = File.ReadAllText(ruta);

            if (string.IsNullOrWhiteSpace(contenido))
            {
                throw new JsonException(
                    "El archivo de usuarios está vacío.");
            }

            List<Usuario>? usuarios =
                JsonSerializer.Deserialize<List<Usuario>>(contenido);

            if (usuarios == null || usuarios.Exists(u => u is null))
            {
                throw new JsonException(
                    "El archivo no contiene una lista válida de usuarios.");
            }

            return usuarios;
        }





        /// <summary>
        /// Guarda la lista de usuarios en un archivo JSON.
        /// Utiliza un archivo temporal y genera una copia de respaldo
        /// cuando reemplaza un archivo principal existente.
        /// </summary>
        /// <param name="usuarios">
        /// Lista de usuarios que se desea almacenar.
        /// </param>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando los datos fueron recuperados desde
        /// una copia de respaldo y el guardado está bloqueado.
        /// </exception>
        public void GuardarUsuarios(List<Usuario> usuarios)
        {

            if (DatosRecuperadosDelRespaldo)
            {
                throw new InvalidOperationException(
                    "Los usuarios fueron recuperados desde una copia de respaldo. " +
                    "Por seguridad, no se permite guardar nuevos registros " +
                    "hasta revisar y restaurar el archivo principal.");
            }

            var opciones = new JsonSerializerOptions
            {
                WriteIndented = true
            };

           
            string contenido = JsonSerializer.Serialize(usuarios, opciones);

            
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
