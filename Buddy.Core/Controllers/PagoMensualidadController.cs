using System;
using System.Collections.Generic;
using System.Linq;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Gestiona el registro y la consulta de los pagos de mensualidades y sus facturas, que se guardan mediante
    /// <see cref="PagoMensualidadRepository"/>. También determina el período de cada pago y la situación de los socios.
    /// </summary>
    /// <remarks>
    /// Cada pago cubre un mes y el vencimiento se incluye completo. Un pago anticipado comienza el día después
    /// del vencimiento vigente; el primer pago y los pagos atrasados comienzan en la fecha de pago.
    /// Los pagos no se modifican ni se eliminan. Los permisos se comprueban en Buddy.Web antes de cada operación.
    /// </remarks>
    public class PagoMensualidadController
    {
        /// <summary>
        /// Monto en colones que se sugiere al registrar un pago; el administrador puede cambiarlo.
        /// </summary>
        public const decimal MontoSugerido = 20_000m;

        /// <summary>
        /// Días antes del vencimiento a partir de los cuales una mensualidad está por vencer.
        /// </summary>
        public const int DiasAvisoVencimiento = 7;

        /// <summary>
        /// Mensaje para un historial sin ningún pago registrado.
        /// </summary>
        public const string MensajeSinPagos = "No hay pagos de mensualidades registrados.";

        private const string MensajeSocioInvalido = "El socio seleccionado no es válido.";

        private readonly List<PagoMensualidad> pagos;
        private readonly PagoMensualidadRepository repositorio;
        // Solo se utiliza para consultar socios; nunca los modifica.
        private readonly Func<int, Usuario?> buscarUsuario;
        private int siguienteId;

        /// <summary>
        /// Inicializa el controlador de pagos, carga los pagos, comprueba su consistencia
        /// y determina el siguiente identificador.
        /// </summary>
        /// <param name="repositorio">Repositorio utilizado para cargar y guardar los pagos.</param>
        /// <param name="buscarUsuario">Función que devuelve el socio con el identificador indicado, o null si no existe.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando el repositorio o la función de búsqueda es null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar los pagos, hay identificadores repetidos
        /// o los períodos de un mismo socio se superponen.
        /// </exception>
        public PagoMensualidadController(PagoMensualidadRepository repositorio, Func<int, Usuario?> buscarUsuario)
        {
            this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
            this.buscarUsuario = buscarUsuario ?? throw new ArgumentNullException(nameof(buscarUsuario));
            pagos = repositorio.CargarPagos();
            ValidarConsistencia(pagos);
            siguienteId = pagos.Count > 0 ? pagos.Max(p => p.Id) + 1 : 1;
        }

        /// <summary>
        /// Indica si los pagos se recuperaron desde la copia de respaldo.
        /// En ese caso el repositorio no permite guardar cambios.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo => repositorio.DatosRecuperadosDelRespaldo;

        /// <summary>
        /// Calcula el período que cubriría un pago del socio realizado en la fecha indicada. No guarda nada.
        /// </summary>
        /// <param name="idUsuario">Identificador del socio, mayor que cero.</param>
        /// <param name="fechaPago">Día del pago; se ignora la hora.</param>
        /// <returns>El período que cubriría el pago.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el socio no es válido o la fecha es futura o anterior al último pago registrado.
        /// </exception>
        public PeriodoMensualidad CalcularPeriodo(int idUsuario, DateTime fechaPago)
        {
            if (fechaPago == default)
                throw new ArgumentException("La fecha del pago es obligatoria.");
            if (fechaPago.Date > DateTime.Today)
                throw new ArgumentException("La fecha del pago no puede ser futura.");
            PagoMensualidad? ultimo = ObtenerUltimoPago(idUsuario);
            if (fechaPago.Date < ultimo?.FechaPago)
                throw new ArgumentException("La fecha del pago no puede ser anterior al último pago registrado del socio.");
            DateTime inicio = ultimo != null && fechaPago.Date <= ultimo.FechaVencimiento
                ? ultimo.FechaVencimiento.AddDays(1)
                : fechaPago.Date;
            // El vencimiento es inclusivo: un período que inicia el 10 termina el 9 del mes siguiente.
            return new PeriodoMensualidad(inicio, inicio.AddMonths(1).AddDays(-1));
        }

        /// <summary>
        /// Registra el pago de una mensualidad y genera su factura en el mismo registro.
        /// Si el guardado falla, el pago no queda en memoria y su número de factura no se consume.
        /// </summary>
        /// <param name="idUsuario">Identificador del socio que paga.</param>
        /// <param name="monto">Monto pagado en colones.</param>
        /// <param name="fechaPago">Día del pago.</param>
        /// <param name="inicioEsperado">
        /// Inicio del período que se mostró antes de confirmar. Si ya no coincide con el que corresponde,
        /// el pago se rechaza: así un doble clic o dos registros simultáneos no cobran dos veces.
        /// </param>
        /// <returns>El pago registrado.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el socio no existe, el monto o la fecha no son válidos o el período ya cambió.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando los datos se recuperaron desde el respaldo y el guardado está bloqueado.
        /// </exception>
        public PagoMensualidad RegistrarPago(int? idUsuario, decimal monto, DateTime fechaPago, DateTime inicioEsperado)
        {
            if (idUsuario == null)
                throw new ArgumentException("Debe seleccionar un socio.");
            ValidarSocio(idUsuario.Value);
            Usuario socio = buscarUsuario(idUsuario.Value)
                ?? throw new ArgumentException("El socio seleccionado no existe.");
            if (fechaPago != default && fechaPago.Date < socio.FechaNacimiento.Date)
                throw new ArgumentException("La fecha del pago no puede ser anterior a la fecha de nacimiento del socio.");
            PeriodoMensualidad periodo = CalcularPeriodo(socio.Id, fechaPago);
            if (periodo.Inicio != inicioEsperado.Date)
                throw new ArgumentException(
                    "El período mostrado cambió o ya fue pagado. Revise los pagos del socio antes de registrar otro.");
            PagoMensualidad nuevo = new PagoMensualidad(
                siguienteId, socio.Id, socio.Nombre, monto, fechaPago, periodo.Inicio, periodo.Vencimiento, DateTime.Now);
            // Se guarda primero una copia; la memoria y el identificador solo cambian si el guardado tuvo éxito.
            repositorio.GuardarPagos(new List<PagoMensualidad>(pagos) { nuevo });
            pagos.Add(nuevo);
            siguienteId++;
            return nuevo;
        }

        /// <summary>
        /// Obtiene el historial de pagos, del período más reciente al más antiguo.
        /// </summary>
        /// <param name="idUsuario">Socio cuyos pagos se consultan, o null para todos (solo el administrador).</param>
        /// <returns>Nueva lista con los pagos, o una lista vacía si no hay ninguno.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el socio es menor o igual a cero.</exception>
        public List<PagoMensualidad> ObtenerPagos(int? idUsuario = null)
        {
            if (idUsuario != null)
                ValidarSocio(idUsuario.Value);
            return pagos
                .Where(p => idUsuario == null || p.IdUsuario == idUsuario)
                .OrderByDescending(p => p.FechaVencimiento).ThenByDescending(p => p.Id).ToList();
        }

        /// <summary>
        /// Obtiene un pago para mostrar su factura.
        /// </summary>
        /// <param name="idPago">Identificador del pago, mayor que cero.</param>
        /// <param name="idUsuario">
        /// Socio al que debe pertenecer, o null para no comprobarlo (solo el administrador). La factura de
        /// otro socio se trata como inexistente, sin revelar sus datos.
        /// </param>
        /// <returns>El pago correspondiente.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún identificador no es válido, o el pago no existe o pertenece a otro socio.
        /// </exception>
        public PagoMensualidad ObtenerPago(int idPago, int? idUsuario = null)
        {
            if (idUsuario != null)
                ValidarSocio(idUsuario.Value);
            return pagos.FirstOrDefault(p => p.Id == idPago && (idUsuario == null || p.IdUsuario == idUsuario))
                ?? throw new ArgumentException("La factura seleccionada no existe.");
        }

        /// <summary>
        /// Obtiene el pago con la cobertura más reciente de un socio.
        /// </summary>
        /// <param name="idUsuario">Identificador del socio, mayor que cero.</param>
        /// <returns>El pago más reciente, o null si el socio no tiene pagos.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el identificador es menor o igual a cero.</exception>
        public PagoMensualidad? ObtenerUltimoPago(int idUsuario) => ObtenerPagos(idUsuario).FirstOrDefault();

        /// <summary>
        /// Determina la situación de un socio en el día indicado, según la cobertura de su último pago.
        /// </summary>
        /// <param name="idUsuario">Identificador del socio, mayor que cero.</param>
        /// <param name="hoy">Día para el que se calcula la situación; se ignora la hora.</param>
        /// <returns>El estado, el último pago y los días que faltan para el vencimiento.</returns>
        /// <exception cref="ArgumentException">Se produce cuando el identificador es menor o igual a cero.</exception>
        public SituacionMensualidad ObtenerSituacion(int idUsuario, DateTime hoy)
        {
            PagoMensualidad? ultimo = ObtenerUltimoPago(idUsuario);
            if (ultimo == null)
                return new SituacionMensualidad(EstadoMensualidad.SinPagos, null, null);
            int dias = (ultimo.FechaVencimiento - hoy.Date).Days;
            EstadoMensualidad estado = dias switch
            {
                < 0 => EstadoMensualidad.Atrasado,
                <= DiasAvisoVencimiento => EstadoMensualidad.PorVencer,
                _ => EstadoMensualidad.AlDia
            };
            return new SituacionMensualidad(estado, ultimo, dias);
        }

        private static void ValidarSocio(int idUsuario)
        {
            if (idUsuario <= 0)
                throw new ArgumentException(MensajeSocioInvalido);
        }

        // Aplica al cargar las mismas reglas de unicidad que el registro.
        private static void ValidarConsistencia(List<PagoMensualidad> cargados)
        {
            if (cargados.Select(p => p.Id).Distinct().Count() != cargados.Count)
                throw new InvalidOperationException("El archivo de mensualidades contiene números de factura repetidos.");
            foreach (IGrouping<int, PagoMensualidad> delSocio in cargados.GroupBy(p => p.IdUsuario))
            {
                List<PagoMensualidad> ordenados = delSocio.OrderBy(p => p.FechaInicio).ToList();
                if (ordenados.Zip(ordenados.Skip(1)).Any(par => par.Second.FechaInicio <= par.First.FechaVencimiento))
                    throw new InvalidOperationException(
                        $"El archivo de mensualidades contiene períodos superpuestos del socio {delSocio.Key}.");
            }
        }
    }
}
