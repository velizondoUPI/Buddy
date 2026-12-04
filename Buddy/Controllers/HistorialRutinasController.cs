using System;
using System.Collections.Generic;
using System.Linq;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Consulta el historial de rutinas asignadas a los usuarios combinando los métodos públicos de
    /// <see cref="AsignacionRutinaController"/>, <see cref="RutinaController"/> y <see cref="EntrenadorController"/>.
    /// Es de solo lectura: no tiene repositorio propio y ninguna de sus operaciones escribe datos.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Flujo previsto para Blazor: seleccionar el usuario con <see cref="UsuarioController.ObtenerUsuarios"/>
    /// (o tomarlo de la identidad autenticada); consultar con <see cref="ObtenerHistorial"/>; al seleccionar una
    /// entrada, mostrar <see cref="ObtenerEjercicios"/> agrupados con <see cref="RutinaController.NombreDia"/> y,
    /// si corresponde, <see cref="MensajeRutinaNoDisponible"/>, <see cref="MensajeRutinaEliminada"/> o
    /// <see cref="MensajeRutinaModificada"/>; si no hay resultados, elegir entre <see cref="MensajeSinHistorial"/>
    /// y <see cref="MensajeSinCoincidencias"/> según <see cref="HayAsignaciones"/>.
    /// </para>
    /// <para>
    /// Un usuario común solo debe consultar su propio historial; la consulta general y la de otros usuarios
    /// deben restringirse al personal autorizado. Comprobar el propietario de una asignación no sustituye la
    /// autenticación ni la autorización.
    /// </para>
    /// <para>
    /// No se conservan versiones históricas de las rutinas: los ejercicios son siempre los de la versión actual.
    /// Las fechas en que se basa <see cref="EntradaHistorialRutina.RutinaModificadaDespuesDeAsignar"/> pueden verse
    /// afectadas por respaldos antiguos, inconsistencias de datos o cambios del reloj. Los datos se cargan al crear
    /// los controladores, las fechas se comparan sin conversiones de zona horaria y no hay paginación.
    /// </para>
    /// </remarks>
    public class HistorialRutinasController
    {
        /// <summary>
        /// Mensaje para un historial sin ninguna asignación.
        /// </summary>
        public const string MensajeSinHistorial = "No hay rutinas asignadas en el historial.";

        /// <summary>
        /// Mensaje para una búsqueda sin resultados cuando sí existen asignaciones.
        /// </summary>
        public const string MensajeSinCoincidencias = "No hay rutinas asignadas que coincidan con los filtros seleccionados.";

        /// <summary>
        /// Mensaje para una asignación cuya rutina no existe.
        /// </summary>
        public const string MensajeRutinaNoDisponible = "La información de la rutina de esta asignación no está disponible.";

        /// <summary>
        /// Mensaje para una asignación cuya rutina se eliminó de forma lógica.
        /// </summary>
        public const string MensajeRutinaEliminada = "Esta rutina fue eliminada; se conserva para el historial.";

        /// <summary>
        /// Mensaje para una asignación cuya rutina se modificó después de asignarse.
        /// </summary>
        public const string MensajeRutinaModificada =
            "La rutina se modificó después de esta asignación; los ejercicios corresponden a su versión actual.";

        private const string MensajeUsuarioInvalido = "El usuario seleccionado no es válido.";

        private readonly AsignacionRutinaController asignaciones;
        private readonly RutinaController rutinas;
        private readonly EntrenadorController entrenadores;

        /// <summary>
        /// Inicializa el historial con los controladores que ya cargaron los datos.
        /// </summary>
        /// <param name="asignaciones">Controlador que proporciona las asignaciones.</param>
        /// <param name="rutinas">Controlador que proporciona las rutinas, incluidas las eliminadas.</param>
        /// <param name="entrenadores">Controlador que proporciona los entrenadores.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando alguno de los controladores es null.</exception>
        public HistorialRutinasController(
            AsignacionRutinaController asignaciones, RutinaController rutinas, EntrenadorController entrenadores)
        {
            this.asignaciones = asignaciones ?? throw new ArgumentNullException(nameof(asignaciones));
            this.rutinas = rutinas ?? throw new ArgumentNullException(nameof(rutinas));
            this.entrenadores = entrenadores ?? throw new ArgumentNullException(nameof(entrenadores));
        }

        /// <summary>
        /// Indica si las asignaciones, las rutinas o los entrenadores se recuperaron desde una copia de respaldo.
        /// Advierte sobre la procedencia de los datos, pero no garantiza su consistencia entre los archivos.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo =>
            asignaciones.DatosRecuperadosDelRespaldo || rutinas.DatosRecuperadosDelRespaldo || entrenadores.DatosRecuperadosDelRespaldo;

        /// <summary>
        /// Obtiene el historial de rutinas asignadas, de la fecha de asignación más reciente a la más antigua y,
        /// a igual fecha y hora, por identificador descendente. Incluye las asignaciones cuya rutina o entrenador
        /// ya no existen y no exige que el usuario siga registrado. No modifica datos ni escribe archivos.
        /// </summary>
        /// <param name="idUsuario">Usuario cuyo historial se consulta, o null para todos (personal autorizado).</param>
        /// <param name="desde">Primer día incluido, según la fecha de asignación; se ignora la hora. Null para no limitar.</param>
        /// <param name="hasta">Último día incluido, según la fecha de asignación; se ignora la hora. Null para no limitar.</param>
        /// <param name="estado">Estado del período por el que se filtra, o null para todos.</param>
        /// <returns>Nueva lista con las entradas encontradas, o una lista vacía si no hay ninguna.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el usuario es menor o igual a cero, el estado no es válido
        /// o la fecha inicial es posterior a la final.
        /// </exception>
        public List<EntradaHistorialRutina> ObtenerHistorial(
            int? idUsuario = null, DateTime? desde = null, DateTime? hasta = null, EstadoAsignacion? estado = null)
        {
            if (idUsuario != null)
                ValidarIdentificador(idUsuario.Value, MensajeUsuarioInvalido);
            if (estado != null && !Enum.IsDefined(estado.Value))
                throw new ArgumentException("El estado seleccionado no es válido.");
            if (desde?.Date > hasta?.Date)
                throw new ArgumentException("La fecha inicial no puede ser posterior a la fecha final.");
            // Una sola fecha de referencia para filtrar y proyectar los estados de toda la consulta.
            DateTime hoy = DateTime.Today;
            // Se comparan días completos con Date, sin sumar días, para no desbordar con DateTime.MaxValue.
            return asignaciones.ObtenerAsignaciones()
                .Where(a => (idUsuario == null || a.IdUsuario == idUsuario) && (estado == null || a.CalcularEstado(hoy) == estado) &&
                            (desde == null || a.FechaCreacion.Date >= desde.Value.Date) &&
                            (hasta == null || a.FechaCreacion.Date <= hasta.Value.Date))
                .OrderByDescending(a => a.FechaCreacion).ThenByDescending(a => a.Id)
                .Select(a => Proyectar(a, hoy)).ToList();
        }

        /// <summary>
        /// Obtiene una entrada del historial de un usuario. No modifica datos ni escribe archivos.
        /// </summary>
        /// <param name="idUsuario">Usuario propietario de la asignación, mayor que cero.</param>
        /// <param name="idAsignacion">Identificador de la asignación, mayor que cero.</param>
        /// <returns>La entrada del historial correspondiente.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún identificador no es válido, o la asignación no existe o pertenece a otro usuario.
        /// </exception>
        public EntradaHistorialRutina ObtenerEntrada(int idUsuario, int idAsignacion) =>
            Proyectar(BuscarDelUsuario(idUsuario, idAsignacion), DateTime.Today);

        /// <summary>
        /// Obtiene los ejercicios de la rutina de una asignación del usuario, ordenados por día y orden.
        /// Corresponden a la versión actual de la rutina, también si fue eliminada de forma lógica.
        /// No modifica datos ni escribe archivos.
        /// </summary>
        /// <param name="idUsuario">Usuario propietario de la asignación, mayor que cero.</param>
        /// <param name="idAsignacion">Identificador de la asignación, mayor que cero.</param>
        /// <returns>Colección de solo lectura con los ejercicios, o vacía si la rutina no existe. Nunca es null.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún identificador no es válido, o la asignación no existe o pertenece a otro usuario.
        /// </exception>
        public IReadOnlyList<EjercicioRutina> ObtenerEjercicios(int idUsuario, int idAsignacion)
        {
            AsignacionRutina asignacion = BuscarDelUsuario(idUsuario, idAsignacion);
            // Una rutina siempre tiene ejercicios, así que una colección vacía solo indica que no está disponible.
            return rutinas.ObtenerRutinaPorId(asignacion.IdRutina)?.Ejercicios ?? Array.Empty<EjercicioRutina>();
        }

        /// <summary>
        /// Indica si existe alguna asignación, sin aplicar filtros de fecha ni de estado, para elegir entre
        /// <see cref="MensajeSinHistorial"/> y <see cref="MensajeSinCoincidencias"/>.
        /// </summary>
        /// <param name="idUsuario">Usuario cuyas asignaciones se consideran, o null para todos.</param>
        /// <returns>true si hay al menos una asignación; false en caso contrario.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el usuario es menor o igual a cero.</exception>
        public bool HayAsignaciones(int? idUsuario = null)
        {
            if (idUsuario != null)
                ValidarIdentificador(idUsuario.Value, MensajeUsuarioInvalido);
            return asignaciones.ObtenerAsignaciones().Any(a => idUsuario == null || a.IdUsuario == idUsuario);
        }

        private static void ValidarIdentificador(int id, string mensaje)
        {
            if (id <= 0)
                throw new ArgumentException(mensaje);
        }

        // Una asignación de otro usuario se trata como inexistente, sin revelar a quién pertenece.
        private AsignacionRutina BuscarDelUsuario(int idUsuario, int idAsignacion)
        {
            ValidarIdentificador(idUsuario, MensajeUsuarioInvalido);
            ValidarIdentificador(idAsignacion, "La asignación seleccionada no es válida.");
            AsignacionRutina? asignacion = asignaciones.ObtenerAsignacionPorId(idAsignacion);
            if (asignacion == null || asignacion.IdUsuario != idUsuario)
                throw new ArgumentException("La asignación seleccionada no existe.");
            return asignacion;
        }

        // Las referencias inexistentes quedan en null; la asignación nunca se oculta ni se modifica.
        private EntradaHistorialRutina Proyectar(AsignacionRutina asignacion, DateTime hoy)
        {
            Rutina? rutina = rutinas.ObtenerRutinaPorId(asignacion.IdRutina);
            Entrenador? entrenador = entrenadores.ObtenerEntrenadorPorId(asignacion.IdEntrenador);
            return new EntradaHistorialRutina(
                asignacion.Id,
                asignacion.IdUsuario,
                asignacion.IdRutina,
                asignacion.IdEntrenador,
                rutina?.Nombre,
                rutina?.Estado,
                // Una fecha de modificación null o no posterior da false; la eliminación no cambia esa fecha.
                rutina?.FechaModificacion > asignacion.FechaCreacion,
                asignacion.FechaCreacion,
                asignacion.FechaInicio,
                asignacion.FechaFin,
                asignacion.CalcularEstado(hoy),
                asignacion.FrecuenciaSemanal,
                asignacion.Indicaciones,
                entrenador?.NombreCompleto);
        }
    }
}
