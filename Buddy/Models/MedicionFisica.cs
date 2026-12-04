using System;
using System.Text.Json.Serialization;

namespace Buddy.Models
{
    /// <summary>
    /// Representa una medición física de un usuario: peso, estatura y medidas corporales opcionales.
    /// Valida sus datos al crearse, también cuando se carga desde el JSON, y es inmutable.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Unidades: el peso en kilogramos, la estatura y los perímetros en centímetros y la grasa corporal en
    /// porcentaje. Los perímetros de brazo y muslo no distinguen el lado del cuerpo, por lo que deben medirse
    /// siempre del mismo lado para que sean comparables.
    /// </para>
    /// <para>
    /// Los límites son restricciones técnicas para detectar errores de digitación, no rangos médicos de
    /// referencia, y ningún valor se clasifica ni se interpreta. Una medida opcional en null no se registró;
    /// cero nunca representa una medida ausente. Los valores admiten como máximo <see cref="DecimalesMaximos"/>
    /// decimales y nunca se redondean. Las validaciones no dependen del reloj del equipo.
    /// </para>
    /// </remarks>
    public class MedicionFisica
    {
        /// <summary>
        /// Peso máximo admitido, en kilogramos.
        /// </summary>
        public const decimal PesoMaximoKg = 700m;

        /// <summary>
        /// Estatura máxima admitida, en centímetros.
        /// </summary>
        public const decimal EstaturaMaximaCm = 300m;

        /// <summary>
        /// Perímetro corporal máximo admitido (cintura, pecho, cadera, brazo y muslo), en centímetros.
        /// </summary>
        public const decimal PerimetroMaximoCm = 300m;

        /// <summary>
        /// Límite exclusivo del porcentaje de grasa corporal: el valor debe ser menor que este límite.
        /// </summary>
        public const decimal LimitePorcentajeGrasa = 100m;

        /// <summary>
        /// Cantidad máxima de decimales permitida en todos los valores.
        /// </summary>
        public const int DecimalesMaximos = 2;

        /// <summary>
        /// Obtiene el identificador único de la medición.
        /// </summary>
        public int Id { get; private set; }

        /// <summary>
        /// Obtiene el identificador del usuario medido.
        /// </summary>
        public int IdUsuario { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora en que se tomó la medición.
        /// </summary>
        public DateTime FechaMedicion { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora en que se registró la medición en el sistema.
        /// </summary>
        public DateTime FechaRegistro { get; private set; }

        /// <summary>
        /// Obtiene el peso en kilogramos.
        /// </summary>
        public decimal PesoKg { get; private set; }

        /// <summary>
        /// Obtiene la estatura en centímetros.
        /// </summary>
        public decimal EstaturaCm { get; private set; }

        /// <summary>
        /// Obtiene el perímetro de la cintura en centímetros, o null si no se registró.
        /// </summary>
        public decimal? CinturaCm { get; private set; }

        /// <summary>
        /// Obtiene el perímetro del pecho en centímetros, o null si no se registró.
        /// </summary>
        public decimal? PechoCm { get; private set; }

        /// <summary>
        /// Obtiene el perímetro de la cadera en centímetros, o null si no se registró.
        /// </summary>
        public decimal? CaderaCm { get; private set; }

        /// <summary>
        /// Obtiene el perímetro del brazo en centímetros, o null si no se registró.
        /// </summary>
        public decimal? BrazoCm { get; private set; }

        /// <summary>
        /// Obtiene el perímetro del muslo en centímetros, o null si no se registró.
        /// </summary>
        public decimal? MusloCm { get; private set; }

        /// <summary>
        /// Obtiene el porcentaje de grasa corporal, o null si no se registró.
        /// </summary>
        public decimal? PorcentajeGrasa { get; private set; }

        /// <summary>
        /// Obtiene el índice de masa corporal calculado con el peso y la estatura, redondeado a dos decimales
        /// con la misma convención de <see cref="Usuario.IMC"/>. No se almacena en el JSON ni se clasifica.
        /// </summary>
        [JsonIgnore]
        public decimal Imc
        {
            get
            {
                decimal estaturaMetros = EstaturaCm / 100m;
                return Math.Round(PesoKg / (estaturaMetros * estaturaMetros), 2);
            }
        }

        /// <summary>
        /// Inicializa una medición física y valida que sus datos cumplan las reglas establecidas.
        /// Las excepciones se lanzan sin nombre de parámetro para que el mensaje pueda mostrarse al usuario.
        /// </summary>
        /// <param name="id">Identificador único de la medición, mayor que cero.</param>
        /// <param name="idUsuario">Identificador del usuario, mayor que cero.</param>
        /// <param name="fechaMedicion">Fecha y hora de la medición; no puede ser posterior al registro.</param>
        /// <param name="fechaRegistro">Fecha y hora del registro.</param>
        /// <param name="pesoKg">Peso, mayor que 0 y hasta <see cref="PesoMaximoKg"/>.</param>
        /// <param name="estaturaCm">Estatura, mayor que 0 y hasta <see cref="EstaturaMaximaCm"/>.</param>
        /// <param name="cinturaCm">Cintura, o null; si tiene valor, mayor que 0 y hasta <see cref="PerimetroMaximoCm"/>.</param>
        /// <param name="pechoCm">Pecho, o null; si tiene valor, mayor que 0 y hasta <see cref="PerimetroMaximoCm"/>.</param>
        /// <param name="caderaCm">Cadera, o null; si tiene valor, mayor que 0 y hasta <see cref="PerimetroMaximoCm"/>.</param>
        /// <param name="brazoCm">Brazo, o null; si tiene valor, mayor que 0 y hasta <see cref="PerimetroMaximoCm"/>.</param>
        /// <param name="musloCm">Muslo, o null; si tiene valor, mayor que 0 y hasta <see cref="PerimetroMaximoCm"/>.</param>
        /// <param name="porcentajeGrasa">
        /// Grasa corporal, o null; si tiene valor, mayor que 0 y menor que <see cref="LimitePorcentajeGrasa"/>.
        /// </param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Se produce cuando el identificador de la medición es menor o igual a cero.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún dato no cumple las reglas de la medición o las fechas son incoherentes.
        /// </exception>
        [JsonConstructor]
        public MedicionFisica(
            int id,
            int idUsuario,
            DateTime fechaMedicion,
            DateTime fechaRegistro,
            decimal pesoKg,
            decimal estaturaCm,
            decimal? cinturaCm,
            decimal? pechoCm,
            decimal? caderaCm,
            decimal? brazoCm,
            decimal? musloCm,
            decimal? porcentajeGrasa)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));
            if (idUsuario <= 0)
                throw new ArgumentException("La medición debe pertenecer a un usuario.");
            if (fechaMedicion == default)
                throw new ArgumentException("La fecha de la medición es obligatoria.");
            if (fechaRegistro == default)
                throw new ArgumentException("La fecha de registro es obligatoria.");
            if (fechaMedicion > fechaRegistro)
                throw new ArgumentException("La fecha de la medición no puede ser posterior a su fecha de registro.");
            ValidarMedida(pesoKg, PesoMaximoKg, "El peso");
            ValidarMedida(estaturaCm, EstaturaMaximaCm, "La estatura");
            ValidarMedida(cinturaCm, PerimetroMaximoCm, "La cintura");
            ValidarMedida(pechoCm, PerimetroMaximoCm, "El pecho");
            ValidarMedida(caderaCm, PerimetroMaximoCm, "La cadera");
            ValidarMedida(brazoCm, PerimetroMaximoCm, "El brazo");
            ValidarMedida(musloCm, PerimetroMaximoCm, "El muslo");
            if (porcentajeGrasa <= 0 || porcentajeGrasa >= LimitePorcentajeGrasa)
                throw new ArgumentException(
                    $"El porcentaje de grasa debe ser mayor que 0 y menor que {LimitePorcentajeGrasa}.");
            ValidarDecimales(porcentajeGrasa, "El porcentaje de grasa");
            Id = id;
            IdUsuario = idUsuario;
            FechaMedicion = fechaMedicion;
            FechaRegistro = fechaRegistro;
            PesoKg = pesoKg;
            EstaturaCm = estaturaCm;
            CinturaCm = cinturaCm;
            PechoCm = pechoCm;
            CaderaCm = caderaCm;
            BrazoCm = brazoCm;
            MusloCm = musloCm;
            PorcentajeGrasa = porcentajeGrasa;
        }

        // Un valor null es una medida opcional no registrada y no se valida; cero se rechaza.
        private static void ValidarMedida(decimal? valor, decimal maximo, string dato)
        {
            if (valor <= 0 || valor > maximo)
                throw new ArgumentException($"{dato} debe ser mayor que 0 y menor o igual a {maximo}.");
            ValidarDecimales(valor, dato);
        }

        // Se rechaza en lugar de redondear, para no guardar un valor distinto del ingresado.
        private static void ValidarDecimales(decimal? valor, string dato)
        {
            if (valor != null && decimal.Round(valor.Value, DecimalesMaximos) != valor)
                throw new ArgumentException($"{dato} admite como máximo {DecimalesMaximos} decimales.");
        }
    }
}
