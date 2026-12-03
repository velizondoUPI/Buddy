using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Gestiona el registro de entradas y salidas de los usuarios a las instalaciones y la consulta
    /// del historial de visitas, que se guarda mediante <see cref="VisitaRepository"/>.
    /// Las reglas de los datos de cada visita se definen en <see cref="Visita"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Flujo previsto para Blazor: seleccionar un usuario de <see cref="UsuarioController.ObtenerUsuarios"/>;
    /// según <see cref="ObtenerVisitaEnCurso"/>, ofrecer <see cref="RegistrarEntrada"/> o
    /// <see cref="RegistrarSalida"/> con el identificador de la visita abierta; consultar el historial con
    /// <see cref="ObtenerVisitas"/> y, si no hay resultados, elegir entre <see cref="MensajeSinVisitas"/> y
    /// <see cref="MensajeSinCoincidencias"/> según <see cref="HayVisitasRegistradas"/>. Las visitas en curso
    /// se distinguen de las finalizadas mediante <see cref="Visita.EnCurso"/>.
    /// </para>
    /// <para>
    /// Registrar visitas, indicar manualmente la hora de salida y consultar el historial de otros usuarios
    /// deberán restringirse al personal autorizado; un usuario común solo debería ver su propio historial.
    /// No hay duración máxima: una visita olvidada sigue en curso hasta que se registre su salida.
    /// Las visitas se cargan una vez al crear el controlador y el siguiente identificador se calcula con los
    /// datos en memoria, por lo que la concurrencia entre sesiones queda pendiente. Las fechas se comparan sin
    /// conversiones de zona horaria y no hay paginación.
    /// </para>
    /// <para>
    /// Solo se verifica que el usuario exista al registrar su entrada; el estado de la cuenta y las
    /// mensualidades se validarán en sus PBI. <see cref="UsuarioController"/> no indica si sus datos provienen
    /// de un respaldo, por lo que la entrada se valida únicamente con los usuarios que este expone; es una
    /// limitación de la arquitectura actual que deberá revisarse con la administración de cuentas.
    /// </para>
    /// </remarks>
    public class VisitaController
    {
        /// <summary>
        /// Mensaje para un historial sin ninguna visita registrada.
        /// </summary>
        public const string MensajeSinVisitas = "No hay visitas registradas.";

        /// <summary>
        /// Mensaje para una búsqueda sin resultados cuando sí existen visitas registradas.
        /// </summary>
        public const string MensajeSinCoincidencias = "No hay visitas que coincidan con los filtros seleccionados.";

        private const string FormatoFechaHora = "dd/MM/yyyy HH:mm";

        private readonly List<Visita> visitas;
        private readonly VisitaRepository repositorio;
        // Solo se utiliza para consultar usuarios; nunca los modifica.
        private readonly Func<int, Usuario?> buscarUsuario;
        private int siguienteId;

        /// <summary>
        /// Inicializa el controlador de visitas con el repositorio predeterminado.
        /// </summary>
        /// <param name="usuarioController">Controlador utilizado para consultar los usuarios.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando el controlador de usuarios es null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar las visitas o los registros son inconsistentes.
        /// </exception>
        public VisitaController(UsuarioController usuarioController)
            : this(new VisitaRepository(), CrearBusquedaUsuarios(usuarioController))
        {
        }

        /// <summary>
        /// Inicializa el controlador de visitas con las dependencias indicadas, carga las visitas,
        /// comprueba su consistencia y determina el siguiente identificador.
        /// </summary>
        /// <remarks>
        /// Un registro con datos inválidos se rechaza al deserializarlo y el repositorio recurre al respaldo.
        /// En cambio, las inconsistencias entre registros válidos (identificadores repetidos o visitas
        /// superpuestas de un usuario) se detectan aquí y no provocan una recuperación automática desde el
        /// respaldo: el archivo debe revisarse. La comprobación se aplica también a las visitas del respaldo.
        /// </remarks>
        /// <param name="repositorio">Repositorio utilizado para cargar y guardar las visitas.</param>
        /// <param name="buscarUsuario">Función que devuelve el usuario con el identificador indicado, o null si no existe.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando el repositorio o la función de búsqueda es null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar las visitas o los registros son inconsistentes.
        /// </exception>
        public VisitaController(VisitaRepository repositorio, Func<int, Usuario?> buscarUsuario)
        {
            this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
            this.buscarUsuario = buscarUsuario ?? throw new ArgumentNullException(nameof(buscarUsuario));
            visitas = repositorio.CargarVisitas();
            ValidarConsistencia(visitas);
            siguienteId = visitas.Count > 0 ? visitas.Max(v => v.Id) + 1 : 1;
        }

        /// <summary>
        /// Indica si las visitas se recuperaron desde la copia de respaldo.
        /// En ese caso el repositorio no permite guardar cambios.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo => repositorio.DatosRecuperadosDelRespaldo;

        /// <summary>
        /// Registra la entrada de un usuario con la fecha y hora actuales. No se admiten entradas manuales.
        /// Si el guardado falla, la visita no queda en memoria y su identificador no se consume.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario que ingresa.</param>
        /// <returns>La visita registrada, en curso.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el usuario no es válido o no existe, ya tiene una visita en curso
        /// o la hora actual se superpone con una visita registrada del usuario.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando los datos se recuperaron desde el respaldo y el guardado está bloqueado.
        /// </exception>
        public Visita RegistrarEntrada(int? idUsuario)
        {
            // Una sola referencia temporal para todas las validaciones y el registro.
            DateTime ahora = DateTime.Now;
            if (idUsuario == null)
                throw new ArgumentException("Debe seleccionar un usuario.");
            ValidarIdentificador(idUsuario.Value, "El usuario seleccionado no es válido.");
            if (buscarUsuario(idUsuario.Value) == null)
                throw new ArgumentException("El usuario seleccionado no existe.");
            Visita? abierta = ObtenerVisitaEnCurso(idUsuario.Value);
            if (abierta != null)
                throw new ArgumentException(
                    $"El usuario ya tiene una visita en curso desde el {Formatear(abierta.FechaHoraEntrada)}.");
            // DateTime.Now no basta: el reloj puede retroceder o pueden existir visitas cargadas con fechas futuras.
            // Una visita que termina exactamente a esta hora no se superpone.
            Visita? superpuesta = visitas.FirstOrDefault(v => v.IdUsuario == idUsuario && v.FechaHoraSalida > ahora);
            if (superpuesta != null)
                throw new ArgumentException(
                    $"La entrada se superpone con una visita registrada del usuario que termina el " +
                    $"{Formatear(superpuesta.FechaHoraSalida!.Value)}. Verifique la fecha y hora del equipo.");
            Visita nueva = new Visita(siguienteId, idUsuario.Value, ahora, fechaHoraSalida: null);
            // Se guarda primero una copia; la memoria y el identificador solo cambian si el guardado tuvo éxito.
            repositorio.GuardarVisitas(new List<Visita>(visitas) { nueva });
            visitas.Add(nueva);
            siguienteId++;
            return nueva;
        }

        /// <summary>
        /// Registra la salida de una visita en curso. Conserva su identificador, usuario y entrada, y no
        /// exige que el usuario siga registrado. Si el guardado falla, la visita sigue en curso.
        /// </summary>
        /// <param name="idVisita">Identificador de la visita, mayor que cero.</param>
        /// <param name="fechaHoraSalida">
        /// Fecha y hora de salida, o null para usar la actual. Una fecha anterior permite cerrar una visita
        /// que quedó abierta por error; en Blazor deberá restringirse al personal autorizado.
        /// Debe ser posterior a la entrada, puede ser de otro día y no puede ser futura.
        /// </param>
        /// <returns>La visita finalizada y guardada.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando la visita no es válida, no existe o ya finalizó,
        /// o la salida es futura o no es posterior a la entrada.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando los datos se recuperaron desde el respaldo y el guardado está bloqueado.
        /// </exception>
        public Visita RegistrarSalida(int idVisita, DateTime? fechaHoraSalida = null)
        {
            DateTime ahora = DateTime.Now;
            Visita actual = ObtenerVisitaPorId(idVisita)
                ?? throw new ArgumentException("La visita seleccionada no existe.");
            if (!actual.EnCurso)
                throw new ArgumentException("La visita ya tiene registrada su salida.");
            DateTime salida = fechaHoraSalida ?? ahora;
            if (salida > ahora)
                throw new ArgumentException("La hora de salida no puede ser posterior a la hora actual.");
            // La visita estaba en curso, así que no hay visitas posteriores del usuario con las que superponerse.
            // El constructor exige que la salida sea posterior a la entrada.
            Visita finalizada = new Visita(actual.Id, actual.IdUsuario, actual.FechaHoraEntrada, salida);
            ReemplazarYGuardar(finalizada);
            return finalizada;
        }

        /// <summary>
        /// Obtiene el historial de visitas, de la entrada más reciente a la más antigua y, a igual entrada,
        /// por identificador descendente. Los filtros se combinan y ninguno exige que el usuario siga registrado.
        /// No modifica datos ni escribe archivos.
        /// </summary>
        /// <param name="idUsuario">Usuario cuyas visitas se consultan, o null para todos.</param>
        /// <param name="desde">Primer día incluido, según el día de entrada; se ignora la hora. Null para no limitar.</param>
        /// <param name="hasta">Último día incluido, según el día de entrada; se ignora la hora. Null para no limitar.</param>
        /// <param name="enCurso">true para las visitas en curso, false para las finalizadas, o null para ambas.</param>
        /// <returns>Nueva lista con las visitas encontradas, o una lista vacía si no hay ninguna.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el usuario es menor o igual a cero o la fecha inicial es posterior a la final.
        /// </exception>
        public List<Visita> ObtenerVisitas(int? idUsuario = null, DateTime? desde = null, DateTime? hasta = null,
            bool? enCurso = null)
        {
            if (idUsuario != null)
                ValidarIdentificador(idUsuario.Value, "El usuario seleccionado no es válido.");
            if (desde?.Date > hasta?.Date)
                throw new ArgumentException("La fecha inicial no puede ser posterior a la fecha final.");
            // Se comparan días completos con Date, sin sumar días, para no desbordar con DateTime.MaxValue.
            return visitas
                .Where(v => (idUsuario == null || v.IdUsuario == idUsuario) && (enCurso == null || v.EnCurso == enCurso) &&
                            (desde == null || v.Fecha >= desde.Value.Date) && (hasta == null || v.Fecha <= hasta.Value.Date))
                .OrderByDescending(v => v.FechaHoraEntrada).ThenByDescending(v => v.Id).ToList();
        }

        /// <summary>
        /// Busca una visita mediante su identificador.
        /// </summary>
        /// <param name="idVisita">Identificador de la visita, mayor que cero.</param>
        /// <returns>La visita encontrada, o null si no existe.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el identificador es menor o igual a cero.</exception>
        public Visita? ObtenerVisitaPorId(int idVisita)
        {
            ValidarIdentificador(idVisita, "La visita seleccionada no es válida.");
            return visitas.FirstOrDefault(v => v.Id == idVisita);
        }

        /// <summary>
        /// Obtiene la visita en curso de un usuario; sirve también para saber si tiene una visita abierta.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <returns>La visita en curso, o null si el usuario no tiene ninguna.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el identificador es menor o igual a cero.</exception>
        public Visita? ObtenerVisitaEnCurso(int idUsuario)
        {
            ValidarIdentificador(idUsuario, "El usuario seleccionado no es válido.");
            return visitas.FirstOrDefault(v => v.IdUsuario == idUsuario && v.EnCurso);
        }

        /// <summary>
        /// Indica si existe alguna visita, sin aplicar filtros de fecha ni de estado, para elegir entre
        /// <see cref="MensajeSinVisitas"/> y <see cref="MensajeSinCoincidencias"/>.
        /// </summary>
        /// <param name="idUsuario">Usuario cuyas visitas se consideran, o null para todos.</param>
        /// <returns>true si hay al menos una visita; false en caso contrario.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el usuario es menor o igual a cero.</exception>
        public bool HayVisitasRegistradas(int? idUsuario = null)
        {
            if (idUsuario != null)
                ValidarIdentificador(idUsuario.Value, "El usuario seleccionado no es válido.");
            return visitas.Any(v => idUsuario == null || v.IdUsuario == idUsuario);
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

        private static string Formatear(DateTime fecha) => fecha.ToString(FormatoFechaHora, CultureInfo.InvariantCulture);

        // Guarda primero una copia con el reemplazo; la memoria solo cambia si el guardado tuvo éxito.
        private void ReemplazarYGuardar(Visita reemplazo)
        {
            List<Visita> copia = visitas.Select(v => v.Id == reemplazo.Id ? reemplazo : v).ToList();
            repositorio.GuardarVisitas(copia);
            visitas[visitas.FindIndex(v => v.Id == reemplazo.Id)] = reemplazo;
        }

        // Una visita en curso es un intervalo sin fin. Ordenadas por entrada, cada visita debe terminar
        // a más tardar cuando empieza la siguiente del mismo usuario; si se cumple entre vecinas, se cumple para todas.
        private static void ValidarConsistencia(List<Visita> cargadas)
        {
            if (cargadas.Select(v => v.Id).Distinct().Count() != cargadas.Count)
                throw new InvalidOperationException("El archivo de visitas contiene identificadores repetidos.");
            foreach (IGrouping<int, Visita> delUsuario in cargadas.GroupBy(v => v.IdUsuario))
            {
                List<Visita> ordenadas = delUsuario.OrderBy(v => v.FechaHoraEntrada).ThenBy(v => v.Id).ToList();
                if (ordenadas.Zip(ordenadas.Skip(1)).Any(p => p.First.FechaHoraSalida == null ||
                                                              p.First.FechaHoraSalida > p.Second.FechaHoraEntrada))
                    throw new InvalidOperationException(
                        $"El archivo de visitas contiene visitas superpuestas del usuario {delUsuario.Key}.");
            }
        }
    }
}
