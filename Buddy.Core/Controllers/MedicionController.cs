using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Gestiona el registro y la consulta de las mediciones físicas de los usuarios, que se guardan mediante
    /// <see cref="MedicionRepository"/>. Las reglas de los valores de cada medición se definen en <see cref="MedicionFisica"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Flujo previsto para Blazor: seleccionar un usuario de <see cref="UsuarioController.ObtenerUsuarios"/>;
    /// mostrar el formulario con las unidades y los límites de <see cref="MedicionFisica"/>, enviando en null las
    /// medidas opcionales vacías; registrar mediante <see cref="NotificadorMediciones.RegistrarMedicion"/>; consultar
    /// el historial con <see cref="ObtenerMediciones"/> y, si no hay resultados, elegir entre
    /// <see cref="MensajeSinMediciones"/> y <see cref="MensajeSinCoincidencias"/> según <see cref="HayMediciones"/>.
    /// La interfaz debe conservar la fecha de la medición al reintentar una misma operación y deshabilitar el botón
    /// de registro mientras se procesa: el rechazo de duplicados solo detecta la misma fecha y hora exacta.
    /// </para>
    /// <para>
    /// Los datos corporales son sensibles: un usuario común solo debe consultar sus propias mediciones, y el registro
    /// y la consulta general o de otros usuarios deben restringirse al personal autorizado. Comprobar el propietario
    /// de una medición no sustituye la autenticación ni la autorización.
    /// </para>
    /// <para>
    /// Las mediciones no se modifican ni se eliminan; la corrección de errores queda pendiente de una funcionalidad
    /// posterior con trazabilidad. No se sincronizan con el peso, la altura ni el IMC del perfil del usuario, ni con
    /// sus metas personales. Las mediciones se cargan una vez al crear el controlador y el siguiente identificador se
    /// calcula con los datos en memoria, por lo que la concurrencia entre sesiones queda pendiente. Las fechas se
    /// comparan sin conversiones de zona horaria y no hay paginación. <see cref="UsuarioController"/> no indica si sus
    /// datos provienen de un respaldo, por lo que el registro se valida únicamente con los usuarios que este expone.
    /// </para>
    /// </remarks>
    public class MedicionController
    {
        /// <summary>
        /// Estatura mínima admitida al registrar, en centímetros. No se exige al cargar las mediciones guardadas,
        /// para que un dato antiguo no impida consultarlas.
        /// </summary>
        public const decimal EstaturaMinimaCm = 100m;

        /// <summary>
        /// Mensaje para un historial sin ninguna medición registrada.
        /// </summary>
        public const string MensajeSinMediciones = "No hay mediciones físicas registradas.";

        /// <summary>
        /// Mensaje para una búsqueda sin resultados cuando sí existen mediciones registradas.
        /// </summary>
        public const string MensajeSinCoincidencias = "No hay mediciones físicas que coincidan con los filtros seleccionados.";

        private const string MensajeUsuarioInvalido = "El usuario seleccionado no es válido.";
        private const string FormatoFechaHora = "dd/MM/yyyy HH:mm";

        private readonly List<MedicionFisica> mediciones;
        private readonly MedicionRepository repositorio;
        // Solo se utiliza para consultar usuarios; nunca los modifica.
        private readonly Func<int, Usuario?> buscarUsuario;
        private int siguienteId;

        /// <summary>
        /// Inicializa el controlador de mediciones con el repositorio predeterminado.
        /// </summary>
        /// <param name="usuarioController">Controlador utilizado para consultar los usuarios.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando el controlador de usuarios es null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar las mediciones o los registros son inconsistentes.
        /// </exception>
        public MedicionController(UsuarioController usuarioController)
            : this(new MedicionRepository(), CrearBusquedaUsuarios(usuarioController))
        {
        }

        /// <summary>
        /// Inicializa el controlador de mediciones con las dependencias indicadas, carga las mediciones,
        /// comprueba su consistencia y determina el siguiente identificador.
        /// </summary>
        /// <remarks>
        /// Un registro con datos inválidos se rechaza al deserializarlo y el repositorio recurre al respaldo.
        /// En cambio, las inconsistencias entre registros válidos (identificadores repetidos o dos mediciones de un
        /// usuario con la misma fecha y hora) se detectan aquí y no provocan una recuperación automática desde el
        /// respaldo: el archivo debe revisarse. La comprobación se aplica también a las mediciones del respaldo.
        /// </remarks>
        /// <param name="repositorio">Repositorio utilizado para cargar y guardar las mediciones.</param>
        /// <param name="buscarUsuario">Función que devuelve el usuario con el identificador indicado, o null si no existe.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando el repositorio o la función de búsqueda es null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar las mediciones o los registros son inconsistentes.
        /// </exception>
        public MedicionController(MedicionRepository repositorio, Func<int, Usuario?> buscarUsuario)
        {
            this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
            this.buscarUsuario = buscarUsuario ?? throw new ArgumentNullException(nameof(buscarUsuario));
            mediciones = repositorio.CargarMediciones();
            ValidarConsistencia(mediciones);
            siguienteId = mediciones.Count > 0 ? mediciones.Max(m => m.Id) + 1 : 1;
        }

        /// <summary>
        /// Indica si las mediciones se recuperaron desde la copia de respaldo.
        /// En ese caso el repositorio no permite guardar cambios.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo => repositorio.DatosRecuperadosDelRespaldo;

        /// <summary>
        /// Registra una medición física de un usuario. La fecha de registro es la fecha y hora actuales.
        /// Si el guardado falla, la medición no queda en memoria y su identificador no se consume.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario medido.</param>
        /// <param name="datos">Valores de la medición.</param>
        /// <returns>La medición registrada.</returns>
        /// <exception cref="ArgumentNullException">Se produce cuando los datos son null.</exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el usuario no es válido o no existe, algún valor no cumple las reglas de
        /// <see cref="MedicionFisica"/>, la estatura es menor que <see cref="EstaturaMinimaCm"/>, la fecha de la medición es futura o anterior al nacimiento del usuario,
        /// o el usuario ya tiene una medición con la misma fecha y hora.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando los datos se recuperaron desde el respaldo y el guardado está bloqueado.
        /// </exception>
        public MedicionFisica RegistrarMedicion(int? idUsuario, DatosMedicion datos)
        {
            // Una sola referencia temporal para todas las validaciones y el registro.
            DateTime ahora = DateTime.Now;
            if (idUsuario == null)
                throw new ArgumentException("Debe seleccionar un usuario.");
            ValidarIdentificador(idUsuario.Value, MensajeUsuarioInvalido);
            Usuario usuario = buscarUsuario(idUsuario.Value)
                ?? throw new ArgumentException("El usuario seleccionado no existe.");
            ArgumentNullException.ThrowIfNull(datos);
            if (datos.FechaMedicion > ahora)
                throw new ArgumentException("La fecha de la medición no puede ser futura.");
            // Detecta la estatura escrita en metros, por ejemplo 1,75 en lugar de 175.
            if (datos.EstaturaCm < EstaturaMinimaCm || datos.EstaturaCm > MedicionFisica.EstaturaMaximaCm)
                throw new ArgumentException("La estatura debe estar entre 100 y 300 centímetros. Por ejemplo: 175.");
            // El modelo valida todos los valores y la fecha vacía antes de las reglas que dependen del usuario.
            MedicionFisica nueva = new MedicionFisica(siguienteId, idUsuario.Value, datos.FechaMedicion, ahora,
                datos.PesoKg, datos.EstaturaCm, datos.CinturaCm, datos.PechoCm, datos.CaderaCm, datos.BrazoCm,
                datos.MusloCm, datos.PorcentajeGrasa);
            if (nueva.FechaMedicion.Date < usuario.FechaNacimiento.Date)
                throw new ArgumentException("La fecha de la medición no puede ser anterior a la fecha de nacimiento del usuario.");
            if (mediciones.Any(m => m.IdUsuario == nueva.IdUsuario && m.FechaMedicion == nueva.FechaMedicion))
                throw new ArgumentException(
                    $"Ya existe una medición del usuario registrada el {Formatear(nueva.FechaMedicion)}.");
            // Se guarda primero una copia; la memoria y el identificador solo cambian si el guardado tuvo éxito.
            repositorio.GuardarMediciones(new List<MedicionFisica>(mediciones) { nueva });
            mediciones.Add(nueva);
            siguienteId++;
            return nueva;
        }

        /// <summary>
        /// Obtiene el historial de mediciones, de la fecha de medición más reciente a la más antigua y, a igual
        /// fecha y hora, por identificador descendente. No exige que el usuario siga registrado.
        /// No modifica datos, no genera notificaciones y no escribe archivos.
        /// </summary>
        /// <param name="idUsuario">Usuario cuyas mediciones se consultan, o null para todos (personal autorizado).</param>
        /// <param name="desde">Primer día incluido, según la fecha de medición; se ignora la hora. Null para no limitar.</param>
        /// <param name="hasta">Último día incluido, según la fecha de medición; se ignora la hora. Null para no limitar.</param>
        /// <returns>Nueva lista con las mediciones encontradas, o una lista vacía si no hay ninguna.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el usuario es menor o igual a cero o la fecha inicial es posterior a la final.
        /// </exception>
        public List<MedicionFisica> ObtenerMediciones(int? idUsuario = null, DateTime? desde = null, DateTime? hasta = null)
        {
            if (idUsuario != null)
                ValidarIdentificador(idUsuario.Value, MensajeUsuarioInvalido);
            if (desde?.Date > hasta?.Date)
                throw new ArgumentException("La fecha inicial no puede ser posterior a la fecha final.");
            // Se comparan días completos con Date, sin sumar días, para no desbordar con DateTime.MaxValue.
            return mediciones
                .Where(m => (idUsuario == null || m.IdUsuario == idUsuario) &&
                            (desde == null || m.FechaMedicion.Date >= desde.Value.Date) &&
                            (hasta == null || m.FechaMedicion.Date <= hasta.Value.Date))
                .OrderByDescending(m => m.FechaMedicion).ThenByDescending(m => m.Id).ToList();
        }

        /// <summary>
        /// Obtiene una medición de un usuario. Una medición de otro usuario se trata como inexistente,
        /// sin revelar sus datos. No modifica datos ni escribe archivos.
        /// </summary>
        /// <param name="idUsuario">Usuario propietario de la medición, mayor que cero.</param>
        /// <param name="idMedicion">Identificador de la medición, mayor que cero.</param>
        /// <returns>La medición correspondiente.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún identificador no es válido, o la medición no existe o pertenece a otro usuario.
        /// </exception>
        public MedicionFisica ObtenerMedicion(int idUsuario, int idMedicion)
        {
            ValidarIdentificador(idUsuario, MensajeUsuarioInvalido);
            ValidarIdentificador(idMedicion, "La medición seleccionada no es válida.");
            return mediciones.FirstOrDefault(m => m.Id == idMedicion && m.IdUsuario == idUsuario)
                ?? throw new ArgumentException("La medición seleccionada no existe.");
        }

        /// <summary>
        /// Obtiene la medición más reciente de un usuario, con el mismo orden del historial.
        /// No modifica datos ni actualiza el perfil del usuario.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <returns>La medición más reciente, o null si el usuario no tiene mediciones.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el identificador es menor o igual a cero.</exception>
        public MedicionFisica? ObtenerUltimaMedicion(int idUsuario) => ObtenerMediciones(idUsuario).FirstOrDefault();

        /// <summary>
        /// Indica si existe alguna medición, sin aplicar filtros de fecha, para elegir entre
        /// <see cref="MensajeSinMediciones"/> y <see cref="MensajeSinCoincidencias"/>.
        /// </summary>
        /// <param name="idUsuario">Usuario cuyas mediciones se consideran, o null para todos.</param>
        /// <returns>true si hay al menos una medición; false en caso contrario.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el usuario es menor o igual a cero.</exception>
        public bool HayMediciones(int? idUsuario = null)
        {
            if (idUsuario != null)
                ValidarIdentificador(idUsuario.Value, MensajeUsuarioInvalido);
            return mediciones.Any(m => idUsuario == null || m.IdUsuario == idUsuario);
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

        // Aplica al cargar las mismas reglas de unicidad que el registro.
        private static void ValidarConsistencia(List<MedicionFisica> cargadas)
        {
            if (cargadas.Select(m => m.Id).Distinct().Count() != cargadas.Count)
                throw new InvalidOperationException("El archivo de mediciones físicas contiene identificadores repetidos.");
            IGrouping<(int IdUsuario, DateTime FechaMedicion), MedicionFisica>? repetida = cargadas
                .GroupBy(m => (m.IdUsuario, m.FechaMedicion)).FirstOrDefault(g => g.Count() > 1);
            if (repetida != null)
                throw new InvalidOperationException(
                    $"El archivo de mediciones físicas contiene mediciones repetidas del usuario {repetida.Key.IdUsuario}.");
        }
    }
}
