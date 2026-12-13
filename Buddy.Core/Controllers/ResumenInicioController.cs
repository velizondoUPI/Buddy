using System;
using System.Collections.Generic;
using System.Linq;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Calcula los indicadores de la pantalla de inicio de cada rol reutilizando los demás controladores.
    /// Solo consulta: no modifica datos, no evalúa insignias y no genera notificaciones.
    /// </summary>
    /// <remarks>
    /// Cada resumen usa la persona de la sesión, nunca un identificador recibido, por lo que un entrenador
    /// o un socio solo puede obtener sus propios indicadores. La sesión debe estar activa y tener el rol
    /// que corresponde al resumen.
    /// </remarks>
    public class ResumenInicioController
    {
        private readonly CuentaController cuentas;
        private readonly ReporteController reportes;
        private readonly RutinaController rutinas;
        private readonly AsignacionRutinaController asignaciones;
        private readonly ClaseController clases;
        private readonly MetaController metas;
        private readonly InsigniaController insignias;
        private readonly PagoMensualidadController pagos;

        /// <summary>
        /// Inicializa el controlador con los controladores que consulta.
        /// </summary>
        /// <exception cref="ArgumentNullException">Alguno de los controladores es null.</exception>
        public ResumenInicioController(
            CuentaController cuentas,
            ReporteController reportes,
            RutinaController rutinas,
            AsignacionRutinaController asignaciones,
            ClaseController clases,
            MetaController metas,
            InsigniaController insignias,
            PagoMensualidadController pagos)
        {
            this.cuentas = cuentas ?? throw new ArgumentNullException(nameof(cuentas));
            this.reportes = reportes ?? throw new ArgumentNullException(nameof(reportes));
            this.rutinas = rutinas ?? throw new ArgumentNullException(nameof(rutinas));
            this.asignaciones = asignaciones ?? throw new ArgumentNullException(nameof(asignaciones));
            this.clases = clases ?? throw new ArgumentNullException(nameof(clases));
            this.metas = metas ?? throw new ArgumentNullException(nameof(metas));
            this.insignias = insignias ?? throw new ArgumentNullException(nameof(insignias));
            this.pagos = pagos ?? throw new ArgumentNullException(nameof(pagos));
        }

        /// <summary>
        /// Calcula el resumen general del gimnasio con los mismos criterios de los reportes administrativos.
        /// </summary>
        /// <param name="administrador">Sesión de quien solicita el resumen.</param>
        /// <param name="hoy">Día de la consulta: define el mes de los ingresos y la situación de las mensualidades.</param>
        /// <exception cref="UnauthorizedAccessException">Quien lo solicita no es un administrador activo.</exception>
        public ResumenAdministrador ObtenerResumenAdministrador(SesionIniciada administrador, DateTime hoy)
        {
            // Los reportes verifican que la sesión sea de un administrador activo.
            DateTime inicioDelMes = new(hoy.Year, hoy.Month, 1, 0, 0, 0, hoy.Kind);
            ReporteOperativo operativo = reportes.ObtenerReporteOperativo(administrador, hoy);
            ReporteFinanciero financiero = reportes.ObtenerReporteFinanciero(administrador, inicioDelMes, hoy, hoy);

            return new ResumenAdministrador(
                operativo.SociosConCuentaActiva,
                operativo.EntrenadoresActivos,
                financiero.SociosAtrasados + financiero.SociosSinPagos,
                financiero.TotalIngresos,
                operativo.DatosDeRespaldo.Concat(financiero.DatosDeRespaldo).Distinct().ToList().AsReadOnly());
        }

        /// <summary>
        /// Calcula el resumen de las actividades del entrenador que inició sesión.
        /// </summary>
        /// <param name="entrenador">Sesión del entrenador.</param>
        /// <param name="hoy">Día para el que se calcula el estado de las asignaciones.</param>
        /// <exception cref="UnauthorizedAccessException">Quien lo solicita no es un entrenador activo.</exception>
        public ResumenEntrenador ObtenerResumenEntrenador(SesionIniciada entrenador, DateTime hoy)
        {
            VerificarSesion(entrenador, RolAcceso.Entrenador);
            int id = entrenador.IdPersona;

            List<AsignacionRutina> activas = asignaciones.ObtenerAsignacionesPorEntrenador(id)
                .Where(a => a.CalcularEstado(hoy) == EstadoAsignacion.Activa)
                .ToList();

            return new ResumenEntrenador(
                activas.Select(a => a.IdUsuario).Distinct().Count(),
                rutinas.ObtenerRutinasDisponibles().Count(r => r.IdEntrenadorCreador == id),
                activas.Count,
                clases.BuscarClases(idInstructor: id).Count,
                NombresRecuperados(
                    ("Rutinas", rutinas.DatosRecuperadosDelRespaldo),
                    ("Asignaciones de rutinas", asignaciones.DatosRecuperadosDelRespaldo)));
        }

        /// <summary>
        /// Calcula el resumen de la actividad y el progreso del socio que inició sesión.
        /// </summary>
        /// <param name="socio">Sesión del socio.</param>
        /// <param name="hoy">Día para el que se calcula el estado de las asignaciones y de la mensualidad.</param>
        /// <exception cref="UnauthorizedAccessException">Quien lo solicita no es un socio activo.</exception>
        public ResumenSocio ObtenerResumenSocio(SesionIniciada socio, DateTime hoy)
        {
            VerificarSesion(socio, RolAcceso.Usuario);
            int id = socio.IdPersona;

            return new ResumenSocio(
                asignaciones.ObtenerAsignacionesPorUsuario(id)
                    .Where(a => a.CalcularEstado(hoy) == EstadoAsignacion.Activa)
                    .Select(a => a.IdRutina).Distinct().Count(),
                metas.ObtenerMetasPorUsuario(id, EstadoMeta.Cumplida).Count,
                insignias.ObtenerInsigniasUsuario(id, TipoInsignia.Logro).Count,
                pagos.ObtenerSituacion(id, hoy).Estado,
                NombresRecuperados(
                    ("Asignaciones de rutinas", asignaciones.DatosRecuperadosDelRespaldo),
                    ("Metas", metas.DatosRecuperadosDelRespaldo),
                    ("Insignias", insignias.DatosRecuperadosDelRespaldo),
                    ("Mensualidades", pagos.DatosRecuperadosDelRespaldo)));
        }

        private void VerificarSesion(SesionIniciada sesion, RolAcceso rol)
        {
            ArgumentNullException.ThrowIfNull(sesion);

            if (sesion.Rol != rol || !cuentas.EstaActiva(sesion))
                throw new UnauthorizedAccessException(CuentaController.MensajeSinPermiso);
        }

        private static IReadOnlyList<string> NombresRecuperados(params (string Nombre, bool Recuperado)[] datos) =>
            datos.Where(d => d.Recuperado).Select(d => d.Nombre).ToList().AsReadOnly();
    }
}
