using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Buddy.Servicios
{
    /// <summary>
    /// Punto único de acceso a los datos de Buddy cuando varios usuarios trabajan a la vez,
    /// por ejemplo desde Buddy.Web.
    /// <list type="bullet">
    /// <item>Valida la carpeta de datos y rechaza las carpetas protegidas.</item>
    /// <item>Bloquea la carpeta para que otra instancia no pueda usarla al mismo tiempo.</item>
    /// <item>Ejecuta las lecturas y escrituras de una en una, en exclusión mutua.</item>
    /// <item>Impide que el contexto o sus controladores se usen fuera de una operación.</item>
    /// </list>
    /// </summary>
    public sealed class AccesoBuddy : IDisposable
    {
        /// <summary>
        /// Archivo que se mantiene abierto en exclusiva mientras la instancia está activa.
        /// Se elimina automáticamente al cerrarse.
        /// </summary>
        public const string NombreArchivoBloqueo = "buddy.lock";

        /// <summary>Mensaje cuando otra instancia ya utiliza la carpeta de datos.</summary>
        public const string MensajeCarpetaEnUso =
            "La carpeta de datos ya está en uso por otra instancia de Buddy. " +
            "Cierre la otra instancia o configure una carpeta diferente.";

        /// <summary>Mensaje cuando se intenta iniciar una operación dentro de otra.</summary>
        public const string MensajeOperacionAnidada =
            "No se puede iniciar una operación de datos dentro de otra. " +
            "Realice todo el trabajo necesario en una sola operación.";

        /// <summary>Mensaje cuando una operación intenta devolver algo que permitiría usar los datos sin sincronización.</summary>
        public const string MensajeResultadoNoPermitido =
            "La operación no puede devolver el contexto, controladores, notificadores, tareas, delegados " +
            "ni consultas sin materializar. Devuelva los datos ya calculados, por ejemplo con ToList().";

        // Códigos de Windows para archivos bloqueados por otro proceso.
        private const int ErrorDeComparticion = 32;
        private const int ErrorDeBloqueo = 33;

        private static readonly TimeSpan esperaAlLiberar = TimeSpan.FromSeconds(30);

        private readonly SemaphoreSlim cerrojo = new(1, 1);
        private readonly AsyncLocal<object?> operacionDelFlujo = new();
        private readonly FileStream archivoBloqueo;

        private object? operacionEnCurso;
        private ContextoBuddy? contexto;
        private int liberado;


        /// <summary>
        /// Valida la carpeta de datos y adquiere su bloqueo exclusivo. Los datos no se cargan
        /// hasta la primera operación.
        /// </summary>
        /// <param name="carpetaDatos">Ruta absoluta de la carpeta de datos.</param>
        /// <param name="carpetasProtegidas">
        /// Carpetas que nunca deben utilizarse, por ejemplo la de los datos de Windows Forms.
        /// La carpeta de datos no puede coincidir con ellas, estar dentro de ellas ni contenerlas.
        /// </param>
        /// <exception cref="ArgumentException">La carpeta no es válida o está protegida.</exception>
        /// <exception cref="InvalidOperationException">Otra instancia ya utiliza la carpeta.</exception>
        public AccesoBuddy(string carpetaDatos, IEnumerable<string>? carpetasProtegidas = null)
        {
            // La validación se hace antes de crear o abrir cualquier archivo.
            CarpetaDatos = ValidarCarpeta(carpetaDatos, carpetasProtegidas);

            Directory.CreateDirectory(CarpetaDatos);
            archivoBloqueo = AdquirirBloqueo(CarpetaDatos);
        }


        /// <summary>
        /// Carpeta de datos normalizada. Es información interna del servidor:
        /// no debe mostrarse en la interfaz.
        /// </summary>
        public string CarpetaDatos { get; }


        /// <summary>
        /// Ejecuta una operación que devuelve un resultado, en exclusión mutua con todas las demás.
        /// La operación debe ser sincrónica y devolver datos ya calculados.
        /// </summary>
        /// <typeparam name="T">Tipo del resultado.</typeparam>
        /// <param name="operacion">Trabajo que se realizará con el contexto.</param>
        /// <param name="cancelacion">Permite cancelar la espera del turno.</param>
        /// <returns>El resultado de la operación.</returns>
        /// <exception cref="InvalidOperationException">
        /// La operación está anidada, devuelve un resultado no permitido o los datos no se pudieron cargar.
        /// </exception>
        /// <exception cref="ObjectDisposedException">El acceso ya fue liberado.</exception>
        public Task<T> EjecutarAsync<T>(Func<ContextoBuddy, T> operacion, CancellationToken cancelacion = default)
        {
            ArgumentNullException.ThrowIfNull(operacion);
            ObjectDisposedException.ThrowIf(Volatile.Read(ref liberado) == 1, this);

            // Esperar el turno desde una operación en curso bloquearía la aplicación para siempre.
            if (OperacionActiva())
                throw new InvalidOperationException(MensajeOperacionAnidada);

            return EjecutarConTurnoAsync(operacion, cancelacion);
        }


        /// <summary>
        /// Ejecuta una operación sin resultado, en exclusión mutua con todas las demás.
        /// </summary>
        /// <param name="operacion">Trabajo que se realizará con el contexto.</param>
        /// <param name="cancelacion">Permite cancelar la espera del turno.</param>
        public Task EjecutarAsync(Action<ContextoBuddy> operacion, CancellationToken cancelacion = default)
        {
            ArgumentNullException.ThrowIfNull(operacion);

            return EjecutarAsync<object?>(contextoActual =>
            {
                operacion(contextoActual);
                return null;
            }, cancelacion);
        }


        /// <summary>
        /// Espera a que termine la operación en curso, libera el bloqueo de la carpeta
        /// y rechaza las operaciones posteriores.
        /// </summary>
        public void Dispose()
        {
            if (OperacionActiva())
                throw new InvalidOperationException(MensajeOperacionAnidada);

            if (Interlocked.Exchange(ref liberado, 1) == 1)
                return;

            bool turnoObtenido = cerrojo.Wait(esperaAlLiberar);

            try
            {
                archivoBloqueo.Dispose();
                contexto = null;
            }
            finally
            {
                // Las operaciones que esperaban turno lo reciben y terminan con ObjectDisposedException.
                if (turnoObtenido)
                    cerrojo.Release();
            }
        }


        private async Task<T> EjecutarConTurnoAsync<T>(Func<ContextoBuddy, T> operacion, CancellationToken cancelacion)
        {
            await cerrojo.WaitAsync(cancelacion).ConfigureAwait(false);

            // Cada operación tiene un testigo propio. El contexto solo se puede usar desde el flujo
            // que tiene el testigo vigente, así que una referencia guardada deja de servir al terminar.
            object testigo = new();

            try
            {
                ObjectDisposedException.ThrowIf(Volatile.Read(ref liberado) == 1, this);

                Volatile.Write(ref operacionEnCurso, testigo);
                operacionDelFlujo.Value = testigo;

                // Si la carga falla, no se conserva nada y la siguiente operación vuelve a intentarlo.
                contexto ??= new ContextoBuddy(CarpetaDatos, OperacionActiva);

                T resultado = operacion(contexto);
                ValidarResultado(resultado);

                return resultado;
            }
            finally
            {
                operacionDelFlujo.Value = null;
                Volatile.Write(ref operacionEnCurso, null);
                cerrojo.Release();
            }
        }


        private bool OperacionActiva()
        {
            object? testigo = operacionDelFlujo.Value;
            return testigo != null && ReferenceEquals(testigo, Volatile.Read(ref operacionEnCurso));
        }


        private static void ValidarResultado(object? resultado)
        {
            if (resultado == null)
                return;

            Type tipo = resultado.GetType();

            bool permiteAccesoSinSincronizar =
                resultado is ContextoBuddy ||
                ContextoBuddy.EsComponente(tipo) ||
                resultado is Task ||
                resultado is ValueTask ||
                (tipo.IsGenericType && tipo.GetGenericTypeDefinition() == typeof(ValueTask<>)) ||
                resultado is Delegate ||
                EsConsultaSinMaterializar(resultado, tipo);

            if (permiteAccesoSinSincronizar)
                throw new InvalidOperationException(MensajeResultadoNoPermitido);
        }


        // Una consulta diferida (por ejemplo, un Select sin ToList) se ejecutaría fuera del turno.
        private static bool EsConsultaSinMaterializar(object resultado, Type tipo) =>
            resultado is IEnumerable &&
            resultado is not string &&
            resultado is not ICollection &&
            !tipo.GetInterfaces().Any(i =>
                i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IReadOnlyCollection<>));


        private static string ValidarCarpeta(string carpetaDatos, IEnumerable<string>? carpetasProtegidas)
        {
            if (string.IsNullOrWhiteSpace(carpetaDatos))
                throw new ArgumentException("Debe indicar la carpeta de datos.", nameof(carpetaDatos));

            if (!Path.IsPathFullyQualified(carpetaDatos))
                throw new ArgumentException("La carpeta de datos debe ser una ruta absoluta.", nameof(carpetaDatos));

            string carpeta = Normalizar(carpetaDatos);

            foreach (string protegida in carpetasProtegidas ?? Enumerable.Empty<string>())
            {
                if (string.IsNullOrWhiteSpace(protegida) || !Path.IsPathFullyQualified(protegida))
                    throw new ArgumentException(
                        "Las carpetas protegidas deben ser rutas absolutas.", nameof(carpetasProtegidas));

                string carpetaProtegida = Normalizar(protegida);

                if (string.Equals(carpeta, carpetaProtegida, StringComparison.OrdinalIgnoreCase) ||
                    EstaDentroDe(carpeta, carpetaProtegida) ||
                    EstaDentroDe(carpetaProtegida, carpeta))
                {
                    throw new ArgumentException(
                        "La carpeta de datos no puede coincidir con una carpeta protegida, " +
                        "estar dentro de ella ni contenerla.",
                        nameof(carpetaDatos));
                }
            }

            return carpeta;
        }


        private static string Normalizar(string ruta) =>
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(ruta));


        private static bool EstaDentroDe(string ruta, string contenedor)
        {
            string prefijo = Path.EndsInDirectorySeparator(contenedor)
                ? contenedor
                : contenedor + Path.DirectorySeparatorChar;

            return ruta.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase);
        }


        private static FileStream AdquirirBloqueo(string carpeta)
        {
            string ruta = Path.Combine(carpeta, NombreArchivoBloqueo);

            try
            {
                return new FileStream(
                    ruta, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None,
                    bufferSize: 1, FileOptions.DeleteOnClose);
            }
            catch (IOException ex) when ((ex.HResult & 0xFFFF) is ErrorDeComparticion or ErrorDeBloqueo)
            {
                throw new InvalidOperationException(MensajeCarpetaEnUso, ex);
            }
        }
    }
}
