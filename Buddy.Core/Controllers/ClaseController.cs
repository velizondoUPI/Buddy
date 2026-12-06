using System;
using System.Collections.Generic;
using System.Linq;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Gestiona el registro, la consulta y la asignación de instructores de las
    /// clases del gimnasio: valida los datos ingresados, impide nombres duplicados
    /// y horarios superpuestos de un mismo instructor, guarda las clases mediante
    /// <see cref="ClaseRepository"/> y permite buscarlas sin modificarlas.
    /// Los límites de longitud, duración y capacidad se definen en
    /// <see cref="ClaseGimnasio"/> y <see cref="HorarioClase"/>.
    /// </summary>
    /// <remarks>
    /// Las clases se cargan una vez al crear el controlador y las consultas
    /// trabajan con esos datos en memoria, al igual que los entrenadores consultados
    /// mediante <see cref="EntrenadorController"/>, por lo que no reflejan cambios
    /// hechos por otra sesión. Esta limitación de concurrencia debe revisarse
    /// durante la migración a Blazor.
    /// </remarks>
    public class ClaseController
    {
        private readonly List<ClaseGimnasio> clases;
        private readonly ClaseRepository repositorio;
        // Solo se utiliza para consultar entrenadores; nunca los modifica.
        private readonly EntrenadorController entrenadorController;
        private int siguienteId;

        /// <summary>
        /// Inicializa el controlador de clases con el repositorio predeterminado.
        /// </summary>
        /// <param name="entrenadorController">
        /// Controlador utilizado para consultar los entrenadores que imparten las clases.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Se produce cuando el controlador de entrenadores es null.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar las clases almacenadas.
        /// </exception>
        public ClaseController(EntrenadorController entrenadorController)
            : this(new ClaseRepository(), entrenadorController)
        {
        }

        /// <summary>
        /// Inicializa el controlador de clases con las dependencias indicadas,
        /// carga las clases almacenadas y determina el siguiente identificador.
        /// </summary>
        /// <param name="repositorio">Repositorio utilizado para cargar y guardar las clases.</param>
        /// <param name="entrenadorController">
        /// Controlador utilizado para consultar los entrenadores que imparten las clases.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Se produce cuando el repositorio o el controlador de entrenadores es null.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar las clases almacenadas.
        /// </exception>
        public ClaseController(ClaseRepository repositorio, EntrenadorController entrenadorController)
        {
            this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
            this.entrenadorController = entrenadorController
                ?? throw new ArgumentNullException(nameof(entrenadorController));
            clases = repositorio.CargarClases();
            siguienteId = clases.Count > 0 ? clases.Max(c => c.Id) + 1 : 1;
        }

        /// <summary>
        /// Registra una nueva clase del gimnasio en estado activo.
        /// Valida el nombre, la descripción, los horarios y la capacidad,
        /// comprueba que el nombre no esté registrado y guarda la clase.
        /// Si el guardado falla, la clase no queda en memoria
        /// y su identificador no se consume.
        /// </summary>
        /// <param name="nombre">
        /// Nombre de la clase. Se eliminan los espacios sobrantes y no puede
        /// coincidir con otra clase, sin distinguir mayúsculas pero sí tildes.
        /// </param>
        /// <param name="descripcion">Descripción obligatoria de la clase.</param>
        /// <param name="horarios">
        /// Horarios semanales de la clase. Debe haber al menos uno y no pueden
        /// superponerse entre sí; los horarios consecutivos están permitidos.
        /// Las coincidencias con horarios de otras clases no se validan.
        /// </param>
        /// <param name="capacidadMaxima">Cantidad máxima de participantes por sesión.</param>
        /// <returns>La clase registrada y guardada.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún dato es inválido o el nombre ya está registrado.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando los datos se recuperaron desde el respaldo
        /// y el guardado está bloqueado.
        /// </exception>
        /// <remarks>
        /// La verificación de nombres duplicados y el siguiente identificador se calculan
        /// con los datos en memoria y no contemplan varias sesiones simultáneas. Esta limitación de concurrencia
        /// debe revisarse durante la migración a Blazor.
        /// </remarks>
        public ClaseGimnasio RegistrarClase(
            string nombre,
            string descripcion,
            IReadOnlyList<DatosHorario> horarios,
            int capacidadMaxima)
        {
            string nombreNormalizado = ValidarNombre(nombre);
            string descripcionValidada = ValidarDescripcion(descripcion);
            List<HorarioClase> horariosClase = ValidarHorarios(horarios);
            ValidarCapacidad(capacidadMaxima);
            ValidarNombreDisponible(nombreNormalizado);
            ClaseGimnasio nuevaClase = new ClaseGimnasio(
                siguienteId,
                nombreNormalizado,
                descripcionValidada,
                horariosClase,
                capacidadMaxima,
                DateTime.Now,
                EstadoClase.Activa);
            clases.Add(nuevaClase);
            try
            {
                repositorio.GuardarClases(clases);
            }
            catch
            {
                // Si no se pudo guardar, la clase no queda en memoria.
                clases.Remove(nuevaClase);
                throw;
            }
            siguienteId++;
            return nuevaClase;
        }

        /// <summary>
        /// Busca una clase registrada mediante su identificador.
        /// </summary>
        /// <param name="id">Identificador de la clase.</param>
        /// <returns>La clase correspondiente, o null si no existe.</returns>
        public ClaseGimnasio? ObtenerClasePorId(int id) => clases.FirstOrDefault(c => c.Id == id);

        /// <summary>
        /// Obtiene las clases activas, ordenadas por nombre y, como criterio
        /// secundario, por identificador. Equivale a <see cref="BuscarClases"/> sin filtros.
        /// </summary>
        /// <returns>Nueva lista con las clases activas, o una lista vacía si no hay ninguna.</returns>
        public List<ClaseGimnasio> ObtenerClasesDisponibles() => BuscarClases();

        /// <summary>
        /// Indica si existen clases registradas. Permite diferenciar la ausencia
        /// de clases de una búsqueda que no produjo coincidencias.
        /// </summary>
        /// <param name="incluirInactivas">
        /// Si es true, se consideran todas las clases; por defecto solo las activas.
        /// </param>
        /// <returns>true si existe al menos una clase que cumpla la condición.</returns>
        public bool HayClasesRegistradas(bool incluirInactivas = false) =>
            incluirInactivas ? clases.Count > 0 : clases.Any(c => c.Estado == EstadoClase.Activa);

        /// <summary>
        /// Busca clases por nombre, día y rango horario. Todos los filtros son
        /// opcionales y pueden combinarse. El día y el rango horario deben
        /// cumplirse en una misma sesión, y cada clase aparece una sola vez
        /// aunque varias de sus sesiones coincidan. La consulta no modifica
        /// los datos en memoria ni el archivo JSON. La capacidad de cada clase
        /// es la máxima por sesión, no la cantidad de cupos restantes.
        /// </summary>
        /// <param name="texto">
        /// Texto que debe contener el nombre de la clase. Se normalizan sus espacios;
        /// no distingue mayúsculas, pero sí tildes. Si es null o está vacío, no se filtra.
        /// </param>
        /// <param name="dia">Día en que debe impartirse la sesión, o null para no filtrar.</param>
        /// <param name="desde">
        /// Hora a partir de la cual debe empezar la sesión, incluida, o null para no filtrar.
        /// </param>
        /// <param name="hasta">
        /// Hora a la que, como máximo, debe terminar la sesión, incluida, o null para no filtrar.
        /// </param>
        /// <param name="incluirInactivas">
        /// Si es true, también se buscan las clases inactivas; por defecto solo las activas.
        /// </param>
        /// <param name="idInstructor">
        /// Identificador del instructor asignado a la clase, o null para no filtrar.
        /// No es necesario que el instructor exista: si no tiene clases, no hay resultados.
        /// </param>
        /// <returns>
        /// Nueva lista con las clases que cumplen los filtros, ordenadas por nombre
        /// y luego por identificador, o una lista vacía si no hay coincidencias.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el día no es válido, alguna hora tiene segundos
        /// o fracciones de segundo, la hora inicial no es anterior a la final
        /// o el identificador del instructor no es mayor que cero.
        /// Los filtros se validan aunque no existan clases registradas.
        /// </exception>
        public List<ClaseGimnasio> BuscarClases(
            string? texto = null,
            DiaSemana? dia = null,
            TimeOnly? desde = null,
            TimeOnly? hasta = null,
            bool incluirInactivas = false,
            int? idInstructor = null)
        {
            ValidarFiltrosHorario(dia, desde, hasta);
            if (idInstructor != null && idInstructor <= 0)
                throw new ArgumentException("El instructor seleccionado no es válido.");
            string busqueda = string.IsNullOrWhiteSpace(texto) ? string.Empty : NormalizarNombre(texto);
            return clases
                .Where(c => incluirInactivas || c.Estado == EstadoClase.Activa)
                .Where(c => idInstructor == null || c.IdInstructor == idInstructor)
                .Where(c => busqueda.Length == 0 ||
                            NormalizarNombre(c.Nombre).Contains(busqueda, StringComparison.OrdinalIgnoreCase))
                .Where(c => c.Horarios.Any(h => CoincideConHorario(h, dia, desde, hasta)))
                .OrderBy(c => c.Nombre, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(c => c.Id)
                .ToList();
        }

        /// <summary>
        /// Obtiene el mensaje informativo que corresponde a una consulta sin resultados.
        /// Debe utilizarse únicamente cuando la búsqueda devolvió una lista vacía.
        /// El mensaje no depende de la interfaz utilizada.
        /// </summary>
        /// <param name="incluirInactivas">
        /// El mismo valor utilizado en la búsqueda que no produjo resultados.
        /// </param>
        /// <returns>
        /// Un mensaje que indica si no hay clases registradas, si no hay clases
        /// activas o si ninguna clase cumple los criterios de búsqueda.
        /// </returns>
        public string ObtenerMensajeSinResultados(bool incluirInactivas = false)
        {
            if (!HayClasesRegistradas(incluirInactivas: true))
                return "No hay clases registradas.";
            if (!incluirInactivas && !HayClasesRegistradas())
                return "No hay clases disponibles en este momento.";
            return "No se encontraron clases con los criterios indicados.";
        }

        /// <summary>
        /// Asigna un instructor responsable de todos los horarios de una clase activa,
        /// o lo reemplaza si la clase ya tenía uno. Verifica que el instructor exista,
        /// sea instructor de clases grupales, tenga la cuenta activa y no imparta otra
        /// clase activa en un horario que se superponga con alguno de esta clase.
        /// Conserva los demás datos de la clase y registra la fecha de asignación.
        /// Si el guardado falla, la clase conserva el instructor y la fecha anteriores.
        /// </summary>
        /// <param name="idClase">Identificador de la clase.</param>
        /// <param name="idInstructor">Identificador del entrenador seleccionado como instructor.</param>
        /// <returns>La clase con el instructor asignado.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando la clase no existe o no está activa, no se seleccionó
        /// un instructor, el instructor no existe, no cumple los requisitos,
        /// ya está asignado a esta clase o tiene un conflicto de horario.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando los datos se recuperaron desde el respaldo
        /// y el guardado está bloqueado.
        /// </exception>
        /// <remarks>
        /// Las clases inactivas no se consideran al buscar conflictos, por lo que una
        /// futura reactivación de clases deberá validar nuevamente la disponibilidad
        /// del instructor. Al reasignar no se conserva un historial de instructores
        /// anteriores. Los conflictos se verifican con los datos en memoria y no
        /// contemplan varias sesiones simultáneas; debe revisarse en la migración a Blazor.
        /// </remarks>
        public ClaseGimnasio AsignarInstructor(int idClase, int? idInstructor)
        {
            ClaseGimnasio actual = ObtenerClaseActiva(idClase);
            if (idInstructor == null)
                throw new ArgumentException("Debe seleccionar un instructor.");
            Entrenador instructor = entrenadorController.ObtenerEntrenadorPorId(idInstructor.Value)
                ?? throw new ArgumentException("El instructor seleccionado no existe.");
            string? motivo = ObtenerMotivoNoHabilitado(instructor);
            if (motivo != null)
                throw new ArgumentException(motivo);
            if (actual.IdInstructor == instructor.Id)
                throw new ArgumentException("La clase ya tiene asignado a este instructor.");
            ClaseGimnasio? conflicto = BuscarConflicto(actual, instructor.Id);
            if (conflicto != null)
                throw new ArgumentException(
                    $"El instructor ya imparte la clase \"{conflicto.Nombre}\" " +
                    "en un horario que se superpone con esta clase.");
            ClaseGimnasio actualizada = CopiarConInstructor(actual, instructor.Id, DateTime.Now);
            ReemplazarYGuardar(actualizada);
            return actualizada;
        }

        /// <summary>
        /// Retira el instructor de una clase activa, que queda sin instructor asignado
        /// y libera sus horarios para otras asignaciones. Conserva los demás datos.
        /// Si el guardado falla, la clase conserva el instructor y la fecha anteriores.
        /// </summary>
        /// <param name="idClase">Identificador de la clase.</param>
        /// <returns>La clase sin instructor asignado.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando la clase no existe, no está activa o no tiene instructor asignado.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando los datos se recuperaron desde el respaldo
        /// y el guardado está bloqueado.
        /// </exception>
        public ClaseGimnasio RetirarInstructor(int idClase)
        {
            ClaseGimnasio actual = ObtenerClaseActiva(idClase);
            if (actual.IdInstructor == null)
                throw new ArgumentException("La clase no tiene un instructor asignado.");
            ClaseGimnasio actualizada = CopiarConInstructor(actual, idInstructor: null, fechaAsignacion: null);
            ReemplazarYGuardar(actualizada);
            return actualizada;
        }

        /// <summary>
        /// Consulta el instructor asignado a una clase, activa o inactiva, e indica
        /// su situación actual sin modificar la asignación. Devuelve solo datos
        /// públicos del instructor, sin credenciales.
        /// </summary>
        /// <param name="idClase">Identificador de la clase.</param>
        /// <returns>
        /// El resultado con la situación: sin instructor, habilitado, que no cumple
        /// los requisitos (cambió de tipo o su cuenta está inactiva) o no registrado.
        /// </returns>
        /// <exception cref="ArgumentException">Se produce cuando la clase no existe.</exception>
        public InstructorAsignado ObtenerInstructorAsignado(int idClase)
        {
            ClaseGimnasio clase = ObtenerClasePorId(idClase)
                ?? throw new ArgumentException("La clase seleccionada no existe.");
            if (clase.IdInstructor == null)
                return new InstructorAsignado(SituacionInstructor.SinInstructor, null, null, null);
            Entrenador? instructor = entrenadorController.ObtenerEntrenadorPorId(clase.IdInstructor.Value);
            if (instructor == null)
                return new InstructorAsignado(
                    SituacionInstructor.NoRegistrado, clase.IdInstructor, clase.FechaAsignacionInstructor, null);
            SituacionInstructor situacion = ObtenerMotivoNoHabilitado(instructor) == null
                ? SituacionInstructor.Habilitado
                : SituacionInstructor.NoCumpleRequisitos;
            return new InstructorAsignado(
                situacion, clase.IdInstructor, clase.FechaAsignacionInstructor, DatosInstructor.Desde(instructor));
        }

        /// <summary>
        /// Obtiene los instructores que se pueden asignar a una clase activa:
        /// instructores de clases grupales con la cuenta activa que no imparten
        /// otra clase activa en un horario superpuesto. Excluye al instructor actual.
        /// Devuelve solo datos públicos, sin credenciales, y no modifica los datos.
        /// </summary>
        /// <param name="idClase">Identificador de la clase.</param>
        /// <returns>
        /// Nueva lista ordenada por nombre completo y luego por identificador,
        /// o una lista vacía si no hay instructores disponibles.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando la clase no existe o no está activa.
        /// </exception>
        public List<DatosInstructor> ObtenerInstructoresDisponibles(int idClase)
        {
            ClaseGimnasio clase = ObtenerClaseActiva(idClase);
            return entrenadorController.ObtenerEntrenadores()
                .Where(e => ObtenerMotivoNoHabilitado(e) == null &&
                            e.Id != clase.IdInstructor &&
                            BuscarConflicto(clase, e.Id) == null)
                .OrderBy(e => e.NombreCompleto, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(e => e.Id)
                .Select(DatosInstructor.Desde)
                .ToList();
        }

        // Elimina los espacios al inicio, al final y los repetidos entre palabras.
        private static string NormalizarNombre(string nombre) =>
            string.Join(' ', nombre.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        private static string ValidarNombre(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException("Debe ingresar el nombre de la clase.");
            string normalizado = NormalizarNombre(nombre);
            if (normalizado.Length > ClaseGimnasio.LongitudMaximaNombre)
                throw new ArgumentException(
                    $"El nombre de la clase no puede superar {ClaseGimnasio.LongitudMaximaNombre} caracteres.");
            return normalizado;
        }

        private static string ValidarDescripcion(string descripcion)
        {
            if (string.IsNullOrWhiteSpace(descripcion))
                throw new ArgumentException("Debe ingresar la descripción de la clase.");
            string recortada = descripcion.Trim();
            if (recortada.Length > ClaseGimnasio.LongitudMaximaDescripcion)
                throw new ArgumentException(
                    $"La descripción de la clase no puede superar {ClaseGimnasio.LongitudMaximaDescripcion} caracteres.");
            return recortada;
        }

        // Valida cada horario con las reglas de HorarioClase e indica su número en los mensajes.
        private static List<HorarioClase> ValidarHorarios(IReadOnlyList<DatosHorario> horarios)
        {
            if (horarios == null || horarios.Count == 0)
                throw new ArgumentException("Debe agregar al menos un horario.");
            List<HorarioClase> resultado = new List<HorarioClase>();
            for (int i = 0; i < horarios.Count; i++)
            {
                int numero = i + 1;
                DatosHorario? datos = horarios[i];
                if (datos == null)
                    throw new ArgumentException(ConNumeroHorario("Faltan los datos del horario.", numero));
                if (datos.Dia == null)
                    throw new ArgumentException(ConNumeroHorario("Debe seleccionar el día.", numero));
                if (datos.HoraInicio == null)
                    throw new ArgumentException(ConNumeroHorario("Debe indicar la hora de inicio.", numero));
                if (datos.HoraFin == null)
                    throw new ArgumentException(ConNumeroHorario("Debe indicar la hora de finalización.", numero));
                string? error = HorarioClase.ObtenerErrorValidacion(
                    datos.Dia.Value, datos.HoraInicio.Value, datos.HoraFin.Value);
                if (error != null)
                    throw new ArgumentException(ConNumeroHorario(error, numero));
                HorarioClase horario = new HorarioClase(datos.Dia.Value, datos.HoraInicio.Value, datos.HoraFin.Value);
                int superpuesto = resultado.FindIndex(horario.SeSuperponeCon);
                if (superpuesto >= 0)
                    throw new ArgumentException($"Los horarios {superpuesto + 1} y {numero} se superponen.");
                resultado.Add(horario);
            }
            return resultado;
        }

        private static void ValidarCapacidad(int capacidadMaxima)
        {
            if (capacidadMaxima < ClaseGimnasio.CapacidadMinimaPermitida ||
                capacidadMaxima > ClaseGimnasio.CapacidadMaximaPermitida)
                throw new ArgumentException(
                    $"La capacidad máxima debe estar entre {ClaseGimnasio.CapacidadMinimaPermitida} " +
                    $"y {ClaseGimnasio.CapacidadMaximaPermitida} personas.");
        }

        // Compara sin distinguir mayúsculas, pero sí tildes, igual que la búsqueda de rutinas.
        private void ValidarNombreDisponible(string nombreNormalizado)
        {
            if (clases.Any(c => string.Equals(
                    NormalizarNombre(c.Nombre), nombreNormalizado, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException(
                    $"Ya existe una clase registrada con el nombre \"{nombreNormalizado}\".");
        }

        private static void ValidarFiltrosHorario(DiaSemana? dia, TimeOnly? desde, TimeOnly? hasta)
        {
            if (dia != null && !Enum.IsDefined(dia.Value))
                throw new ArgumentException("El día seleccionado no es válido.");
            if ((desde != null && !HorarioClase.EsMinutoExacto(desde.Value)) ||
                (hasta != null && !HorarioClase.EsMinutoExacto(hasta.Value)))
                throw new ArgumentException("Las horas de búsqueda deben indicarse en horas y minutos, sin segundos.");
            if (desde != null && hasta != null && desde.Value >= hasta.Value)
                throw new ArgumentException("La hora inicial de búsqueda debe ser anterior a la hora final.");
        }

        // La sesión debe ser del día indicado y estar contenida en el rango, con los extremos incluidos.
        private static bool CoincideConHorario(HorarioClase horario, DiaSemana? dia, TimeOnly? desde, TimeOnly? hasta) =>
            (dia == null || horario.Dia == dia.Value) &&
            (desde == null || horario.HoraInicio >= desde.Value) &&
            (hasta == null || horario.HoraFin <= hasta.Value);

        private ClaseGimnasio ObtenerClaseActiva(int idClase)
        {
            ClaseGimnasio clase = ObtenerClasePorId(idClase)
                ?? throw new ArgumentException("La clase seleccionada no existe.");
            if (clase.Estado != EstadoClase.Activa)
                throw new ArgumentException("La clase seleccionada no está activa.");
            return clase;
        }

        // Devuelve null si el entrenador puede impartir clases, o el motivo por el que no puede.
        private static string? ObtenerMotivoNoHabilitado(Entrenador entrenador)
        {
            if (entrenador.Tipo != TipoEntrenador.InstructorClasesGrupales)
                return "Solo un instructor de clases grupales puede impartir clases.";
            if (entrenador.Estado != EstadoCuenta.Activo)
                return "El instructor seleccionado no tiene la cuenta activa.";
            return null;
        }

        // Busca otra clase activa del instructor con algún horario superpuesto a los de la clase indicada.
        private ClaseGimnasio? BuscarConflicto(ClaseGimnasio clase, int idInstructor) =>
            clases.FirstOrDefault(c =>
                c.Id != clase.Id &&
                c.Estado == EstadoClase.Activa &&
                c.IdInstructor == idInstructor &&
                c.Horarios.Any(h => clase.Horarios.Any(h.SeSuperponeCon)));

        // Crea una copia de la clase con otro instructor, conservando todos los demás datos.
        private static ClaseGimnasio CopiarConInstructor(ClaseGimnasio clase, int? idInstructor, DateTime? fechaAsignacion) =>
            new ClaseGimnasio(
                clase.Id,
                clase.Nombre,
                clase.Descripcion,
                clase.Horarios,
                clase.CapacidadMaxima,
                clase.FechaCreacion,
                clase.Estado,
                idInstructor,
                fechaAsignacion);

        // Guarda primero una copia de la lista; la memoria solo cambia si el guardado tuvo éxito.
        private void ReemplazarYGuardar(ClaseGimnasio actualizada)
        {
            List<ClaseGimnasio> clasesActualizadas = clases
                .Select(c => c.Id == actualizada.Id ? actualizada : c)
                .ToList();
            repositorio.GuardarClases(clasesActualizadas);
            int indice = clases.FindIndex(c => c.Id == actualizada.Id);
            clases[indice] = actualizada;
        }

        // Agrega el número del horario al final del mensaje: "... (horario 2)."
        private static string ConNumeroHorario(string mensaje, int numero) =>
            $"{mensaje.TrimEnd('.')} (horario {numero}).";
    }
}
