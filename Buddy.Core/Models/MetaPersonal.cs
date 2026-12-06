using System;
using System.Text.Json.Serialization;

namespace Buddy.Models
{
    /// <summary>
    /// Representa una meta personal de entrenamiento de un usuario, con su valor inicial,
    /// su valor objetivo y el valor alcanzado hasta el momento.
    /// Valida sus datos al crearse, también cuando se cargan desde el JSON,
    /// y calcula su sentido, su porcentaje de cumplimiento y su estado.
    /// </summary>
    /// <remarks>
    /// Solo se conservan el valor actual y la fecha de la última actualización,
    /// sin historial de avances anteriores.
    /// </remarks>
    public class MetaPersonal
    {
        /// <summary>
        /// Longitud máxima permitida para la descripción de la meta.
        /// </summary>
        public const int LongitudMaximaDescripcion = 200;

        /// <summary>
        /// Longitud máxima permitida para la unidad de medida.
        /// </summary>
        public const int LongitudMaximaUnidad = 20;

        /// <summary>
        /// Valor mínimo permitido para los valores de la meta.
        /// </summary>
        public const decimal ValorMinimo = 0m;

        /// <summary>
        /// Valor máximo permitido para los valores de la meta.
        /// </summary>
        public const decimal ValorMaximo = 1000000m;

        /// <summary>
        /// Cantidad máxima de decimales permitida en los valores de la meta.
        /// </summary>
        public const int DecimalesMaximos = 2;

        /// <summary>
        /// Obtiene el identificador único de la meta.
        /// </summary>
        public int Id { get; private set; }

        /// <summary>
        /// Obtiene el identificador del usuario al que pertenece la meta.
        /// </summary>
        public int IdUsuario { get; private set; }

        /// <summary>
        /// Obtiene la descripción de la meta, sin espacios sobrantes.
        /// </summary>
        public string Descripcion { get; private set; }

        /// <summary>
        /// Obtiene la unidad en que se miden los valores, sin espacios sobrantes.
        /// </summary>
        public string UnidadMedida { get; private set; }

        /// <summary>
        /// Obtiene el valor desde el que parte la meta. No cambia después del registro.
        /// </summary>
        public decimal ValorInicial { get; private set; }

        /// <summary>
        /// Obtiene el valor que se desea alcanzar. No cambia después del registro.
        /// </summary>
        public decimal ValorObjetivo { get; private set; }

        /// <summary>
        /// Obtiene el último valor registrado. Si se superó el objetivo, conserva el valor real.
        /// </summary>
        public decimal ValorActual { get; private set; }

        /// <summary>
        /// Obtiene el último día en que la meta puede cumplirse, sin componente de hora.
        /// </summary>
        public DateTime FechaLimite { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora en que se registró la meta.
        /// </summary>
        public DateTime FechaCreacion { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora de la última actualización del progreso,
        /// o null si el progreso nunca se actualizó.
        /// </summary>
        public DateTime? FechaUltimaActualizacion { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora en que se alcanzó el objetivo, o null si aún no se alcanza.
        /// Coincide con la última actualización, porque una meta cumplida no admite más cambios.
        /// </summary>
        public DateTime? FechaCumplimiento { get; private set; }

        /// <summary>
        /// Obtiene el sentido de la meta, deducido de sus valores. No se almacena en el JSON.
        /// </summary>
        [JsonIgnore]
        public SentidoMeta Sentido =>
            ValorObjetivo > ValorInicial ? SentidoMeta.Ascendente : SentidoMeta.Descendente;

        /// <summary>
        /// Obtiene el porcentaje de cumplimiento entre 0 y 100, truncado a un decimal.
        /// Una misma fórmula sirve para metas ascendentes y descendentes; los retrocesos
        /// se muestran como 0 y solo una meta que alcanzó su objetivo muestra 100.
        /// No se almacena en el JSON.
        /// </summary>
        [JsonIgnore]
        public decimal PorcentajeCumplimiento
        {
            get
            {
                if (AlcanzaObjetivo(ValorActual))
                    return 100m;
                decimal porcentaje = (ValorActual - ValorInicial) / (ValorObjetivo - ValorInicial) * 100m;
                // Se trunca para que una meta no cumplida nunca muestre 100 por redondeo.
                return porcentaje <= 0 ? 0m : Math.Truncate(porcentaje * 10) / 10;
            }
        }

        /// <summary>
        /// Obtiene el estado de la meta en la fecha actual. No se almacena en el JSON.
        /// Para usar una misma fecha en varias comprobaciones, utilice <see cref="CalcularEstado"/>.
        /// </summary>
        [JsonIgnore]
        public EstadoMeta Estado => CalcularEstado(DateTime.Now);

        /// <summary>
        /// Inicializa una meta personal y valida que sus datos cumplan las reglas establecidas.
        /// Las excepciones se lanzan sin nombre de parámetro para que el mensaje pueda mostrarse al usuario.
        /// </summary>
        /// <param name="id">Identificador único de la meta, mayor que cero.</param>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <param name="descripcion">
        /// Descripción obligatoria de hasta <see cref="LongitudMaximaDescripcion"/> caracteres.
        /// </param>
        /// <param name="unidadMedida">
        /// Unidad de medida obligatoria de hasta <see cref="LongitudMaximaUnidad"/> caracteres.
        /// </param>
        /// <param name="valorInicial">Valor de partida de la meta.</param>
        /// <param name="valorObjetivo">Valor que se desea alcanzar, distinto del inicial.</param>
        /// <param name="valorActual">
        /// Último valor registrado; igual al inicial si el progreso nunca se actualizó.
        /// </param>
        /// <param name="fechaLimite">Último día para cumplir la meta; se conserva solo la fecha.</param>
        /// <param name="fechaCreacion">Fecha y hora del registro de la meta.</param>
        /// <param name="fechaUltimaActualizacion">
        /// Fecha y hora de la última actualización, o null. No puede ser anterior a la creación
        /// ni posterior al día de la fecha límite.
        /// </param>
        /// <param name="fechaCumplimiento">
        /// Fecha y hora en que se alcanzó el objetivo, o null. Debe tener valor solo si el valor
        /// actual alcanza el objetivo, y en ese caso coincide con la última actualización.
        /// </param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Se produce cuando el identificador de la meta es menor o igual a cero.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún dato no cumple las reglas de la meta o las fechas son incoherentes.
        /// </exception>
        [JsonConstructor]
        public MetaPersonal(
            int id,
            int idUsuario,
            string descripcion,
            string unidadMedida,
            decimal valorInicial,
            decimal valorObjetivo,
            decimal valorActual,
            DateTime fechaLimite,
            DateTime fechaCreacion,
            DateTime? fechaUltimaActualizacion,
            DateTime? fechaCumplimiento)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));
            if (idUsuario <= 0)
                throw new ArgumentException("La meta debe pertenecer a un usuario.");
            string descripcionNormalizada = NormalizarTexto(descripcion);
            string unidadNormalizada = NormalizarTexto(unidadMedida);
            ValidarTexto(descripcionNormalizada, LongitudMaximaDescripcion, "La descripción de la meta");
            ValidarTexto(unidadNormalizada, LongitudMaximaUnidad, "La unidad de medida");
            ValidarValor(valorInicial, "El valor inicial");
            ValidarValor(valorObjetivo, "El valor objetivo");
            ValidarValor(valorActual, "El valor actual");
            if (valorObjetivo == valorInicial)
                throw new ArgumentException("El valor objetivo debe ser distinto del valor inicial.");
            if (fechaCreacion == default)
                throw new ArgumentException("La fecha de creación es obligatoria.");
            if (fechaLimite.Date < fechaCreacion.Date)
                throw new ArgumentException("La fecha límite no puede ser anterior a la fecha de creación.");
            if (fechaUltimaActualizacion == null && valorActual != valorInicial)
                throw new ArgumentException("Una meta sin actualizaciones debe conservar su valor inicial.");
            if (fechaUltimaActualizacion < fechaCreacion)
                throw new ArgumentException("La fecha de actualización no puede ser anterior a la fecha de creación.");
            if (fechaUltimaActualizacion?.Date > fechaLimite.Date)
                throw new ArgumentException("La fecha de actualización no puede ser posterior a la fecha límite.");
            if (Alcanza(valorInicial, valorObjetivo, valorActual) != (fechaCumplimiento != null))
                throw new ArgumentException("La fecha de cumplimiento no coincide con el valor alcanzado.");
            if (fechaCumplimiento != null && fechaCumplimiento != fechaUltimaActualizacion)
                throw new ArgumentException("La fecha de cumplimiento debe coincidir con la última actualización.");
            Id = id;
            IdUsuario = idUsuario;
            Descripcion = descripcionNormalizada;
            UnidadMedida = unidadNormalizada;
            ValorInicial = valorInicial;
            ValorObjetivo = valorObjetivo;
            ValorActual = valorActual;
            FechaLimite = fechaLimite.Date;
            FechaCreacion = fechaCreacion;
            FechaUltimaActualizacion = fechaUltimaActualizacion;
            FechaCumplimiento = fechaCumplimiento;
        }

        /// <summary>
        /// Elimina los espacios del inicio y del final y reduce a uno los espacios repetidos.
        /// </summary>
        /// <param name="texto">Texto que se desea normalizar.</param>
        /// <returns>El texto normalizado, o una cadena vacía si es null o solo contiene espacios.</returns>
        public static string NormalizarTexto(string? texto) =>
            texto == null
                ? string.Empty
                : string.Join(' ', texto.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        /// <summary>
        /// Indica si un valor alcanza el objetivo según el sentido de la meta:
        /// mayor o igual en las ascendentes y menor o igual en las descendentes.
        /// </summary>
        /// <param name="valor">Valor que se desea comparar con el objetivo.</param>
        /// <returns>true si el valor alcanza o supera el objetivo; false en caso contrario.</returns>
        public bool AlcanzaObjetivo(decimal valor) => Alcanza(ValorInicial, ValorObjetivo, valor);

        /// <summary>
        /// Calcula el estado de la meta en una fecha de referencia.
        /// Una meta cumplida conserva ese estado aunque haya pasado su fecha límite.
        /// </summary>
        /// <param name="referencia">Fecha utilizada para el cálculo; solo se considera el día.</param>
        /// <returns>
        /// Cumplida si alcanzó el objetivo, Vencida si el día de referencia es posterior
        /// a la fecha límite, o EnProgreso en los demás casos.
        /// </returns>
        public EstadoMeta CalcularEstado(DateTime referencia)
        {
            if (FechaCumplimiento != null)
                return EstadoMeta.Cumplida;
            return referencia.Date > FechaLimite ? EstadoMeta.Vencida : EstadoMeta.EnProgreso;
        }

        private static bool Alcanza(decimal inicial, decimal objetivo, decimal valor) =>
            objetivo > inicial ? valor >= objetivo : valor <= objetivo;

        private static void ValidarTexto(string textoNormalizado, int longitudMaxima, string dato)
        {
            if (textoNormalizado.Length == 0)
                throw new ArgumentException($"{dato} es obligatoria.");
            if (textoNormalizado.Length > longitudMaxima)
                throw new ArgumentException($"{dato} no puede superar {longitudMaxima} caracteres.");
        }

        private static void ValidarValor(decimal valor, string dato)
        {
            if (valor < ValorMinimo || valor > ValorMaximo)
                throw new ArgumentException($"{dato} debe estar entre {ValorMinimo} y {ValorMaximo}.");
            if (decimal.Round(valor, DecimalesMaximos) != valor)
                throw new ArgumentException($"{dato} admite como máximo {DecimalesMaximos} decimales.");
        }
    }
}
