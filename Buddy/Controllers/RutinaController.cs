using System;
using System.Collections.Generic;
using System.Linq;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Controllers
{

    /// <summary>
    /// Administra la creación y consulta de rutinas de entrenamiento
    /// dentro del sistema Buddy.
    /// Valida los datos de las rutinas y sus ejercicios,
    /// verifica los requisitos del entrenador creador
    /// y coordina el almacenamiento de la información.
    /// </summary>
    public class RutinaController
    {

        /// <summary>
        /// Establece la cantidad máxima de caracteres
        /// permitidos para el nombre de una rutina.
        /// </summary>
        public const int LongitudMaximaNombre = 100;
        public const int LongitudMaximaDescripcion = 1000;
        public const int LongitudMaximaNombreEjercicio = 100;
        public const int LongitudMaximaDescripcionEjercicio = 500;
        public const int LongitudMaximaIndicaciones = 500;

        private readonly List<Rutina> rutinas;
        private readonly RutinaRepository repositorio;

        
        private readonly EntrenadorController entrenadorController;

        private int siguienteId;

        // Consulta de asignaciones; se configura después de crear ambos controladores.
        private IAsignacionesRutina? asignaciones;

        // Datos generales de una rutina ya validados y normalizados.
        private sealed record DatosGeneralesRutina(
            string Nombre,
            ObjetivoRutina Objetivo,
            NivelDificultad Dificultad,
            string Descripcion,
            int DuracionMinutos,
            List<DiaSemana> Dias);


        /// <summary>
        /// Inicializa el controlador de rutinas utilizando
        /// un repositorio predeterminado y el controlador
        /// de entrenadores proporcionado.
        /// </summary>
        /// <param name="entrenadorController">
        /// Controlador utilizado para consultar y validar
        /// los entrenadores que crean rutinas.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Se produce cuando el controlador de entrenadores es null.
        /// </exception>
        public RutinaController(EntrenadorController entrenadorController)
            : this(new RutinaRepository(), entrenadorController)
        {
        }


        /// <summary>
        /// Inicializa el controlador de rutinas con las dependencias
        /// proporcionadas, carga las rutinas almacenadas
        /// y determina el siguiente identificador disponible.
        /// </summary>
        /// <param name="repositorio">
        /// Repositorio utilizado para cargar y guardar las rutinas.
        /// </param>
        /// <param name="entrenadorController">
        /// Controlador utilizado para consultar y validar entrenadores.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Se produce cuando el repositorio o el controlador
        /// de entrenadores es null.
        /// </exception>
        public RutinaController(
            RutinaRepository repositorio,
            EntrenadorController entrenadorController)
        {
            this.repositorio = repositorio
                ?? throw new ArgumentNullException(nameof(repositorio));
            this.entrenadorController = entrenadorController
                ?? throw new ArgumentNullException(nameof(entrenadorController));

            
            rutinas = repositorio.CargarRutinas();

            
            siguienteId = rutinas.Count > 0
                ? rutinas.Max(r => r.Id) + 1
                : 1;
        }

        /// <summary>
        /// Indica si las rutinas se recuperaron desde la copia de respaldo.
        /// En ese caso el repositorio no permite guardar cambios.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo => repositorio.DatosRecuperadosDelRespaldo;


        /// <summary>
        /// Crea una nueva rutina de entrenamiento y valida
        /// la información general, los días programados
        /// y los ejercicios asociados.
        /// Verifica que el entrenador creador sea personal
        /// y tenga su cuenta activa.
        /// Si los datos son válidos, guarda la rutina
        /// mediante el repositorio correspondiente.
        /// </summary>
        /// <param name="idEntrenadorCreador">
        /// Identificador del entrenador que creará la rutina.
        /// </param>
        /// <param name="nombre">
        /// Nombre obligatorio de la rutina, sujeto
        /// a la longitud máxima permitida.
        /// </param>
        /// <param name="objetivo">
        /// Objetivo principal de entrenamiento de la rutina.
        /// </param>
        /// <param name="dificultad">
        /// Nivel de dificultad de la rutina.
        /// </param>
        /// <param name="descripcion">
        /// Descripción obligatoria de la rutina, sujeta
        /// a la longitud máxima permitida.
        /// </param>
        /// <param name="duracionMinutos">
        /// Duración estimada de la rutina en minutos.
        /// Debe ser mayor que cero.
        /// </param>
        /// <param name="diasEntrenamiento">
        /// Días de la semana programados para realizar
        /// la rutina. Debe incluir al menos un día válido.
        /// Los días repetidos se eliminan automáticamente.
        /// </param>
        /// <param name="ejercicios">
        /// Colección de ejercicios que formarán parte
        /// de la rutina. Cada ejercicio debe cumplir
        /// con las reglas de validación establecidas.
        /// </param>
        /// <returns>
        /// La nueva rutina de entrenamiento creada
        /// y guardada correctamente.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el entrenador no cumple
        /// los requisitos, los datos generales son inválidos,
        /// no se seleccionan días válidos, no existen ejercicios
        /// o algún día programado no contiene ejercicios.
        /// </exception>
        /// <exception cref="ValidacionEjercicioException">
        /// Se produce cuando algún ejercicio contiene datos
        /// inválidos o existen ejercicios con el mismo orden
        /// dentro de un mismo día de entrenamiento.
        /// </exception>
        public Rutina CrearRutina(
            int? idEntrenadorCreador,
            string nombre,
            ObjetivoRutina? objetivo,
            NivelDificultad? dificultad,
            string descripcion,
            int duracionMinutos,
            IEnumerable<DiaSemana> diasEntrenamiento,
            IReadOnlyList<DatosEjercicio> ejercicios)
        {
            Entrenador creador = ValidarEntrenador(idEntrenadorCreador, "creador", "crear");
            DatosGeneralesRutina datos = ValidarDatosGenerales(
                nombre, objetivo, dificultad, descripcion, duracionMinutos, diasEntrenamiento);
            ValidarEjercicios(ejercicios, datos.Dias);
            ValidarIdsEjercicios(ejercicios, rutinaActual: null);

            // En una rutina nueva los ejercicios se numeran desde 1.
            List<EjercicioRutina> ejerciciosRutina = ConstruirEjercicios(ejercicios, primerIdNuevo: 1);

            Rutina nuevaRutina = new Rutina(
                siguienteId,
                datos.Nombre,
                datos.Objetivo,
                datos.Dificultad,
                datos.Descripcion,
                datos.DuracionMinutos,
                datos.Dias,
                ejerciciosRutina,
                creador.Id,
                DateTime.Now,
                EstadoRutina.Activa,
                fechaModificacion: null,
                siguienteIdEjercicio: ejerciciosRutina.Count + 1);

            rutinas.Add(nuevaRutina);

            try
            {
                repositorio.GuardarRutinas(rutinas);
            }
            catch
            {
                // Si no se pudo guardar, la rutina no queda en memoria.
                rutinas.Remove(nuevaRutina);
                throw;
            }

            siguienteId++;
            return nuevaRutina;
        }

        /// <summary>
        /// Modifica una rutina de entrenamiento existente.
        /// Aplica las mismas validaciones que la creación, conserva
        /// el identificador, el entrenador creador, la fecha de creación
        /// y el estado, y registra la fecha de modificación.
        /// Los ejercicios que indican su identificador se conservan;
        /// los ejercicios sin identificador se agregan con uno nuevo
        /// y los que no se envían se eliminan sin reutilizar su identificador.
        /// No guarda versiones históricas de los ejercicios modificados o eliminados.
        /// La modificación se permite aunque la rutina tenga asignaciones;
        /// antes de llamarla se puede consultar ObtenerAdvertenciaModificacion.
        /// </summary>
        /// <param name="idRutina">
        /// Identificador de la rutina que se desea modificar.
        /// </param>
        /// <param name="idEntrenadorResponsable">
        /// Identificador del entrenador que realiza la modificación.
        /// Debe ser un entrenador personal con la cuenta activa.
        /// No se guarda ni reemplaza al entrenador creador.
        /// </param>
        /// <param name="nombre">
        /// Nuevo nombre de la rutina, sujeto a la longitud máxima permitida.
        /// </param>
        /// <param name="objetivo">
        /// Nuevo objetivo principal de entrenamiento.
        /// </param>
        /// <param name="dificultad">
        /// Nuevo nivel de dificultad.
        /// </param>
        /// <param name="descripcion">
        /// Nueva descripción de la rutina, sujeta a la longitud máxima permitida.
        /// </param>
        /// <param name="duracionMinutos">
        /// Nueva duración estimada en minutos. Debe ser mayor que cero.
        /// </param>
        /// <param name="diasEntrenamiento">
        /// Nuevos días de entrenamiento. Los días repetidos se eliminan.
        /// </param>
        /// <param name="ejercicios">
        /// Lista completa de ejercicios que tendrá la rutina después del cambio.
        /// </param>
        /// <returns>
        /// La rutina modificada y guardada correctamente.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando la rutina no existe o está eliminada,
        /// el entrenador responsable no cumple los requisitos
        /// o los datos generales no son válidos.
        /// </exception>
        /// <exception cref="ValidacionEjercicioException">
        /// Se produce cuando algún ejercicio contiene datos inválidos,
        /// un orden repetido en el mismo día o un identificador
        /// que no pertenece a la rutina o está repetido.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando los datos fueron recuperados desde el respaldo
        /// y el guardado está bloqueado.
        /// </exception>
        public Rutina ModificarRutina(
            int idRutina,
            int? idEntrenadorResponsable,
            string nombre,
            ObjetivoRutina? objetivo,
            NivelDificultad? dificultad,
            string descripcion,
            int duracionMinutos,
            IEnumerable<DiaSemana> diasEntrenamiento,
            IReadOnlyList<DatosEjercicio> ejercicios)
        {
            Rutina actual = ObtenerRutinaNoEliminada(idRutina, "No se puede modificar una rutina eliminada.");
            ValidarEntrenador(idEntrenadorResponsable, "responsable", "modificar");
            DatosGeneralesRutina datos = ValidarDatosGenerales(
                nombre, objetivo, dificultad, descripcion, duracionMinutos, diasEntrenamiento);
            ValidarEjercicios(ejercicios, datos.Dias);
            ValidarIdsEjercicios(ejercicios, actual);

            // Los ejercicios nuevos continúan desde el contador guardado en la rutina.
            List<EjercicioRutina> ejerciciosRutina =
                ConstruirEjercicios(ejercicios, actual.SiguienteIdEjercicio);
            int nuevos = ejercicios.Count(e => e.Id == null);

            Rutina modificada = new Rutina(
                actual.Id,
                datos.Nombre,
                datos.Objetivo,
                datos.Dificultad,
                datos.Descripcion,
                datos.DuracionMinutos,
                datos.Dias,
                ejerciciosRutina,
                actual.IdEntrenadorCreador,
                actual.FechaCreacion,
                actual.Estado,
                DateTime.Now,
                actual.SiguienteIdEjercicio + nuevos);

            ReemplazarYGuardar(modificada);
            return modificada;
        }

        /// <summary>
        /// Genera una advertencia sobre las asignaciones que se verían
        /// afectadas al modificar una rutina: las activas o programadas,
        /// las finalizadas, cuyo historial mostrará la versión modificada,
        /// y las vigentes cuya frecuencia semanal no coincidiría
        /// con los nuevos días de entrenamiento.
        /// </summary>
        /// <param name="idRutina">
        /// Identificador de la rutina que se desea modificar.
        /// </param>
        /// <param name="diasEntrenamiento">
        /// Nuevos días de entrenamiento, opcionales. Si es null,
        /// se comparan los días actuales de la rutina.
        /// </param>
        /// <returns>
        /// Texto de la advertencia, o null únicamente cuando se verificó
        /// que la rutina no tiene asignaciones.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando la rutina no existe.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no se configuró la consulta de asignaciones
        /// o la consulta falla, para que esa situación no se interprete
        /// como ausencia de asignaciones.
        /// </exception>
        public string? ObtenerAdvertenciaModificacion(
            int idRutina,
            IEnumerable<DiaSemana>? diasEntrenamiento = null)
        {
            Rutina rutina = ObtenerRutinaPorId(idRutina)
                ?? throw new ArgumentException("La rutina seleccionada no existe.");
            List<AsignacionRutina> deLaRutina = ObtenerAsignacionesVerificadas(idRutina);

            if (deLaRutina.Count == 0)
                return null;

            List<AsignacionRutina> vigentes = deLaRutina
                .Where(a => a.Estado != EstadoAsignacion.Finalizada)
                .ToList();
            int finalizadas = deLaRutina.Count - vigentes.Count;
            int dias = diasEntrenamiento?.Distinct().Count() ?? rutina.DiasEntrenamiento.Count;
            int frecuenciaDistinta = vigentes.Count(a => a.FrecuenciaSemanal != dias);
            List<string> avisos = new();

            if (vigentes.Count > 0)
                avisos.Add(
                    $"La rutina \"{rutina.Nombre}\" tiene " +
                    $"{Cantidad(vigentes.Count, "asignación activa o programada", "asignaciones activas o programadas")}. " +
                    "Los cambios se aplicarán a esos usuarios.");

            if (finalizadas > 0)
                avisos.Add(
                    $"La rutina \"{rutina.Nombre}\" tiene " +
                    $"{Cantidad(finalizadas, "asignación finalizada", "asignaciones finalizadas")}. " +
                    "Su historial mostrará la versión modificada de la rutina.");

            if (frecuenciaDistinta > 0)
                avisos.Add(
                    $"{Cantidad(frecuenciaDistinta, "asignación vigente tiene", "asignaciones vigentes tienen")} " +
                    $"una frecuencia semanal distinta de {Cantidad(dias, "día", "días")} de entrenamiento.");

            return string.Join("\n", avisos);
        }

        /// <summary>
        /// Configura el componente que permite consultar las asignaciones
        /// de las rutinas, necesario para advertir sobre los cambios
        /// y para verificar las eliminaciones.
        /// </summary>
        /// <param name="asignaciones">
        /// Componente que implementa la interfaz IAsignacionesRutina.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Se produce cuando el componente recibido es nulo.
        /// </exception>
        public void ConfigurarAsignaciones(IAsignacionesRutina asignaciones)
        {
            this.asignaciones = asignaciones
                ?? throw new ArgumentNullException(nameof(asignaciones));
        }

        /// <summary>
        /// Evalúa si una rutina se puede eliminar, sin modificar ningún dato.
        /// Permite que la interfaz muestre la información y solicite
        /// confirmación antes de llamar a EliminarRutina.
        /// La eliminación se bloquea si la rutina tiene asignaciones
        /// activas o programadas; se permite si no tiene asignaciones
        /// o si todas están finalizadas.
        /// </summary>
        /// <param name="idRutina">
        /// Identificador de la rutina que se desea eliminar.
        /// </param>
        /// <returns>
        /// Resultado con la indicación de si se puede eliminar, el mensaje
        /// para mostrar y la cantidad de asignaciones vigentes y finalizadas.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando la rutina no existe o ya fue eliminada.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no se configuró la consulta de asignaciones
        /// o la consulta falla. En ese caso la eliminación no debe realizarse.
        /// </exception>
        public EvaluacionEliminacion EvaluarEliminacion(int idRutina)
        {
            Rutina rutina = ObtenerRutinaNoEliminada(idRutina, "La rutina ya fue eliminada.");
            List<AsignacionRutina> deLaRutina = ObtenerAsignacionesVerificadas(idRutina);
            List<AsignacionRutina> vigentes = deLaRutina
                .Where(a => a.Estado != EstadoAsignacion.Finalizada)
                .ToList();
            int finalizadas = deLaRutina.Count - vigentes.Count;

            if (vigentes.Count > 0)
                return new EvaluacionEliminacion(
                    false,
                    $"No se puede eliminar la rutina \"{rutina.Nombre}\" porque tiene " +
                    $"{Cantidad(vigentes.Count, "asignación activa o programada", "asignaciones activas o programadas")}. " +
                    $"La última finaliza el {vigentes.Max(a => a.FechaFin):dd/MM/yyyy}.",
                    vigentes.Count,
                    finalizadas);

            string mensaje =
                $"La rutina \"{rutina.Nombre}\" dejará de estar disponible para consultas y nuevas asignaciones.";

            if (finalizadas > 0)
                mensaje += finalizadas == 1
                    ? " Su asignación finalizada conservará el historial."
                    : $" Sus {finalizadas} asignaciones finalizadas conservarán el historial.";

            return new EvaluacionEliminacion(true, mensaje, 0, finalizadas);
        }

        /// <summary>
        /// Elimina una rutina de forma lógica: cambia su estado a Eliminada
        /// y registra la fecha de eliminación, sin borrarla del archivo JSON.
        /// Conserva el identificador, el entrenador creador, la fecha de creación,
        /// los días, los ejercicios, la fecha de modificación y el siguiente
        /// identificador de ejercicio, para mantener las consultas históricas.
        /// Vuelve a verificar las asignaciones antes de guardar, aunque
        /// se haya llamado antes a EvaluarEliminacion.
        /// </summary>
        /// <remarks>
        /// La verificación y el guardado no están protegidos contra el uso
        /// simultáneo desde varias sesiones. La concurrencia entre asignaciones
        /// y eliminaciones deberá revisarse durante la migración a Blazor.
        /// </remarks>
        /// <param name="idRutina">
        /// Identificador de la rutina que se desea eliminar.
        /// </param>
        /// <param name="idEntrenadorResponsable">
        /// Identificador del entrenador que realiza la eliminación.
        /// Debe ser un entrenador personal con la cuenta activa.
        /// No se guarda ni reemplaza al entrenador creador.
        /// </param>
        /// <returns>
        /// La rutina con estado Eliminada, guardada correctamente.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando la rutina no existe o ya fue eliminada,
        /// el entrenador responsable no cumple los requisitos
        /// o la rutina tiene asignaciones activas o programadas.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible verificar las asignaciones
        /// o cuando los datos fueron recuperados desde el respaldo
        /// y el guardado está bloqueado.
        /// </exception>
        public Rutina EliminarRutina(int idRutina, int? idEntrenadorResponsable)
        {
            Rutina actual = ObtenerRutinaNoEliminada(idRutina, "La rutina ya fue eliminada.");
            ValidarEntrenador(idEntrenadorResponsable, "responsable", "eliminar");
            EvaluacionEliminacion evaluacion = EvaluarEliminacion(idRutina);

            if (!evaluacion.SePuedeEliminar)
                throw new ArgumentException(evaluacion.Mensaje);

            Rutina eliminada = new Rutina(
                actual.Id,
                actual.Nombre,
                actual.Objetivo,
                actual.Dificultad,
                actual.Descripcion,
                actual.DuracionMinutos,
                actual.DiasEntrenamiento,
                actual.Ejercicios,
                actual.IdEntrenadorCreador,
                actual.FechaCreacion,
                EstadoRutina.Eliminada,
                actual.FechaModificacion,
                actual.SiguienteIdEjercicio,
                DateTime.Now);

            ReemplazarYGuardar(eliminada);
            return eliminada;
        }


        /// <summary>
        /// Obtiene todas las rutinas registradas
        /// en el controlador, independientemente de su estado.
        /// </summary>
        /// <returns>
        /// Nueva lista que contiene las rutinas registradas.
        /// </returns>
        public List<Rutina> ObtenerRutinas()
        {
            return new List<Rutina>(rutinas);
        }


        /// <summary>
        /// Obtiene únicamente las rutinas que se encuentran
        /// registradas con estado activo.
        /// </summary>
        /// <returns>
        /// Lista de rutinas cuyo estado es EstadoRutina.Activa,
        /// o una lista vacía si no existen coincidencias.
        /// </returns>
        public List<Rutina> ObtenerRutinasDisponibles()
        {
            return rutinas.Where(r => r.Estado == EstadoRutina.Activa).ToList();
        }


        /// <summary>
        /// Busca una rutina de entrenamiento mediante
        /// su identificador único.
        /// </summary>
        /// <param name="id">
        /// Identificador de la rutina que se desea buscar.
        /// </param>
        /// <returns>
        /// La rutina encontrada, o null si no existe
        /// una rutina con el identificador indicado.
        /// </returns>
        public Rutina? ObtenerRutinaPorId(int id)
        {
            return rutinas.FirstOrDefault(r => r.Id == id);
        }


        /// <summary>
        /// Indica si existen rutinas registradas en el sistema.
        /// Permite diferenciar entre la ausencia total de rutinas
        /// y una búsqueda que no produjo coincidencias.
        /// </summary>
        /// <param name="incluirEliminadas">
        /// Si es true, también se consideran las rutinas eliminadas.
        /// Por defecto solo se consideran las rutinas activas.
        /// </param>
        /// <returns>
        /// true si existe al menos una rutina que cumpla la condición;
        /// en caso contrario, false.
        /// </returns>
        public bool HayRutinasRegistradas(bool incluirEliminadas = false)
        {
            return incluirEliminadas
                ? rutinas.Count > 0
                : ObtenerRutinasDisponibles().Count > 0;
        }


        /// <summary>
        /// Busca rutinas de entrenamiento por nombre y objetivo.
        /// La búsqueda por nombre no distingue mayúsculas de minúsculas,
        /// sí distingue los acentos y encuentra coincidencias parciales.
        /// Ambos criterios son opcionales y pueden combinarse.
        /// Los resultados se ordenan alfabéticamente por nombre.
        /// </summary>
        /// <param name="texto">
        /// Texto que debe contener el nombre de la rutina.
        /// Si es null o está vacío, no se filtra por nombre.
        /// </param>
        /// <param name="objetivo">
        /// Objetivo que deben tener las rutinas.
        /// Si es null, no se filtra por objetivo.
        /// </param>
        /// <param name="incluirEliminadas">
        /// Si es true, incluye las rutinas eliminadas.
        /// Por defecto solo se devuelven las rutinas activas.
        /// </param>
        /// <returns>
        /// Nueva lista con las rutinas que cumplen los criterios,
        /// ordenadas por nombre, o una lista vacía si no hay coincidencias.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el objetivo indicado no es válido.
        /// </exception>
        public List<Rutina> BuscarRutinas(
            string? texto = null,
            ObjetivoRutina? objetivo = null,
            bool incluirEliminadas = false)
        {
            if (objetivo != null && !Enum.IsDefined(objetivo.Value))
                throw new ArgumentException("El objetivo seleccionado no es válido.");

            string busqueda = texto?.Trim() ?? string.Empty;

            // Se reutiliza el criterio de disponibilidad ya existente.
            IEnumerable<Rutina> consulta = incluirEliminadas
                ? rutinas
                : ObtenerRutinasDisponibles();

            return consulta
                .Where(r => busqueda.Length == 0 ||
                            r.Nombre.Contains(busqueda, StringComparison.OrdinalIgnoreCase))
                .Where(r => objetivo == null || r.Objetivo == objetivo.Value)
                .OrderBy(r => r.Nombre, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(r => r.Id)
                .ToList();
        }

        // Obtiene una rutina que exista y no esté eliminada.
        private Rutina ObtenerRutinaNoEliminada(int idRutina, string mensajeSiEliminada)
        {
            Rutina rutina = ObtenerRutinaPorId(idRutina)
                ?? throw new ArgumentException("La rutina seleccionada no existe.");

            if (rutina.Estado == EstadoRutina.Eliminada)
                throw new ArgumentException(mensajeSiEliminada);

            return rutina;
        }

        // Obtiene las asignaciones de la rutina solo si se pueden verificar.
        // Si la consulta no está configurada o falla, lanza una excepción
        // para que nunca se interprete como ausencia de asignaciones.
        private List<AsignacionRutina> ObtenerAsignacionesVerificadas(int idRutina)
        {
            if (asignaciones == null)
                throw new InvalidOperationException(
                    "No es posible verificar las asignaciones de la rutina " +
                    "porque la consulta de asignaciones no está configurada.");

            try
            {
                return asignaciones.ObtenerAsignacionesPorRutina(idRutina)
                    ?? throw new InvalidOperationException(
                        "No es posible verificar las asignaciones de la rutina " +
                        "porque la consulta no devolvió resultados.");
            }
            catch (Exception ex) when (ex is not InvalidOperationException)
            {
                throw new InvalidOperationException(
                    "No es posible verificar las asignaciones de la rutina. " + ex.Message, ex);
            }
        }

        // Valida que el entrenador exista, sea personal y tenga la cuenta activa.
        // El rol y la acción completan los mensajes: "creador"/"crear" o "responsable"/"modificar".
        private Entrenador ValidarEntrenador(int? idEntrenador, string rol, string accion)
        {
            if (idEntrenador == null)
                throw new ArgumentException($"Debe seleccionar el entrenador {rol}.");

            Entrenador entrenador = entrenadorController.ObtenerEntrenadorPorId(idEntrenador.Value)
                ?? throw new ArgumentException($"El entrenador {rol} seleccionado no existe.");

            if (entrenador.Tipo != TipoEntrenador.EntrenadorPersonal)
                throw new ArgumentException(
                    $"Solo un entrenador personal puede {accion} rutinas de ejercicio.");

            if (entrenador.Estado != EstadoCuenta.Activo)
                throw new ArgumentException($"El entrenador {rol} no tiene la cuenta activa.");

            return entrenador;
        }

        // Valida los datos generales y devuelve los días ordenados y sin repetir.
        private static DatosGeneralesRutina ValidarDatosGenerales(
            string nombre,
            ObjetivoRutina? objetivo,
            NivelDificultad? dificultad,
            string descripcion,
            int duracionMinutos,
            IEnumerable<DiaSemana> diasEntrenamiento)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException("Debe ingresar el nombre de la rutina.");

            if (nombre.Trim().Length > LongitudMaximaNombre)
                throw new ArgumentException(
                    $"El nombre de la rutina no puede superar {LongitudMaximaNombre} caracteres.");

            if (objetivo == null || !Enum.IsDefined(objetivo.Value))
                throw new ArgumentException("Debe seleccionar el objetivo de la rutina.");

            if (dificultad == null || !Enum.IsDefined(dificultad.Value))
                throw new ArgumentException("Debe seleccionar el nivel de dificultad.");

            if (string.IsNullOrWhiteSpace(descripcion))
                throw new ArgumentException("Debe ingresar la descripción de la rutina.");

            if (descripcion.Trim().Length > LongitudMaximaDescripcion)
                throw new ArgumentException(
                    $"La descripción de la rutina no puede superar {LongitudMaximaDescripcion} caracteres.");

            if (duracionMinutos <= 0)
                throw new ArgumentException(
                    "La duración estimada debe ser un número entero de minutos mayor que cero.");

            List<DiaSemana> dias = (diasEntrenamiento ?? Enumerable.Empty<DiaSemana>())
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            if (dias.Count == 0)
                throw new ArgumentException("Debe seleccionar al menos un día de entrenamiento.");

            if (dias.Any(d => !Enum.IsDefined(d)))
                throw new ArgumentException("Los días de entrenamiento seleccionados no son válidos.");

            return new DatosGeneralesRutina(
                nombre.Trim(), objetivo.Value, dificultad.Value, descripcion.Trim(), duracionMinutos, dias);
        }

        // Valida cada ejercicio, el orden dentro de cada día
        // y que todos los días seleccionados tengan ejercicios.
        private static void ValidarEjercicios(IReadOnlyList<DatosEjercicio> ejercicios, List<DiaSemana> dias)
        {
            if (ejercicios == null || ejercicios.Count == 0)
                throw new ArgumentException("La rutina debe contener al menos un ejercicio.");

            for (int i = 0; i < ejercicios.Count; i++)
                ValidarEjercicio(i, ejercicios[i], dias);

            var ordenRepetido = ejercicios
                .Select((e, indice) => new { e, indice })
                .GroupBy(x => new { x.e.Dia, x.e.Orden })
                .FirstOrDefault(g => g.Count() > 1);

            if (ordenRepetido != null)
            {
                var segundo = ordenRepetido.Skip(1).First();
                throw new ValidacionEjercicioException(
                    segundo.indice,
                    $"{DescribirEjercicio(segundo.indice, segundo.e)}: ya existe otro ejercicio " +
                    $"con el orden {segundo.e.Orden} en ese día.");
            }

            DiaSemana? diaSinEjercicios = dias
                .Cast<DiaSemana?>()
                .FirstOrDefault(d => ejercicios.All(e => e.Dia != d));

            if (diaSinEjercicios != null)
                throw new ArgumentException(
                    $"El día {NombreDia(diaSinEjercicios.Value)} no tiene ejercicios. " +
                    "Agregue al menos un ejercicio o desmárquelo.");
        }

        // Valida los identificadores de los ejercicios. En una rutina nueva
        // ningún ejercicio puede traer identificador; al modificar, solo se
        // aceptan identificadores que pertenecen hoy a la rutina y sin repetir.
        // Así no se puede volver a usar el identificador de un ejercicio eliminado.
        private static void ValidarIdsEjercicios(IReadOnlyList<DatosEjercicio> ejercicios, Rutina? rutinaActual)
        {
            HashSet<int> idsActuales = rutinaActual?.Ejercicios.Select(e => e.Id).ToHashSet() ?? new HashSet<int>();
            HashSet<int> idsUsados = new();

            for (int i = 0; i < ejercicios.Count; i++)
            {
                int? id = ejercicios[i].Id;

                if (id == null)
                    continue;

                string descripcion = DescribirEjercicio(i, ejercicios[i]);

                if (rutinaActual == null)
                    throw new ValidacionEjercicioException(
                        i, $"{descripcion}: un ejercicio nuevo no puede tener un identificador asignado.");

                if (!idsActuales.Contains(id.Value))
                    throw new ValidacionEjercicioException(
                        i, $"{descripcion}: el ejercicio con identificador {id} no pertenece a esta rutina.");

                if (!idsUsados.Add(id.Value))
                    throw new ValidacionEjercicioException(
                        i, $"{descripcion}: el identificador {id} está repetido.");
            }
        }

        // Crea los ejercicios ordenados por día y orden. Los existentes conservan
        // su identificador y los nuevos reciben identificadores consecutivos
        // a partir de primerIdNuevo.
        private static List<EjercicioRutina> ConstruirEjercicios(
            IReadOnlyList<DatosEjercicio> ejercicios,
            int primerIdNuevo)
        {
            List<EjercicioRutina> resultado = new();
            int siguienteIdEjercicio = primerIdNuevo;

            foreach (DatosEjercicio e in ejercicios.OrderBy(e => e.Dia).ThenBy(e => e.Orden))
            {
                int id = e.Id ?? siguienteIdEjercicio++;

                resultado.Add(new EjercicioRutina(
                    id,
                    e.Nombre,
                    e.Descripcion,
                    e.Dia!.Value,
                    e.Orden,
                    e.Series,
                    e.Repeticiones,
                    e.DescansoSegundos,
                    e.PesoRecomendadoKg,
                    e.Indicaciones));
            }

            return resultado;
        }

        // Guarda primero una copia con la rutina reemplazada y solo después
        // actualiza la memoria: si el guardado falla, la memoria no cambia.
        private void ReemplazarYGuardar(Rutina actualizada)
        {
            List<Rutina> rutinasActualizadas = rutinas
                .Select(r => r.Id == actualizada.Id ? actualizada : r)
                .ToList();

            repositorio.GuardarRutinas(rutinasActualizadas);

            int indice = rutinas.FindIndex(r => r.Id == actualizada.Id);
            rutinas[indice] = actualizada;
        }

        // Escribe una cantidad con su texto en singular o plural.
        private static string Cantidad(int cantidad, string singular, string plural) =>
            $"{cantidad} {(cantidad == 1 ? singular : plural)}";

        private static void ValidarEjercicio(
            int indice,
            DatosEjercicio ejercicio,
            List<DiaSemana> dias)
        {
            if (ejercicio == null)
                throw new ValidacionEjercicioException(
                    indice, $"Ejercicio {indice + 1}: los datos no son válidos.");

            string descripcion = DescribirEjercicio(indice, ejercicio);

            [System.Diagnostics.CodeAnalysis.DoesNotReturn]
            void Error(string mensaje) =>
                throw new ValidacionEjercicioException(indice, $"{descripcion}: {mensaje}");

            if (string.IsNullOrWhiteSpace(ejercicio.Nombre))
                Error("debe ingresar el nombre del ejercicio.");

            if (ejercicio.Nombre.Trim().Length > LongitudMaximaNombreEjercicio)
                Error($"el nombre no puede superar {LongitudMaximaNombreEjercicio} caracteres.");

            if (string.IsNullOrWhiteSpace(ejercicio.Descripcion))
                Error("debe ingresar la descripción o indicación básica de ejecución.");

            if (ejercicio.Descripcion.Trim().Length > LongitudMaximaDescripcionEjercicio)
                Error($"la descripción no puede superar {LongitudMaximaDescripcionEjercicio} caracteres.");

            if (ejercicio.Dia == null || !Enum.IsDefined(ejercicio.Dia.Value))
                Error("debe seleccionar el día de entrenamiento del ejercicio.");

            if (!dias.Contains(ejercicio.Dia!.Value))
                Error($"el día {NombreDia(ejercicio.Dia.Value)} no está seleccionado como día de entrenamiento.");

            if (ejercicio.Orden <= 0)
                Error("el orden de ejecución debe ser un número entero mayor que cero.");

            if (ejercicio.Series <= 0)
                Error("las series deben ser un número entero mayor que cero.");

            if (ejercicio.Repeticiones <= 0)
                Error("las repeticiones deben ser un número entero mayor que cero.");

            if (ejercicio.DescansoSegundos < 0)
                Error("el tiempo de descanso no puede ser negativo.");

            if (ejercicio.PesoRecomendadoKg < 0)
                Error("el peso recomendado no puede ser negativo.");

            if (ejercicio.Indicaciones?.Trim().Length > LongitudMaximaIndicaciones)
                Error($"las indicaciones no pueden superar {LongitudMaximaIndicaciones} caracteres.");
        }

        private static string DescribirEjercicio(int indice, DatosEjercicio ejercicio)
        {
            return string.IsNullOrWhiteSpace(ejercicio.Nombre)
                ? $"Ejercicio {indice + 1}"
                : $"Ejercicio {indice + 1} ({ejercicio.Nombre.Trim()})";
        }


        /// <summary>
        /// Obtiene el nombre en español de un día
        /// de la semana representado por la enumeración DiaSemana.
        /// </summary>
        /// <param name="dia">
        /// Día de la semana cuyo nombre se desea obtener.
        /// </param>
        /// <returns>
        /// Nombre del día de la semana en español.
        /// Si el valor no coincide con un día definido,
        /// devuelve su representación como texto.
        /// </returns>
        public static string NombreDia(DiaSemana dia) => dia switch
        {
            DiaSemana.Lunes => "lunes",
            DiaSemana.Martes => "martes",
            DiaSemana.Miercoles => "miércoles",
            DiaSemana.Jueves => "jueves",
            DiaSemana.Viernes => "viernes",
            DiaSemana.Sabado => "sábado",
            DiaSemana.Domingo => "domingo",
            _ => dia.ToString()
        };
    }
}
