using System;
using System.Collections.Generic;
using System.Linq;

namespace Buddy.Models
{
    /// <summary>
    /// Representa la definición de una insignia del catálogo: su información, su tipo
    /// y la condición que debe cumplir un usuario para obtenerla.
    /// Es inmutable y no se almacena en JSON; las insignias obtenidas por cada usuario
    /// se registran mediante <see cref="InsigniaUsuario"/>.
    /// </summary>
    public class Insignia
    {
        /// <summary>
        /// Longitud máxima permitida para el nombre de la insignia.
        /// </summary>
        public const int LongitudMaximaNombre = 50;

        /// <summary>
        /// Longitud máxima permitida para la descripción y el mensaje de reconocimiento.
        /// </summary>
        public const int LongitudMaximaTexto = 200;

        /// <summary>
        /// Obtiene el identificador fijo de la insignia.
        /// </summary>
        public int Id { get; }

        /// <summary>
        /// Obtiene el nombre de la insignia.
        /// </summary>
        public string Nombre { get; }

        /// <summary>
        /// Obtiene la descripción de la condición para obtener la insignia.
        /// </summary>
        public string Descripcion { get; }

        /// <summary>
        /// Obtiene el texto que se muestra al usuario cuando obtiene la insignia.
        /// </summary>
        public string MensajeReconocimiento { get; }

        /// <summary>
        /// Obtiene el tipo de la insignia, que corresponde a su condición.
        /// </summary>
        public TipoInsignia Tipo { get; }

        /// <summary>
        /// Obtiene la condición que permite obtener la insignia.
        /// </summary>
        public CondicionInsignia Condicion { get; }

        /// <summary>
        /// Obtiene la cantidad requerida por la condición. Solo las insignias
        /// por cantidad de metas, cumplidas o vencidas, admiten un valor mayor que 1.
        /// </summary>
        public int Umbral { get; }

        /// <summary>
        /// Inicializa una insignia y valida que sus datos sean coherentes.
        /// </summary>
        /// <param name="id">Identificador fijo de la insignia, mayor que cero.</param>
        /// <param name="nombre">Nombre obligatorio de hasta <see cref="LongitudMaximaNombre"/> caracteres.</param>
        /// <param name="descripcion">Descripción obligatoria de hasta <see cref="LongitudMaximaTexto"/> caracteres.</param>
        /// <param name="mensajeReconocimiento">
        /// Mensaje obligatorio de hasta <see cref="LongitudMaximaTexto"/> caracteres.
        /// </param>
        /// <param name="tipo">Tipo de la insignia; debe corresponder a la condición.</param>
        /// <param name="condicion">Condición que permite obtener la insignia.</param>
        /// <param name="umbral">
        /// Cantidad requerida, al menos 1. Debe ser 1 cuando la condición no es
        /// <see cref="CondicionInsignia.MetasCumplidas"/> ni <see cref="CondicionInsignia.MetasVencidas"/>.
        /// </param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Se produce cuando el identificador es menor o igual a cero.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando un texto está vacío o es demasiado largo, el tipo o la condición
        /// no son válidos o no corresponden entre sí, o el umbral no es coherente con la condición.
        /// </exception>
        public Insignia(
            int id,
            string nombre,
            string descripcion,
            string mensajeReconocimiento,
            TipoInsignia tipo,
            CondicionInsignia condicion,
            int umbral)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));
            Nombre = ValidarTexto(nombre, LongitudMaximaNombre, "El nombre de la insignia", "obligatorio");
            Descripcion = ValidarTexto(descripcion, LongitudMaximaTexto, "La descripción de la insignia", "obligatoria");
            MensajeReconocimiento = ValidarTexto(
                mensajeReconocimiento, LongitudMaximaTexto, "El mensaje de reconocimiento", "obligatorio");
            if (!Enum.IsDefined(condicion))
                throw new ArgumentException("La condición de la insignia no es válida.");
            if (!Enum.IsDefined(tipo))
                throw new ArgumentException("El tipo de la insignia no es válido.");
            if (tipo != ObtenerTipo(condicion))
                throw new ArgumentException("El tipo de la insignia no corresponde a su condición.");
            if (umbral < 1)
                throw new ArgumentException("El umbral de la insignia debe ser al menos 1.");
            if (!EsPorCantidad(condicion) && umbral != 1)
                throw new ArgumentException("Solo las insignias por cantidad de metas admiten un umbral mayor que 1.");
            Id = id;
            Tipo = tipo;
            Condicion = condicion;
            Umbral = umbral;
        }

        /// <summary>
        /// Obtiene el tipo de insignia que corresponde a una condición.
        /// </summary>
        /// <param name="condicion">Condición de la insignia.</param>
        /// <returns>El tipo que corresponde a la condición.</returns>
        /// <exception cref="ArgumentException">Se produce cuando la condición no es válida.</exception>
        public static TipoInsignia ObtenerTipo(CondicionInsignia condicion) => condicion switch
        {
            CondicionInsignia.MetasCumplidas or
            CondicionInsignia.ObjetivoSuperado or
            CondicionInsignia.CumplidaAntesDeTiempo => TipoInsignia.Logro,
            CondicionInsignia.MetasVencidas => TipoInsignia.Incumplimiento,
            _ => throw new ArgumentException("La condición de la insignia no es válida.")
        };

        /// <summary>
        /// Busca la meta que permite obtener la insignia usando la fecha y hora actuales.
        /// Equivale a <see cref="BuscarEvidencia(IEnumerable{MetaPersonal}, DateTime)"/> con <see cref="DateTime.Now"/>.
        /// </summary>
        /// <param name="metasUsuario">Metas del usuario, en cualquier estado.</param>
        /// <returns>La meta que sirve de evidencia, o null si la condición no se cumple.</returns>
        /// <exception cref="ArgumentNullException">Se produce cuando la lista de metas es null.</exception>
        public MetaPersonal? BuscarEvidencia(IEnumerable<MetaPersonal> metasUsuario) =>
            BuscarEvidencia(metasUsuario, DateTime.Now);

        /// <summary>
        /// Busca la meta que permite obtener la insignia en una fecha de referencia.
        /// Las insignias por logro solo consideran las metas cumplidas, ordenadas por fecha de cumplimiento
        /// y luego por identificador; las de incumplimiento solo consideran las metas vencidas en la fecha
        /// de referencia, ordenadas por fecha límite y luego por identificador. Para una cantidad de metas
        /// se devuelve la meta número <see cref="Umbral"/>; para las demás condiciones, la primera meta que la cumple.
        /// </summary>
        /// <param name="metasUsuario">Metas del usuario, en cualquier estado.</param>
        /// <param name="referencia">Fecha utilizada para determinar qué metas están vencidas.</param>
        /// <returns>La meta que sirve de evidencia, o null si la condición no se cumple.</returns>
        /// <exception cref="ArgumentNullException">Se produce cuando la lista de metas es null.</exception>
        public MetaPersonal? BuscarEvidencia(IEnumerable<MetaPersonal> metasUsuario, DateTime referencia)
        {
            ArgumentNullException.ThrowIfNull(metasUsuario);
            List<MetaPersonal> candidatas = Tipo == TipoInsignia.Logro
                ? metasUsuario
                    .Where(m => m.FechaCumplimiento != null)
                    .OrderBy(m => m.FechaCumplimiento)
                    .ThenBy(m => m.Id)
                    .ToList()
                : metasUsuario
                    .Where(m => m.CalcularEstado(referencia) == EstadoMeta.Vencida)
                    .OrderBy(m => m.FechaLimite.Date)
                    .ThenBy(m => m.Id)
                    .ToList();
            return Condicion switch
            {
                CondicionInsignia.MetasCumplidas or CondicionInsignia.MetasVencidas =>
                    candidatas.Count >= Umbral ? candidatas[Umbral - 1] : null,
                CondicionInsignia.ObjetivoSuperado => candidatas.FirstOrDefault(SuperoObjetivo),
                CondicionInsignia.CumplidaAntesDeTiempo => candidatas.FirstOrDefault(SeCumplioAntesDeTiempo),
                _ => null
            };
        }

        /// <summary>
        /// Obtiene la fecha en que se cumplió la condición de la insignia con la meta indicada:
        /// la fecha de cumplimiento en las de logro, y el inicio del día siguiente a la fecha límite
        /// en las de incumplimiento. No es necesariamente el momento en que se guardó la asignación.
        /// </summary>
        /// <param name="evidencia">Meta que sirve de evidencia para la insignia.</param>
        /// <param name="referencia">Fecha utilizada para comprobar que una meta está vencida.</param>
        /// <returns>La fecha de obtención de la insignia.</returns>
        /// <exception cref="ArgumentNullException">Se produce cuando la meta es null.</exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando la meta no es compatible con el tipo de insignia: una insignia por logro
        /// requiere una meta cumplida y una de incumplimiento, una meta vencida en la fecha de referencia.
        /// </exception>
        public DateTime ObtenerFechaObtencion(MetaPersonal evidencia, DateTime referencia)
        {
            ArgumentNullException.ThrowIfNull(evidencia);
            if (Tipo == TipoInsignia.Logro)
                return evidencia.FechaCumplimiento
                    ?? throw new ArgumentException("La evidencia de una insignia por logro debe ser una meta cumplida.");
            if (evidencia.CalcularEstado(referencia) != EstadoMeta.Vencida)
                throw new ArgumentException("La evidencia de una insignia por incumplimiento debe ser una meta vencida.");
            return evidencia.FechaLimite.Date.AddDays(1);
        }

        // Condiciones que cuentan metas y, por eso, admiten un umbral mayor que 1.
        private static bool EsPorCantidad(CondicionInsignia condicion) =>
            condicion == CondicionInsignia.MetasCumplidas || condicion == CondicionInsignia.MetasVencidas;

        // Estrictamente más allá del objetivo: llegar exactamente no basta.
        private static bool SuperoObjetivo(MetaPersonal meta) =>
            meta.Sentido == SentidoMeta.Ascendente
                ? meta.ValorActual > meta.ValorObjetivo
                : meta.ValorActual < meta.ValorObjetivo;

        // Cuenta días completos usando solo las fechas, sin horas. Un plazo de cero días
        // (posible desde JSON) nunca cuenta: cumplir el día de la fecha límite no es antes de tiempo.
        private static bool SeCumplioAntesDeTiempo(MetaPersonal meta)
        {
            int diasPlazo = (meta.FechaLimite.Date - meta.FechaCreacion.Date).Days;
            int diasUsados = (meta.FechaCumplimiento!.Value.Date - meta.FechaCreacion.Date).Days;
            return diasPlazo > 0 && diasUsados * 2 <= diasPlazo;
        }

        private static string ValidarTexto(string texto, int longitudMaxima, string dato, string obligatorio)
        {
            if (string.IsNullOrWhiteSpace(texto))
                throw new ArgumentException($"{dato} es {obligatorio}.");
            string recortado = texto.Trim();
            if (recortado.Length > longitudMaxima)
                throw new ArgumentException($"{dato} no puede superar {longitudMaxima} caracteres.");
            return recortado;
        }
    }
}
