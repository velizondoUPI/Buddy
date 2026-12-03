using System;
using System.Collections.Generic;
using System.Linq;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Gestiona la asignación y la consulta de las insignias por logros y por incumplimiento:
    /// evalúa las metas de un usuario con las condiciones de <see cref="CatalogoInsignias"/>, otorga
    /// las insignias que aún no tiene sin duplicarlas y las guarda mediante <see cref="InsigniaUsuarioRepository"/>.
    /// </summary>
    /// <remarks>
    /// La evaluación no es automática y queda pendiente de la migración a Blazor: deberá invocarse
    /// <see cref="EvaluarInsignias"/> después de actualizar una meta, y <see cref="EvaluarInsigniasIncumplimiento"/>
    /// al iniciar sesión o mediante una tarea diaria, porque una meta vence sin que el usuario interactúe con ella.
    /// Si falla la persistencia, basta con reintentar: la evaluación es retroactiva, no duplica insignias
    /// y la fecha de obtención representa el momento en que se cumplió la condición, no el momento
    /// en que se guardó la asignación.
    /// Limitaciones conocidas: las metas triviales también otorgan insignias, porque no se valida
    /// que una meta sea razonable; las insignias y los identificadores se calculan con los datos
    /// en memoria de cada sesión, por lo que la concurrencia debe revisarse durante la migración
    /// a Blazor; y un JSON con duplicados impide cargar las insignias aunque exista un respaldo
    /// válido, porque <see cref="RepositorioJson{T}"/> solo recurre al respaldo cuando el archivo
    /// principal no puede leerse.
    /// </remarks>
    public class InsigniaController
    {
        /// <summary>
        /// Mensaje que puede mostrarse cuando un usuario aún no tiene insignias.
        /// </summary>
        public const string MensajeSinInsignias = "Aún no has obtenido insignias.";

        private readonly List<InsigniaUsuario> insignias;
        private readonly InsigniaUsuarioRepository repositorio;
        // Solo se utiliza para consultar metas; nunca las modifica.
        private readonly MetaController metaController;
        private int siguienteId;

        /// <summary>
        /// Inicializa el controlador de insignias con el repositorio predeterminado.
        /// </summary>
        /// <param name="metaController">Controlador utilizado para consultar las metas de los usuarios.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando el controlador de metas es null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar las insignias o el archivo contiene duplicados.
        /// </exception>
        public InsigniaController(MetaController metaController)
            : this(new InsigniaUsuarioRepository(), metaController)
        {
        }

        /// <summary>
        /// Inicializa el controlador de insignias con las dependencias indicadas, carga las insignias
        /// obtenidas, comprueba que no haya duplicados y determina el siguiente identificador.
        /// </summary>
        /// <param name="repositorio">Repositorio utilizado para cargar y guardar las insignias.</param>
        /// <param name="metaController">Controlador utilizado para consultar las metas de los usuarios.</param>
        /// <exception cref="ArgumentNullException">
        /// Se produce cuando el repositorio o el controlador de metas es null.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar las insignias o el archivo contiene
        /// identificadores de asignación o insignias repetidas para un mismo usuario.
        /// </exception>
        public InsigniaController(InsigniaUsuarioRepository repositorio, MetaController metaController)
        {
            this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
            this.metaController = metaController ?? throw new ArgumentNullException(nameof(metaController));
            insignias = repositorio.CargarInsignias();
            ValidarSinDuplicados(insignias);
            siguienteId = insignias.Count > 0 ? insignias.Max(i => i.Id) + 1 : 1;
        }

        /// <summary>
        /// Indica si las insignias se recuperaron desde la copia de respaldo.
        /// En ese caso el repositorio no permite guardar nuevas asignaciones.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo => repositorio.DatosRecuperadosDelRespaldo;

        /// <summary>
        /// Evalúa exclusivamente las insignias por logros: otorga al usuario las que aún no tiene
        /// y cuya condición cumple, incluidas las de metas cumplidas antes de existir las insignias.
        /// Las insignias nuevas se guardan todas juntas: si el guardado falla, ninguna queda en memoria
        /// y sus identificadores no se consumen. Si no hay insignias nuevas, no se escribe ningún archivo.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <returns>Nueva lista con las insignias otorgadas en esta evaluación, o una lista vacía.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el identificador es menor o igual a cero.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando las metas o las insignias se recuperaron desde el respaldo
        /// y hay insignias nuevas que guardar.
        /// </exception>
        public List<InsigniaObtenida> EvaluarInsignias(int idUsuario) => Evaluar(idUsuario, TipoInsignia.Logro);

        /// <summary>
        /// Evalúa exclusivamente las insignias por incumplimiento: otorga al usuario las que aún no tiene
        /// según sus metas vencidas sin cumplir, incluidas las que vencieron antes de existir las insignias.
        /// Una meta que vence hoy aún no cuenta. Se aplican las mismas reglas de guardado y respaldo que
        /// en <see cref="EvaluarInsignias"/>.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <returns>Nueva lista con las insignias otorgadas en esta evaluación, o una lista vacía.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el identificador es menor o igual a cero.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando las metas o las insignias se recuperaron desde el respaldo
        /// y hay insignias nuevas que guardar.
        /// </exception>
        public List<InsigniaObtenida> EvaluarInsigniasIncumplimiento(int idUsuario) =>
            Evaluar(idUsuario, TipoInsignia.Incumplimiento);

        /// <summary>
        /// Obtiene las insignias de un usuario, ordenadas por fecha de obtención y luego por
        /// identificador de insignia. No evalúa, no otorga insignias y no escribe archivos.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <param name="tipo">Tipo por el que se filtra, o null para obtener todas.</param>
        /// <returns>Nueva lista con las insignias obtenidas, o una lista vacía si no tiene ninguna.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el identificador es menor o igual a cero o el tipo no es válido.
        /// </exception>
        public List<InsigniaObtenida> ObtenerInsigniasUsuario(int idUsuario, TipoInsignia? tipo = null)
        {
            ValidarUsuario(idUsuario);
            ValidarTipo(tipo);
            return insignias
                .Where(i => i.IdUsuario == idUsuario)
                .OrderBy(i => i.FechaObtencion)
                .ThenBy(i => i.IdInsignia)
                .Select(Proyectar)
                .Where(i => tipo == null || i.Insignia.Tipo == tipo)
                .ToList();
        }

        /// <summary>
        /// Obtiene el catálogo de insignias, completo o filtrado por tipo.
        /// </summary>
        /// <param name="tipo">Tipo por el que se filtra, o null para obtener todas.</param>
        /// <returns>Colección de solo lectura con las insignias del catálogo.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el tipo no es válido.</exception>
        public IReadOnlyList<Insignia> ObtenerCatalogo(TipoInsignia? tipo = null)
        {
            ValidarTipo(tipo);
            return tipo == null ? CatalogoInsignias.Todas : CatalogoInsignias.ObtenerPorTipo(tipo.Value);
        }

        // Evaluación compartida por ambos tipos: solo considera las insignias del tipo indicado
        // y usa una única referencia temporal para el estado de las metas y la fecha de obtención.
        private List<InsigniaObtenida> Evaluar(int idUsuario, TipoInsignia tipo)
        {
            DateTime ahora = DateTime.Now;
            ValidarUsuario(idUsuario);
            // Con metas incompletas no se otorgan insignias permanentes: el respaldo es una versión anterior
            // en la que una meta cumplida podría aparecer vencida. La evaluación retroactiva las otorgará
            // cuando se restaure el archivo principal.
            if (metaController.DatosRecuperadosDelRespaldo)
                throw new InvalidOperationException(
                    "Las metas se recuperaron desde una copia de respaldo; " +
                    "las insignias se evaluarán cuando se restaure el archivo principal.");
            List<MetaPersonal> metasUsuario = metaController.ObtenerMetasPorUsuario(idUsuario);
            List<InsigniaUsuario> nuevas = new List<InsigniaUsuario>();
            int id = siguienteId;
            foreach (Insignia insignia in CatalogoInsignias.ObtenerPorTipo(tipo).Where(i => !TieneInsignia(idUsuario, i.Id)))
            {
                MetaPersonal? evidencia = insignia.BuscarEvidencia(metasUsuario, ahora);
                if (evidencia != null)
                    nuevas.Add(new InsigniaUsuario(
                        id++, idUsuario, insignia.Id, evidencia.Id, insignia.ObtenerFechaObtencion(evidencia, ahora)));
            }
            if (nuevas.Count == 0)
                return new List<InsigniaObtenida>();
            // Guarda primero una copia; la memoria y el siguiente identificador solo cambian si el guardado tuvo éxito.
            repositorio.GuardarInsignias(insignias.Concat(nuevas).ToList());
            insignias.AddRange(nuevas);
            siguienteId = id;
            return nuevas.Select(Proyectar).ToList();
        }

        private static void ValidarUsuario(int idUsuario)
        {
            if (idUsuario <= 0)
                throw new ArgumentException("El usuario seleccionado no es válido.");
        }

        private static void ValidarTipo(TipoInsignia? tipo)
        {
            if (tipo != null && !Enum.IsDefined(tipo.Value))
                throw new ArgumentException("El tipo seleccionado no es válido.");
        }

        private static void ValidarSinDuplicados(List<InsigniaUsuario> cargadas)
        {
            if (cargadas.Select(i => i.Id).Distinct().Count() != cargadas.Count)
                throw new InvalidOperationException(
                    "El archivo de insignias contiene identificadores de asignación repetidos.");
            if (cargadas.Select(i => (i.IdUsuario, i.IdInsignia)).Distinct().Count() != cargadas.Count)
                throw new InvalidOperationException(
                    "El archivo de insignias contiene una misma insignia repetida para un usuario.");
        }

        // El par usuario e insignia identifica una asignación: otro usuario puede tener la misma insignia.
        private bool TieneInsignia(int idUsuario, int idInsignia) =>
            insignias.Any(i => i.IdUsuario == idUsuario && i.IdInsignia == idInsignia);

        // El modelo garantiza que la insignia existe en el catálogo.
        private static InsigniaObtenida Proyectar(InsigniaUsuario asignacion) =>
            new InsigniaObtenida(
                CatalogoInsignias.ObtenerPorId(asignacion.IdInsignia)!,
                asignacion.IdUsuario,
                asignacion.IdMetaOrigen,
                asignacion.FechaObtencion);
    }
}
