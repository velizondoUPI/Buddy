using System;
using System.Collections.Generic;
using System.Linq;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Gestiona la asignación y la consulta de las insignias por logros: evalúa las metas
    /// de un usuario con las condiciones de <see cref="CatalogoInsignias"/>, otorga las insignias
    /// que aún no tiene sin duplicarlas y las guarda mediante <see cref="InsigniaUsuarioRepository"/>.
    /// </summary>
    /// <remarks>
    /// La evaluación no es automática: durante la migración a Blazor deberá invocarse
    /// <see cref="EvaluarInsignias"/> después de actualizar una meta, y establecer un reintento
    /// (por ejemplo, al iniciar sesión) si falla la persistencia. Como la evaluación es retroactiva
    /// y no duplica insignias, repetirla es seguro; hasta esa integración, la asignación automática
    /// completa queda pendiente.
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
        /// Evalúa las metas de un usuario y le otorga las insignias del catálogo que aún no tiene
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
        public List<InsigniaObtenida> EvaluarInsignias(int idUsuario)
        {
            ValidarUsuario(idUsuario);
            // Con metas incompletas no se otorgan insignias permanentes; la evaluación retroactiva
            // las otorgará cuando se restaure el archivo principal.
            if (metaController.DatosRecuperadosDelRespaldo)
                throw new InvalidOperationException(
                    "Las metas se recuperaron desde una copia de respaldo; " +
                    "las insignias se evaluarán cuando se restaure el archivo principal.");
            List<MetaPersonal> metasUsuario = metaController.ObtenerMetasPorUsuario(idUsuario);
            List<InsigniaUsuario> nuevas = new List<InsigniaUsuario>();
            int id = siguienteId;
            foreach (Insignia insignia in CatalogoInsignias.Todas.Where(i => !TieneInsignia(idUsuario, i.Id)))
            {
                MetaPersonal? evidencia = insignia.BuscarEvidencia(metasUsuario);
                if (evidencia != null)
                    nuevas.Add(new InsigniaUsuario(
                        id++, idUsuario, insignia.Id, evidencia.Id, evidencia.FechaCumplimiento!.Value));
            }
            if (nuevas.Count == 0)
                return new List<InsigniaObtenida>();
            // Guarda primero una copia; la memoria y el siguiente identificador solo cambian si el guardado tuvo éxito.
            repositorio.GuardarInsignias(insignias.Concat(nuevas).ToList());
            insignias.AddRange(nuevas);
            siguienteId = id;
            return nuevas.Select(Proyectar).ToList();
        }

        /// <summary>
        /// Obtiene las insignias de un usuario, ordenadas por fecha de obtención y luego por
        /// identificador de insignia. No evalúa ni otorga insignias.
        /// </summary>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <returns>Nueva lista con las insignias obtenidas, o una lista vacía si no tiene ninguna.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el identificador es menor o igual a cero.</exception>
        public List<InsigniaObtenida> ObtenerInsigniasUsuario(int idUsuario)
        {
            ValidarUsuario(idUsuario);
            return insignias
                .Where(i => i.IdUsuario == idUsuario)
                .OrderBy(i => i.FechaObtencion)
                .ThenBy(i => i.IdInsignia)
                .Select(Proyectar)
                .ToList();
        }

        /// <summary>
        /// Obtiene el catálogo de insignias por logros.
        /// </summary>
        /// <returns>Colección de solo lectura con todas las insignias del catálogo.</returns>
        public IReadOnlyList<Insignia> ObtenerCatalogo() => CatalogoInsignias.Todas;

        private static void ValidarUsuario(int idUsuario)
        {
            if (idUsuario <= 0)
                throw new ArgumentException("El usuario seleccionado no es válido.");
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
