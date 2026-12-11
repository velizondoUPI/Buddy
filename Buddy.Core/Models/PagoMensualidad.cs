using System;
using System.Text.Json.Serialization;

namespace Buddy.Models
{
    /// <summary>
    /// Representa el pago de una mensualidad junto con los datos de su factura interna.
    /// Al ser un solo registro, nunca existe un pago sin factura ni una factura sin pago.
    /// Valida sus datos al crearse, también cuando se carga desde el JSON, y es inmutable.
    /// </summary>
    /// <remarks>
    /// La factura es un comprobante interno del gimnasio, sin validez fiscal. Conserva el nombre que
    /// tenía el socio al pagar, aunque después se actualice su perfil.
    /// </remarks>
    public class PagoMensualidad
    {
        /// <summary>
        /// Monto máximo permitido en colones, para evitar errores de digitación.
        /// </summary>
        public const decimal MontoMaximo = 1_000_000m;

        /// <summary>
        /// Obtiene el identificador único del pago, del que se deriva el número de la factura.
        /// </summary>
        public int Id { get; private set; }

        /// <summary>
        /// Obtiene el identificador del socio que realizó el pago.
        /// </summary>
        public int IdUsuario { get; private set; }

        /// <summary>
        /// Obtiene el nombre del socio en el momento del pago.
        /// </summary>
        public string NombreSocio { get; private set; }

        /// <summary>
        /// Obtiene el monto pagado en colones costarricenses.
        /// </summary>
        public decimal Monto { get; private set; }

        /// <summary>
        /// Obtiene el día en que se realizó el pago.
        /// </summary>
        public DateTime FechaPago { get; private set; }

        /// <summary>
        /// Obtiene el primer día cubierto por el pago.
        /// </summary>
        public DateTime FechaInicio { get; private set; }

        /// <summary>
        /// Obtiene el último día cubierto por el pago, incluido completo.
        /// </summary>
        public DateTime FechaVencimiento { get; private set; }

        /// <summary>
        /// Obtiene la fecha y hora en que se registró el pago en el sistema.
        /// </summary>
        public DateTime FechaRegistro { get; private set; }

        /// <summary>
        /// Obtiene el número de la factura, por ejemplo FAC-000001. Es único porque se deriva del
        /// identificador, y por eso no se almacena en el JSON.
        /// </summary>
        [JsonIgnore]
        public string NumeroFactura => $"FAC-{Id:D6}";

        /// <summary>
        /// Inicializa un pago y valida que sus datos cumplan las reglas establecidas.
        /// Las excepciones se lanzan sin nombre de parámetro para que el mensaje pueda mostrarse al usuario.
        /// </summary>
        /// <param name="id">Identificador único del pago, mayor que cero.</param>
        /// <param name="idUsuario">Identificador del socio, mayor que cero.</param>
        /// <param name="nombreSocio">Nombre del socio en el momento del pago.</param>
        /// <param name="monto">Monto en colones, mayor que cero y con un máximo de dos decimales.</param>
        /// <param name="fechaPago">Día del pago. No puede ser posterior al registro.</param>
        /// <param name="fechaInicio">Primer día cubierto. No puede ser anterior al pago.</param>
        /// <param name="fechaVencimiento">Último día cubierto. No puede ser anterior al inicio.</param>
        /// <param name="fechaRegistro">Fecha y hora en que se registró el pago.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Se produce cuando el identificador del pago es menor o igual a cero.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún dato no cumple las reglas del pago o las fechas son incoherentes.
        /// </exception>
        [JsonConstructor]
        public PagoMensualidad(
            int id,
            int idUsuario,
            string nombreSocio,
            decimal monto,
            DateTime fechaPago,
            DateTime fechaInicio,
            DateTime fechaVencimiento,
            DateTime fechaRegistro)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));
            if (idUsuario <= 0)
                throw new ArgumentException("El pago debe pertenecer a un socio.");
            if (string.IsNullOrWhiteSpace(nombreSocio))
                throw new ArgumentException("El nombre del socio es obligatorio.");
            if (monto <= 0)
                throw new ArgumentException("El monto del pago debe ser mayor que cero.");
            if (monto > MontoMaximo)
                throw new ArgumentException("El monto del pago no puede superar un millón de colones.");
            if (decimal.Round(monto, 2) != monto)
                throw new ArgumentException("El monto del pago no puede tener más de dos decimales.");
            if (fechaPago == default)
                throw new ArgumentException("La fecha del pago es obligatoria.");
            if (fechaPago.Date > fechaRegistro.Date)
                throw new ArgumentException("La fecha del pago no puede ser futura.");
            if (fechaInicio.Date < fechaPago.Date)
                throw new ArgumentException("El período no puede iniciar antes de la fecha del pago.");
            if (fechaVencimiento.Date < fechaInicio.Date)
                throw new ArgumentException("El vencimiento no puede ser anterior al inicio del período.");
            Id = id;
            IdUsuario = idUsuario;
            NombreSocio = nombreSocio.Trim();
            Monto = monto;
            FechaPago = fechaPago.Date;
            FechaInicio = fechaInicio.Date;
            FechaVencimiento = fechaVencimiento.Date;
            FechaRegistro = fechaRegistro;
        }
    }
}
