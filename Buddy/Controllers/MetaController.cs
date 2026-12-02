using System;
using System.Collections.Generic;
using System.Linq;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Gestiona el registro, la actualización del progreso y la consulta de las metas
    /// personales: comprueba que el usuario exista, valida la fecha límite, impide metas
    /// duplicadas en progreso y guarda las metas mediante <see cref="MetaRepository"/>.
    /// Las reglas de los datos de cada meta se definen en <see cref="MetaPersonal"/>.
    /// </summary>
    /// <remarks>
    /// No se conserva un historial de avances: cada actualización reemplaza el valor actual.
    /// Las metas se cargan una vez al crear el controlador; los duplicados y el siguiente
    /// identificador se calculan con los datos en memoria, por lo que no reflejan cambios
    /// hechos por otra sesión. Esta limitación de concurrencia debe revisarse durante
    /// la migración a Blazor.
    /// </remarks>
    public class MetaController
    {
        /// <summary>
        /// Cantidad máxima de años entre hoy y la fecha límite de una meta nueva.
        /// </summary>
        public const int PlazoMaximoAnios = 2;

        private readonly List<MetaPersonal> metas;
        private readonly MetaRepository repositorio;
        // Solo se utiliza para consultar usuarios; nunca los modifica.
        private readonly Func<int, Usuario?> buscarUsuario;
        private int siguienteId;

        /// <summary>
        /// Inicializa el controlador de metas con el repositorio predeterminado.
        /// </summary>
        /// <param name="usuarioController">Controlador utilizado para consultar los usuarios.</param>
        /// <exception cref="ArgumentNullException">
        /// Se produce cuando el controlador de usuarios es null.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar las metas almacenadas.
        /// </exception>
        public MetaController(UsuarioController usuarioController)
            : this(new MetaRepository(), CrearBusquedaUsuarios(usuarioController))
        {
        }

        /// <summary>
        /// Inicializa el controlador de metas con las dependencias indicadas,
        /// carga las metas almacenadas y determina el siguiente identificador.
        /// </summary>
        /// <param name="repositorio">Repositorio utilizado para cargar y guardar las metas.</param>
        /// <param name="buscarUsuario">
        /// Función que devuelve el usuario con el identificador indicado, o null si no existe.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Se produce cuando el repositorio o la función de búsqueda es null.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar las metas almacenadas.
        /// </exception>
        public MetaController(MetaRepository repositorio, Func<int, Usuario?> buscarUsuario)
        {
            this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
            this.buscarUsuario = buscarUsuario ?? throw new ArgumentNullException(nameof(buscarUsuario));
            metas = repositorio.CargarMetas();
            siguienteId = metas.Count > 0 ? metas.Max(m => m.Id) + 1 : 1;
        }

        /// <summary>
        /// Indica si las metas se recuperaron desde la copia de respaldo porque el archivo
        /// principal no pudo leerse. En ese caso los datos pueden estar incompletos.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo => repositorio.DatosRecuperadosDelRespaldo;

        /// <summary>
        /// Registra una nueva meta personal en progreso, con el valor actual igual al inicial.
        /// Si el guardado falla, la meta no queda en memoria y su identificador no se consume.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario al que pertenece la meta.</param>
        /// <param name="descripcion">
        /// Descripción de la meta. Se eliminan los espacios sobrantes y no puede coincidir con
        /// otra meta en progreso del mismo usuario, sin distinguir mayúsculas pero sí tildes.
        /// </param>
        /// <param name="unidadMedida">Unidad en que se miden los valores, por ejemplo "kg" o "km".</param>
        /// <param name="valorInicial">Valor de partida de la meta.</param>
        /// <param name="valorObjetivo">Valor que se desea alcanzar; define si la meta es ascendente o descendente.</param>
        /// <param name="fechaLimite">
        /// Último día para cumplir la meta; solo se considera la fecha. Debe ser posterior a hoy
        /// y no superar <see cref="PlazoMaximoAnios"/> años a partir de hoy.
        /// </param>
        /// <returns>La meta registrada y guardada.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el usuario no es válido o no existe, algún dato es inválido
        /// o el usuario ya tiene una meta en progreso con la misma descripción.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando los datos se recuperaron desde el respaldo y el guardado está bloqueado.
        /// </exception>
        public MetaPersonal RegistrarMeta(
            int? idUsuario,
            string descripcion,
            string unidadMedida,
            decimal valorInicial,
            decimal valorObjetivo,
            DateTime fechaLimite)
        {
            // Una sola referencia temporal evita inconsistencias si la operación cruza la medianoche.
            DateTime ahora = DateTime.Now;
            if (idUsuario == null)
                throw new ArgumentException("Debe seleccionar un usuario.");
            ValidarIdentificador(idUsuario.Value, "El usuario seleccionado no es válido.");
            if (buscarUsuario(idUsuario.Value) == null)
                throw new ArgumentException("El usuario seleccionado no existe.");
            if (fechaLimite.Date <= ahora.Date)
                throw new ArgumentException("La fecha límite debe ser posterior a hoy.");
            if (fechaLimite.Date > ahora.Date.AddYears(PlazoMaximoAnios))
                throw new ArgumentException(
                    $"La fecha límite no puede superar {PlazoMaximoAnios} años a partir de hoy.");
            // El constructor valida la descripción, la unidad y los valores.
            MetaPersonal nuevaMeta = new MetaPersonal(
                siguienteId,
                idUsuario.Value,
                descripcion,
                unidadMedida,
                valorInicial,
                valorObjetivo,
                valorInicial,
                fechaLimite,
                ahora,
                fechaUltimaActualizacion: null,
                fechaCumplimiento: null);
            ValidarDescripcionDisponible(nuevaMeta, ahora);
            metas.Add(nuevaMeta);
            try
            {
                repositorio.GuardarMetas(metas);
            }
            catch
            {
                // Si no se pudo guardar, la meta no queda en memoria.
                metas.Remove(nuevaMeta);
                throw;
            }
            siguienteId++;
            return nuevaMeta;
        }

        /// <summary>
        /// Registra el valor actual de una meta en progreso. Se permiten retrocesos y el mismo
        /// valor anterior. Si el valor alcanza o supera el objetivo, la meta queda cumplida y se
        /// conserva el valor real. Si el guardado falla, la meta no cambia en memoria.
        /// </summary>
        /// <param name="idMeta">Identificador de la meta.</param>
        /// <param name="valorActual">Nuevo valor alcanzado.</param>
        /// <returns>La meta actualizada y guardada.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando la meta no es válida o no existe, ya fue cumplida,
        /// su fecha límite venció o el valor es inválido.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando los datos se recuperaron desde el respaldo y el guardado está bloqueado.
        /// </exception>
        public MetaPersonal ActualizarProgreso(int idMeta, decimal valorActual)
        {
            DateTime ahora = DateTime.Now;
            MetaPersonal actual = ObtenerMetaPorId(idMeta)
                ?? throw new ArgumentException("La meta seleccionada no existe.");
            EstadoMeta estado = actual.CalcularEstado(ahora);
            if (estado == EstadoMeta.Cumplida)
                throw new ArgumentException("La meta ya fue cumplida y no admite más actualizaciones.");
            if (estado == EstadoMeta.Vencida)
                throw new ArgumentException("La fecha límite de la meta ya venció.");
            DateTime? fechaCumplimiento = actual.AlcanzaObjetivo(valorActual) ? ahora : null;
            // Solo cambian el valor actual y las fechas; el constructor valida el nuevo valor.
            MetaPersonal actualizada = new MetaPersonal(
                actual.Id,
                actual.IdUsuario,
                actual.Descripcion,
                actual.UnidadMedida,
                actual.ValorInicial,
                actual.ValorObjetivo,
                valorActual,
                actual.FechaLimite,
                actual.FechaCreacion,
                ahora,
                fechaCumplimiento);
            ReemplazarYGuardar(actualizada);
            return actualizada;
        }

        /// <summary>
        /// Busca una meta mediante su identificador.
        /// </summary>
        /// <param name="idMeta">Identificador de la meta, mayor que cero.</param>
        /// <returns>La meta encontrada, o null si no existe.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el identificador es menor o igual a cero.
        /// </exception>
        public MetaPersonal? ObtenerMetaPorId(int idMeta)
        {
            ValidarIdentificador(idMeta, "La meta seleccionada no es válida.");
            return metas.FirstOrDefault(m => m.Id == idMeta);
        }

        /// <summary>
        /// Obtiene las metas de un usuario, ordenadas por fecha límite y, como criterio
        /// secundario, por identificador. No verifica que el usuario siga registrado.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <param name="estado">Estado por el que se filtra, o null para obtener todas.</param>
        /// <returns>Nueva lista con las metas encontradas, o una lista vacía si no hay ninguna.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el identificador es menor o igual a cero o el estado no es válido.
        /// </exception>
        public List<MetaPersonal> ObtenerMetasPorUsuario(int idUsuario, EstadoMeta? estado = null)
        {
            ValidarIdentificador(idUsuario, "El usuario seleccionado no es válido.");
            if (estado != null && !Enum.IsDefined(estado.Value))
                throw new ArgumentException("El estado seleccionado no es válido.");
            DateTime ahora = DateTime.Now;
            return metas
                .Where(m => m.IdUsuario == idUsuario && (estado == null || m.CalcularEstado(ahora) == estado))
                .OrderBy(m => m.FechaLimite)
                .ThenBy(m => m.Id)
                .ToList();
        }

        private static Func<int, Usuario?> CrearBusquedaUsuarios(UsuarioController usuarioController)
        {
            ArgumentNullException.ThrowIfNull(usuarioController);
            return id => usuarioController.ObtenerUsuarios().FirstOrDefault(u => u.Id == id);
        }

        private static void ValidarIdentificador(int id, string mensaje)
        {
            if (id <= 0)
                throw new ArgumentException(mensaje);
        }

        // Solo bloquea metas en progreso; una meta cumplida o vencida puede registrarse de nuevo.
        private void ValidarDescripcionDisponible(MetaPersonal nuevaMeta, DateTime ahora)
        {
            if (metas.Any(m => m.IdUsuario == nuevaMeta.IdUsuario &&
                    m.CalcularEstado(ahora) == EstadoMeta.EnProgreso &&
                    string.Equals(m.Descripcion, nuevaMeta.Descripcion, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException(
                    $"El usuario ya tiene una meta en progreso con la descripción \"{nuevaMeta.Descripcion}\".");
        }

        // Guarda primero una copia de la lista; la memoria solo cambia si el guardado tuvo éxito.
        private void ReemplazarYGuardar(MetaPersonal actualizada)
        {
            List<MetaPersonal> metasActualizadas = metas
                .Select(m => m.Id == actualizada.Id ? actualizada : m)
                .ToList();
            repositorio.GuardarMetas(metasActualizadas);
            int indice = metas.FindIndex(m => m.Id == actualizada.Id);
            metas[indice] = actualizada;
        }
    }
}
