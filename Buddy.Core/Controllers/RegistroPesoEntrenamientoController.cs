using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Gestiona el registro y la consulta de los pesos utilizados por los usuarios en los ejercicios de sus rutinas
    /// asignadas, que se guardan mediante <see cref="RegistroPesoEntrenamientoRepository"/>. Las reglas de los valores
    /// de cada registro se definen en <see cref="RegistroPesoEntrenamiento"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Flujo previsto para Blazor: seleccionar el usuario (o tomarlo de la identidad autenticada); elegir una de sus
    /// asignaciones con <see cref="HistorialRutinasController.ObtenerHistorial"/> y uno de sus ejercicios con
    /// <see cref="HistorialRutinasController.ObtenerEjercicios"/>; mostrar el formulario en kilogramos con los límites
    /// de <see cref="RegistroPesoEntrenamiento"/> y los valores prescritos solo como referencia; registrar cada grupo de
    /// series con <see cref="RegistrarPesoEntrenamiento"/>; consultar con <see cref="ObtenerRegistros"/> y mostrar la
    /// tabla o gráfica con <see cref="ObtenerEvolucion"/>. Si no hay resultados, elegir entre
    /// <see cref="MensajeSinRegistros"/> y <see cref="MensajeSinCoincidencias"/> según <see cref="HayRegistros"/>.
    /// </para>
    /// <para>
    /// Los registros con valores idénticos se admiten porque pueden ser grupos de series legítimos. Reintentar es seguro
    /// solo cuando se confirmó que el guardado falló; si el resultado de una operación es incierto, debe consultarse el
    /// historial antes de repetirla. La interfaz debe deshabilitar el botón mientras se procesa y mostrar los registros
    /// guardados; estas medidas no proporcionan idempotencia completa y un duplicado ya guardado todavía no puede
    /// corregirse, porque los registros no se modifican, anulan ni eliminan.
    /// </para>
    /// <para>
    /// Un usuario común solo debe registrar y consultar sus propios pesos; la consulta general y la de otros usuarios
    /// deben restringirse al personal autorizado. Comprobar el propietario no sustituye la autenticación ni la
    /// autorización. Los registros se cargan una vez al crear el controlador y el siguiente identificador se calcula
    /// con los datos en memoria, por lo que la concurrencia entre sesiones queda pendiente. Las fechas se comparan sin
    /// conversiones de zona horaria y no hay paginación. <see cref="UsuarioController"/> no indica si sus datos
    /// provienen de un respaldo, por lo que el registro se valida únicamente con los usuarios que este expone.
    /// </para>
    /// <para>
    /// Integración futura con el catálogo de ejercicios: el catálogo tendrá identificadores globales, distintos de
    /// <see cref="RegistroPesoEntrenamiento.IdEjercicioRutina"/>. Los ejercicios de las rutinas y los registros nuevos
    /// podrán guardar ese identificador global como dato opcional; los registros existentes se conservarán sin cambios
    /// y solo podrán asociarse al catálogo mediante su rutina y su ejercicio, revisados por el administrador, nunca por
    /// coincidencia de nombre. Hasta entonces, la evolución de un mismo ejercicio en rutinas distintas no se combina, y
    /// un ejercicio eliminado y vuelto a crear con otro identificador tiene un historial separado.
    /// </para>
    /// </remarks>
    public class RegistroPesoEntrenamientoController
    {
        /// <summary>
        /// Mensaje para un historial sin ningún registro de pesos.
        /// </summary>
        public const string MensajeSinRegistros = "No hay pesos de entrenamiento registrados.";

        /// <summary>
        /// Mensaje para una búsqueda sin resultados cuando sí existen registros de pesos.
        /// </summary>
        public const string MensajeSinCoincidencias = "No hay pesos de entrenamiento que coincidan con los filtros seleccionados.";

        private const string MensajeUsuarioInvalido = "El usuario seleccionado no es válido.";
        private const string MensajeEjercicioInvalido = "El ejercicio seleccionado no es válido.";
        private const string FormatoFecha = "dd/MM/yyyy";
        private const string MensajeDatosNoConfiables = "se recuperaron desde una copia de respaldo; no se pueden " +
            "registrar pesos de entrenamiento hasta que los datos vuelvan a ser confiables.";

        private readonly List<RegistroPesoEntrenamiento> registros;
        private readonly RegistroPesoEntrenamientoRepository repositorio;
        // Las dependencias solo se utilizan para consultar; nunca se modifican.
        private readonly Func<int, Usuario?> buscarUsuario;
        private readonly RutinaController rutinaController;
        private readonly AsignacionRutinaController asignacionController;
        private int siguienteId;

        /// <summary>
        /// Inicializa el controlador de pesos de entrenamiento con el repositorio predeterminado.
        /// </summary>
        /// <param name="usuarioController">Controlador utilizado para consultar los usuarios.</param>
        /// <param name="rutinaController">Controlador utilizado para consultar las rutinas y sus ejercicios.</param>
        /// <param name="asignacionController">Controlador utilizado para consultar las asignaciones.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando algún controlador es null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar los registros o contienen identificadores repetidos.
        /// </exception>
        public RegistroPesoEntrenamientoController(
            UsuarioController usuarioController,
            RutinaController rutinaController,
            AsignacionRutinaController asignacionController)
            : this(new RegistroPesoEntrenamientoRepository(), CrearBusquedaUsuarios(usuarioController),
                  rutinaController, asignacionController)
        {
        }

        /// <summary>
        /// Inicializa el controlador de pesos de entrenamiento con las dependencias indicadas, carga los registros,
        /// comprueba que sus identificadores no se repitan y determina el siguiente identificador.
        /// </summary>
        /// <remarks>
        /// Un registro con datos inválidos se rechaza al deserializarlo y el repositorio recurre al respaldo. En cambio,
        /// los identificadores repetidos se detectan aquí y no provocan una recuperación automática: el archivo debe
        /// revisarse. Para cargar el historial no se exige que los usuarios, asignaciones, rutinas o ejercicios sigan
        /// existiendo.
        /// </remarks>
        /// <param name="repositorio">Repositorio utilizado para cargar y guardar los registros.</param>
        /// <param name="buscarUsuario">Función que devuelve el usuario con el identificador indicado, o null si no existe.</param>
        /// <param name="rutinaController">Controlador utilizado para consultar las rutinas y sus ejercicios.</param>
        /// <param name="asignacionController">Controlador utilizado para consultar las asignaciones.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando alguna dependencia es null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar los registros o contienen identificadores repetidos.
        /// </exception>
        public RegistroPesoEntrenamientoController(
            RegistroPesoEntrenamientoRepository repositorio,
            Func<int, Usuario?> buscarUsuario,
            RutinaController rutinaController,
            AsignacionRutinaController asignacionController)
        {
            this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
            this.buscarUsuario = buscarUsuario ?? throw new ArgumentNullException(nameof(buscarUsuario));
            this.rutinaController = rutinaController ?? throw new ArgumentNullException(nameof(rutinaController));
            this.asignacionController = asignacionController ?? throw new ArgumentNullException(nameof(asignacionController));
            registros = repositorio.CargarRegistros();
            if (registros.Select(r => r.Id).Distinct().Count() != registros.Count)
                throw new InvalidOperationException("El archivo de cargas de entrenamiento contiene identificadores repetidos.");
            siguienteId = registros.Count > 0 ? registros.Max(r => r.Id) + 1 : 1;
        }

        /// <summary>
        /// Indica si los registros se recuperaron desde la copia de respaldo.
        /// En ese caso el repositorio no permite guardar cambios, aunque los registros pueden consultarse.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo => repositorio.DatosRecuperadosDelRespaldo;

        /// <summary>
        /// Registra un grupo de series realizadas por un usuario en un ejercicio de una de sus asignaciones.
        /// El nombre del ejercicio y la rutina se obtienen del sistema y la fecha de registro es la fecha y hora actuales.
        /// Si el guardado falla, el registro no queda en memoria y su identificador no se consume.
        /// </summary>
        /// <remarks>
        /// El ejercicio debe existir en la versión actual de la rutina; como las rutinas no conservan versiones, esto
        /// no demuestra que existiera en la fecha del entrenamiento. No se exige que coincidan el día de la semana ni
        /// los valores prescritos. No se admiten nuevos registros de rutinas eliminadas, ni siquiera de entrenamientos
        /// realizados antes de su eliminación.
        /// </remarks>
        /// <param name="idUsuario">Identificador del usuario que entrenó.</param>
        /// <param name="datos">Asignación, ejercicio y valores realizados.</param>
        /// <returns>El registro creado.</returns>
        /// <exception cref="ArgumentNullException">Se produce cuando los datos son null.</exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el usuario no es válido o no existe; la asignación no existe o pertenece a otro usuario;
        /// la rutina no existe o fue eliminada; el ejercicio no pertenece a la rutina; algún valor no cumple las reglas
        /// de <see cref="RegistroPesoEntrenamiento"/>; o la fecha del entrenamiento es futura, anterior al nacimiento
        /// del usuario o ajena al período de la asignación.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando las rutinas, las asignaciones o los propios registros se recuperaron desde el respaldo.
        /// </exception>
        public RegistroPesoEntrenamiento RegistrarPesoEntrenamiento(int? idUsuario, DatosPesoEntrenamiento datos)
        {
            // Una sola referencia temporal para todas las validaciones y el registro.
            DateTime ahora = DateTime.Now;
            if (idUsuario == null)
                throw new ArgumentException("Debe seleccionar un usuario.");
            ValidarIdentificador(idUsuario.Value, MensajeUsuarioInvalido);
            Usuario usuario = buscarUsuario(idUsuario.Value)
                ?? throw new ArgumentException("El usuario seleccionado no existe.");
            ArgumentNullException.ThrowIfNull(datos);
            // Los datos de referencia deben ser confiables para crear registros nuevos.
            if (rutinaController.DatosRecuperadosDelRespaldo)
                throw new InvalidOperationException("Las rutinas " + MensajeDatosNoConfiables);
            if (asignacionController.DatosRecuperadosDelRespaldo)
                throw new InvalidOperationException("Las asignaciones de rutinas " + MensajeDatosNoConfiables);
            if (datos.FechaEntrenamiento > ahora)
                throw new ArgumentException("La fecha del entrenamiento no puede ser futura.");
            ValidarIdentificador(datos.IdAsignacionRutina, "La asignación seleccionada no es válida.");
            // Una asignación de otro usuario se trata como inexistente, sin revelar a quién pertenece.
            AsignacionRutina? asignacion = asignacionController.ObtenerAsignacionPorId(datos.IdAsignacionRutina);
            if (asignacion == null || asignacion.IdUsuario != idUsuario.Value)
                throw new ArgumentException("La asignación seleccionada no existe.");
            Rutina rutina = rutinaController.ObtenerRutinaPorId(asignacion.IdRutina)
                ?? throw new ArgumentException("La rutina de la asignación no está disponible.");
            if (rutina.Estado == EstadoRutina.Eliminada)
                throw new ArgumentException("La rutina de la asignación fue eliminada y no admite nuevos registros.");
            ValidarIdentificador(datos.IdEjercicioRutina, MensajeEjercicioInvalido);
            EjercicioRutina ejercicio = rutina.Ejercicios.FirstOrDefault(e => e.Id == datos.IdEjercicioRutina)
                ?? throw new ArgumentException("El ejercicio seleccionado no pertenece a la rutina asignada.");
            // El modelo valida los valores y la fecha vacía antes de las reglas que dependen de otras fechas.
            RegistroPesoEntrenamiento nuevo = new RegistroPesoEntrenamiento(siguienteId, idUsuario.Value, asignacion.Id,
                rutina.Id, ejercicio.Id, ejercicio.Nombre, datos.FechaEntrenamiento, ahora, datos.PesoKg, datos.Series,
                datos.Repeticiones);
            if (nuevo.FechaEntrenamiento.Date < usuario.FechaNacimiento.Date)
                throw new ArgumentException("La fecha del entrenamiento no puede ser anterior a la fecha de nacimiento del usuario.");
            // La asignación está activa en una fecha si esta se encuentra dentro de su período inclusivo.
            if (asignacion.CalcularEstado(nuevo.FechaEntrenamiento) != EstadoAsignacion.Activa)
                throw new ArgumentException(
                    "La fecha del entrenamiento debe estar dentro del período de la asignación " +
                    $"({Formatear(asignacion.FechaInicio)} al {Formatear(asignacion.FechaFin)}).");
            // Se guarda primero una copia; la memoria y el identificador solo cambian si el guardado tuvo éxito.
            repositorio.GuardarRegistros(new List<RegistroPesoEntrenamiento>(registros) { nuevo });
            registros.Add(nuevo);
            siguienteId++;
            return nuevo;
        }

        /// <summary>
        /// Obtiene el historial de pesos, de la fecha de entrenamiento más reciente a la más antigua y, a igual fecha y
        /// hora, por identificador descendente. Incluye los registros cuyos usuarios, asignaciones, rutinas o ejercicios
        /// ya no existen o fueron eliminados. No modifica datos ni escribe archivos.
        /// </summary>
        /// <param name="idUsuario">Usuario cuyos registros se consultan, o null para todos (personal autorizado).</param>
        /// <param name="idRutina">Rutina por la que se filtra, o null para no filtrar.</param>
        /// <param name="idEjercicioRutina">
        /// Ejercicio por el que se filtra, o null para no filtrar. Requiere <paramref name="idRutina"/>, porque el
        /// identificador del ejercicio solo es único dentro de su rutina.
        /// </param>
        /// <param name="desde">Primer día incluido, según la fecha del entrenamiento; se ignora la hora. Null para no limitar.</param>
        /// <param name="hasta">Último día incluido, según la fecha del entrenamiento; se ignora la hora. Null para no limitar.</param>
        /// <returns>Nueva lista con los registros encontrados, o una lista vacía si no hay ninguno.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún identificador es menor o igual a cero, se indica el ejercicio sin la rutina
        /// o la fecha inicial es posterior a la final.
        /// </exception>
        public List<RegistroPesoEntrenamiento> ObtenerRegistros(
            int? idUsuario = null, int? idRutina = null, int? idEjercicioRutina = null,
            DateTime? desde = null, DateTime? hasta = null)
        {
            if (idUsuario != null)
                ValidarIdentificador(idUsuario.Value, MensajeUsuarioInvalido);
            if (idRutina != null)
                ValidarIdentificador(idRutina.Value, "La rutina seleccionada no es válida.");
            if (idEjercicioRutina != null && idRutina == null)
                throw new ArgumentException("Debe seleccionar la rutina del ejercicio.");
            if (idEjercicioRutina != null)
                ValidarIdentificador(idEjercicioRutina.Value, MensajeEjercicioInvalido);
            if (desde?.Date > hasta?.Date)
                throw new ArgumentException("La fecha inicial no puede ser posterior a la fecha final.");
            // Se comparan días completos con Date, sin sumar días, para no desbordar con DateTime.MaxValue.
            return registros
                .Where(r => (idUsuario == null || r.IdUsuario == idUsuario) &&
                            (idRutina == null || r.IdRutina == idRutina) &&
                            (idEjercicioRutina == null || r.IdEjercicioRutina == idEjercicioRutina) &&
                            (desde == null || r.FechaEntrenamiento.Date >= desde.Value.Date) &&
                            (hasta == null || r.FechaEntrenamiento.Date <= hasta.Value.Date))
                .OrderByDescending(r => r.FechaEntrenamiento).ThenByDescending(r => r.Id).ToList();
        }

        /// <summary>
        /// Obtiene un registro de un usuario. Un registro de otro usuario se trata como inexistente, sin revelar sus
        /// datos. No modifica datos ni escribe archivos.
        /// </summary>
        /// <param name="idUsuario">Usuario propietario del registro, mayor que cero.</param>
        /// <param name="idRegistro">Identificador del registro, mayor que cero.</param>
        /// <returns>El registro correspondiente.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún identificador no es válido, o el registro no existe o pertenece a otro usuario.
        /// </exception>
        public RegistroPesoEntrenamiento ObtenerRegistro(int idUsuario, int idRegistro)
        {
            ValidarIdentificador(idUsuario, MensajeUsuarioInvalido);
            ValidarIdentificador(idRegistro, "El registro seleccionado no es válido.");
            return registros.FirstOrDefault(r => r.Id == idRegistro && r.IdUsuario == idUsuario)
                ?? throw new ArgumentException("El registro seleccionado no existe.");
        }

        /// <summary>
        /// Obtiene el registro más reciente de un ejercicio de un usuario, con el mismo orden del historial.
        /// No modifica datos ni escribe archivos.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <param name="idRutina">Identificador de la rutina, mayor que cero.</param>
        /// <param name="idEjercicioRutina">Identificador del ejercicio dentro de la rutina, mayor que cero.</param>
        /// <returns>El registro más reciente, o null si no hay registros del ejercicio.</returns>
        /// <exception cref="ArgumentException">Se produce cuando algún identificador es menor o igual a cero.</exception>
        public RegistroPesoEntrenamiento? ObtenerUltimoRegistro(int idUsuario, int idRutina, int idEjercicioRutina) =>
            ObtenerRegistros(idUsuario, idRutina, idEjercicioRutina).FirstOrDefault();

        /// <summary>
        /// Obtiene la evolución de un ejercicio de un usuario en orden cronológico ascendente y, a igual fecha y hora,
        /// por identificador ascendente, para mostrarla en una tabla o gráfica. Devuelve todos los registros, sin
        /// agruparlos por día ni eliminar los idénticos, y no calcula máximos, volumen, récords ni tendencias. Un aumento
        /// de carga no indica por sí solo un aumento de fuerza, porque también influyen las series y repeticiones.
        /// No modifica datos ni escribe archivos.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <param name="idRutina">Identificador de la rutina, mayor que cero.</param>
        /// <param name="idEjercicioRutina">Identificador del ejercicio dentro de la rutina, mayor que cero.</param>
        /// <param name="desde">Primer día incluido; se ignora la hora. Null para no limitar.</param>
        /// <param name="hasta">Último día incluido; se ignora la hora. Null para no limitar.</param>
        /// <returns>Nueva lista con los registros en orden ascendente, o una lista vacía si no hay ninguno.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún identificador es menor o igual a cero o la fecha inicial es posterior a la final.
        /// </exception>
        public List<RegistroPesoEntrenamiento> ObtenerEvolucion(
            int idUsuario, int idRutina, int idEjercicioRutina, DateTime? desde = null, DateTime? hasta = null)
        {
            List<RegistroPesoEntrenamiento> evolucion = ObtenerRegistros(idUsuario, idRutina, idEjercicioRutina, desde, hasta);
            // Invertir el orden descendente por fecha e identificador produce el orden ascendente por ambos criterios.
            evolucion.Reverse();
            return evolucion;
        }

        /// <summary>
        /// Indica si existe algún registro, sin aplicar otros filtros, para elegir entre
        /// <see cref="MensajeSinRegistros"/> y <see cref="MensajeSinCoincidencias"/>.
        /// </summary>
        /// <param name="idUsuario">Usuario cuyos registros se consideran, o null para todos.</param>
        /// <returns>true si hay al menos un registro; false en caso contrario.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el usuario es menor o igual a cero.</exception>
        public bool HayRegistros(int? idUsuario = null)
        {
            if (idUsuario != null)
                ValidarIdentificador(idUsuario.Value, MensajeUsuarioInvalido);
            return registros.Any(r => idUsuario == null || r.IdUsuario == idUsuario);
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

        // Cultura invariante para que el separador sea siempre "/" sin importar la configuración del equipo.
        private static string Formatear(DateTime fecha) => fecha.ToString(FormatoFecha, CultureInfo.InvariantCulture);
    }
}
