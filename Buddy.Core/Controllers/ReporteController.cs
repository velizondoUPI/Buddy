using System;
using System.Collections.Generic;
using System.Linq;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Calcula los reportes administrativos a partir de los demás controladores.
    /// Solo consulta: no modifica datos, no guarda los resultados y no genera notificaciones.
    /// </summary>
    /// <remarks>
    /// Solo puede usarlo un administrador activo. Cada reporte indica qué datos se recuperaron desde una
    /// copia de respaldo, excepto los usuarios y las clases, cuyos controladores no informan ese estado.
    /// </remarks>
    public class ReporteController
    {
        private readonly UsuarioController usuarios;
        private readonly CuentaController cuentas;
        private readonly EntrenadorController entrenadores;
        private readonly RutinaController rutinas;
        private readonly AsignacionRutinaController asignaciones;
        private readonly ClaseController clases;
        private readonly PagoMensualidadController pagos;

        /// <summary>
        /// Inicializa el controlador con los controladores que consulta.
        /// </summary>
        /// <exception cref="ArgumentNullException">Alguno de los controladores es null.</exception>
        public ReporteController(
            UsuarioController usuarios,
            CuentaController cuentas,
            EntrenadorController entrenadores,
            RutinaController rutinas,
            AsignacionRutinaController asignaciones,
            ClaseController clases,
            PagoMensualidadController pagos)
        {
            this.usuarios = usuarios ?? throw new ArgumentNullException(nameof(usuarios));
            this.cuentas = cuentas ?? throw new ArgumentNullException(nameof(cuentas));
            this.entrenadores = entrenadores ?? throw new ArgumentNullException(nameof(entrenadores));
            this.rutinas = rutinas ?? throw new ArgumentNullException(nameof(rutinas));
            this.asignaciones = asignaciones ?? throw new ArgumentNullException(nameof(asignaciones));
            this.clases = clases ?? throw new ArgumentNullException(nameof(clases));
            this.pagos = pagos ?? throw new ArgumentNullException(nameof(pagos));
        }

        /// <summary>
        /// Calcula los ingresos de un período y la situación actual de las mensualidades.
        /// </summary>
        /// <param name="administrador">Sesión de quien solicita el reporte.</param>
        /// <param name="desde">Primera fecha de pago que se incluye.</param>
        /// <param name="hasta">Última fecha de pago que se incluye.</param>
        /// <param name="hoy">Día para el que se calcula la situación de los socios; no depende del período.</param>
        /// <exception cref="UnauthorizedAccessException">Quien lo solicita no es un administrador activo.</exception>
        /// <exception cref="ArgumentException">Falta una fecha o la inicial es posterior a la final.</exception>
        public ReporteFinanciero ObtenerReporteFinanciero(
            SesionIniciada administrador, DateTime? desde, DateTime? hasta, DateTime hoy)
        {
            VerificarAdministrador(administrador);

            if (desde == null || hasta == null)
                throw new ArgumentException("Debe indicar la fecha inicial y la fecha final del período.");

            DateTime inicio = desde.Value.Date;
            DateTime fin = hasta.Value.Date;

            if (inicio > fin)
                throw new ArgumentException("La fecha inicial no puede ser posterior a la fecha final.");

            List<PagoMensualidad> delPeriodo = pagos.ObtenerPagos()
                .Where(p => p.FechaPago >= inicio && p.FechaPago <= fin)
                .OrderByDescending(p => p.FechaPago).ThenByDescending(p => p.Id)
                .ToList();

            List<EstadoMensualidad> situaciones = usuarios.ObtenerUsuarios()
                .Select(u => pagos.ObtenerSituacion(u.Id, hoy).Estado)
                .ToList();

            return new ReporteFinanciero(
                inicio,
                fin,
                delPeriodo.AsReadOnly(),
                delPeriodo.Sum(p => p.Monto),
                situaciones.Count,
                situaciones.Count(s => s == EstadoMensualidad.AlDia),
                situaciones.Count(s => s == EstadoMensualidad.PorVencer),
                situaciones.Count(s => s == EstadoMensualidad.Atrasado),
                situaciones.Count(s => s == EstadoMensualidad.SinPagos),
                NombresRecuperados(("Mensualidades", pagos.DatosRecuperadosDelRespaldo)));
        }

        /// <summary>
        /// Cuenta los socios, entrenadores, rutinas, asignaciones y clases según su estado actual.
        /// </summary>
        /// <param name="administrador">Sesión de quien solicita el reporte.</param>
        /// <param name="hoy">Día para el que se calcula el estado de las asignaciones.</param>
        /// <exception cref="UnauthorizedAccessException">Quien lo solicita no es un administrador activo.</exception>
        public ReporteOperativo ObtenerReporteOperativo(SesionIniciada administrador, DateTime hoy)
        {
            VerificarAdministrador(administrador);

            List<EstadoCuenta?> socios = usuarios.ObtenerUsuarios()
                .Select(u => cuentas.ObtenerEstadoCuentaUsuario(u.Id)).ToList();
            List<Entrenador> personal = entrenadores.ObtenerEntrenadores();
            List<EstadoAsignacion> asignadas = asignaciones.ObtenerAsignaciones()
                .Select(a => a.CalcularEstado(hoy)).ToList();
            List<ClaseGimnasio> grupales = clases.BuscarClases(incluirInactivas: true);

            return new ReporteOperativo(
                socios.Count,
                socios.Count(e => e == EstadoCuenta.Activo),
                socios.Count(e => e == EstadoCuenta.Inactivo),
                socios.Count(e => e == null),
                personal.Count,
                personal.Count(e => e.Estado == EstadoCuenta.Activo),
                personal.Count(e => e.Estado == EstadoCuenta.Inactivo),
                rutinas.ObtenerRutinasDisponibles().Count,
                asignadas.Count,
                asignadas.Count(e => e == EstadoAsignacion.Programada),
                asignadas.Count(e => e == EstadoAsignacion.Activa),
                asignadas.Count(e => e == EstadoAsignacion.Finalizada),
                grupales.Count,
                grupales.Count(c => c.Estado == EstadoClase.Activa),
                grupales.Count(c => c.Estado == EstadoClase.Inactiva),
                NombresRecuperados(
                    ("Cuentas de acceso", cuentas.DatosRecuperadosDelRespaldo),
                    ("Entrenadores", entrenadores.DatosRecuperadosDelRespaldo),
                    ("Rutinas", rutinas.DatosRecuperadosDelRespaldo),
                    ("Asignaciones de rutinas", asignaciones.DatosRecuperadosDelRespaldo)));
        }

        private void VerificarAdministrador(SesionIniciada sesion)
        {
            ArgumentNullException.ThrowIfNull(sesion);

            if (sesion.Rol != RolAcceso.Administrador || !cuentas.EstaActiva(sesion))
                throw new UnauthorizedAccessException(CuentaController.MensajeSinPermiso);
        }

        private static IReadOnlyList<string> NombresRecuperados(params (string Nombre, bool Recuperado)[] datos) =>
            datos.Where(d => d.Recuperado).Select(d => d.Nombre).ToList().AsReadOnly();
    }
}
