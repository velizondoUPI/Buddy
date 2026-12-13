using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Buddy.Controllers;
using Buddy.Data;
using Buddy.Models;

[assembly: InternalsVisibleTo("Buddy.Tests")]

namespace Buddy.Servicios
{
    /// <summary>
    /// Raíz de composición de Buddy. Crea una sola vez los controladores, sus repositorios
    /// y los notificadores sobre una misma carpeta de datos, y resuelve las dependencias
    /// circulares con los métodos de configuración que ya ofrecen los controladores.
    /// Solo <see cref="AccesoBuddy"/> puede crearlo, y sus componentes solo pueden usarse
    /// dentro de una operación sincronizada.
    /// </summary>
    public sealed class ContextoBuddy
    {
        /// <summary>
        /// Mensaje que se muestra al intentar usar el contexto fuera de una operación sincronizada.
        /// </summary>
        public const string MensajeFueraDeOperacion =
            "Los datos de Buddy solo pueden utilizarse dentro de una operación de AccesoBuddy.";

        private static readonly HashSet<Type> tiposDeComponentes = new()
        {
            typeof(UsuarioController),
            typeof(EntrenadorController),
            typeof(RutinaController),
            typeof(AsignacionRutinaController),
            typeof(ClaseController),
            typeof(MetaController),
            typeof(InsigniaController),
            typeof(NotificacionController),
            typeof(VisitaController),
            typeof(MedicionController),
            typeof(RegistroPesoEntrenamientoController),
            typeof(HistorialRutinasController),
            typeof(EstadisticasProgresoController),
            typeof(CuentaController),
            typeof(PagoMensualidadController),
            typeof(CatalogoEjerciciosController),
            typeof(ReporteController),
            typeof(ResumenInicioController),
            typeof(CargaInicialController),
            typeof(ControlAccesoDatos),
            typeof(NotificadorLogros),
            typeof(NotificadorMediciones),
            typeof(NotificadorRutinas),
            typeof(NotificadorPagos)
        };

        private readonly Func<bool> operacionActiva;

        private readonly UsuarioController usuarios;
        private readonly EntrenadorController entrenadores;
        private readonly RutinaController rutinas;
        private readonly AsignacionRutinaController asignaciones;
        private readonly ClaseController clases;
        private readonly MetaController metas;
        private readonly InsigniaController insignias;
        private readonly NotificacionController notificaciones;
        private readonly VisitaController visitas;
        private readonly MedicionController mediciones;
        private readonly RegistroPesoEntrenamientoController registrosPeso;
        private readonly HistorialRutinasController historialRutinas;
        private readonly EstadisticasProgresoController estadisticas;
        private readonly CuentaController cuentas;
        private readonly PagoMensualidadController pagos;
        private readonly CatalogoEjerciciosController catalogoEjercicios;
        private readonly ReporteController reportes;
        private readonly ResumenInicioController resumenInicio;
        private readonly CargaInicialController cargaInicial;
        private readonly ControlAccesoDatos controlAcceso;
        private readonly NotificadorLogros notificadorLogros;
        private readonly NotificadorMediciones notificadorMediciones;
        private readonly NotificadorRutinas notificadorRutinas;
        private readonly NotificadorPagos notificadorPagos;


        /// <summary>
        /// Crea todos los componentes de Buddy sobre la carpeta indicada.
        /// Los datos se cargan en este momento; si algún archivo es inconsistente,
        /// la excepción del controlador correspondiente se propaga sin modificar nada.
        /// </summary>
        /// <param name="carpetaDatos">Carpeta absoluta donde se guardan los archivos JSON.</param>
        /// <param name="operacionActiva">
        /// Indica si quien usa el contexto está dentro de una operación sincronizada.
        /// </param>
        internal ContextoBuddy(string carpetaDatos, Func<bool> operacionActiva)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(carpetaDatos);
            this.operacionActiva = operacionActiva ?? throw new ArgumentNullException(nameof(operacionActiva));

            // Socios, entrenadores y administradores no pueden repetir nombres de usuario:
            // cada uno consulta a los otros dos al registrarse o actualizarse.
            usuarios = new UsuarioController(new UsuarioRepository(carpetaDatos));
            cuentas = new CuentaController(new CuentaAccesoRepository(carpetaDatos), usuarios);
            entrenadores = new EntrenadorController(
                new EntrenadorRepository(carpetaDatos), new CuentasCombinadas(usuarios, cuentas));
            usuarios.ConfigurarCuentasExternas(new CuentasCombinadas(entrenadores, cuentas));
            cuentas.ConfigurarEntrenadores(entrenadores);

            // Todas las búsquedas de usuarios consultan el mismo controlador en memoria.
            Func<int, Usuario?> buscarUsuario = id => usuarios.ObtenerUsuarios().FirstOrDefault(u => u.Id == id);

            // Las rutinas consultan sus asignaciones antes de modificarse o eliminarse.
            rutinas = new RutinaController(new RutinaRepository(carpetaDatos), entrenadores);
            asignaciones = new AsignacionRutinaController(
                new AsignacionRutinaRepository(carpetaDatos), buscarUsuario, entrenadores, rutinas);
            rutinas.ConfigurarAsignaciones(asignaciones);

            clases = new ClaseController(new ClaseRepository(carpetaDatos), entrenadores);
            metas = new MetaController(new MetaRepository(carpetaDatos), buscarUsuario);
            insignias = new InsigniaController(new InsigniaUsuarioRepository(carpetaDatos), metas);
            notificaciones = new NotificacionController(new NotificacionRepository(carpetaDatos));
            visitas = new VisitaController(new VisitaRepository(carpetaDatos), buscarUsuario);
            mediciones = new MedicionController(new MedicionRepository(carpetaDatos), buscarUsuario);
            registrosPeso = new RegistroPesoEntrenamientoController(
                new RegistroPesoEntrenamientoRepository(carpetaDatos), buscarUsuario, rutinas, asignaciones);
            historialRutinas = new HistorialRutinasController(asignaciones, rutinas, entrenadores);
            estadisticas = new EstadisticasProgresoController(mediciones);
            controlAcceso = new ControlAccesoDatos(cuentas, asignaciones);
            pagos = new PagoMensualidadController(new PagoMensualidadRepository(carpetaDatos), buscarUsuario);
            catalogoEjercicios = new CatalogoEjerciciosController(new EjercicioCatalogoRepository(carpetaDatos));
            reportes = new ReporteController(usuarios, cuentas, entrenadores, rutinas, asignaciones, clases, pagos);
            resumenInicio = new ResumenInicioController(
                cuentas, reportes, rutinas, asignaciones, clases, metas, insignias, pagos);
            cargaInicial = new CargaInicialController(cuentas, usuarios, entrenadores, rutinas, catalogoEjercicios);

            notificadorLogros = new NotificadorLogros(metas, insignias, notificaciones);
            notificadorMediciones = new NotificadorMediciones(notificaciones, mediciones);
            notificadorRutinas = new NotificadorRutinas(notificaciones, asignaciones, rutinas);
            notificadorPagos = new NotificadorPagos(notificaciones, pagos);
        }


        /// <summary>Usuarios (socios) del gimnasio.</summary>
        public UsuarioController Usuarios => Verificar(usuarios);

        /// <summary>Entrenadores del gimnasio.</summary>
        public EntrenadorController Entrenadores => Verificar(entrenadores);

        /// <summary>Rutinas de ejercicio.</summary>
        public RutinaController Rutinas => Verificar(rutinas);

        /// <summary>Asignaciones de rutinas a usuarios.</summary>
        public AsignacionRutinaController Asignaciones => Verificar(asignaciones);

        /// <summary>Clases grupales.</summary>
        public ClaseController Clases => Verificar(clases);

        /// <summary>Metas personales.</summary>
        public MetaController Metas => Verificar(metas);

        /// <summary>Insignias obtenidas por los usuarios.</summary>
        public InsigniaController Insignias => Verificar(insignias);

        /// <summary>Notificaciones de los usuarios.</summary>
        public NotificacionController Notificaciones => Verificar(notificaciones);

        /// <summary>Visitas al gimnasio.</summary>
        public VisitaController Visitas => Verificar(visitas);

        /// <summary>Mediciones físicas.</summary>
        public MedicionController Mediciones => Verificar(mediciones);

        /// <summary>Cargas registradas durante los entrenamientos.</summary>
        public RegistroPesoEntrenamientoController RegistrosPeso => Verificar(registrosPeso);

        /// <summary>Historial de rutinas asignadas.</summary>
        public HistorialRutinasController HistorialRutinas => Verificar(historialRutinas);

        /// <summary>Estadísticas de progreso físico.</summary>
        public EstadisticasProgresoController Estadisticas => Verificar(estadisticas);

        /// <summary>Inicio de sesión y cuentas de administradores y socios.</summary>
        public CuentaController Cuentas => Verificar(cuentas);

        /// <summary>Qué socios puede consultar cada sesión.</summary>
        public ControlAccesoDatos ControlAcceso => Verificar(controlAcceso);

        /// <summary>Pagos de mensualidades, facturas y situación de los socios.</summary>
        public PagoMensualidadController Pagos => Verificar(pagos);

        /// <summary>Catálogo de ejercicios que se seleccionan en las rutinas.</summary>
        public CatalogoEjerciciosController CatalogoEjercicios => Verificar(catalogoEjercicios);

        /// <summary>Reportes administrativos de solo lectura.</summary>
        public ReporteController Reportes => Verificar(reportes);

        /// <summary>Indicadores de la pantalla de inicio de cada rol, de solo lectura.</summary>
        public ResumenInicioController ResumenInicio => Verificar(resumenInicio);

        /// <summary>Carga inicial de socios y entrenadores desde archivos CSV.</summary>
        public CargaInicialController CargaInicial => Verificar(cargaInicial);

        /// <summary>Actualiza metas y genera las insignias y notificaciones de logros.</summary>
        public NotificadorLogros NotificadorLogros => Verificar(notificadorLogros);

        /// <summary>Registra mediciones y genera su notificación.</summary>
        public NotificadorMediciones NotificadorMediciones => Verificar(notificadorMediciones);

        /// <summary>Asigna rutinas y genera su notificación.</summary>
        public NotificadorRutinas NotificadorRutinas => Verificar(notificadorRutinas);

        /// <summary>Registra pagos y genera las notificaciones de mensualidades.</summary>
        public NotificadorPagos NotificadorPagos => Verificar(notificadorPagos);


        /// <summary>
        /// Obtiene los nombres de los módulos cuyos datos se recuperaron desde la copia de respaldo.
        /// Mientras un módulo esté en esa situación, sus datos se pueden consultar pero no modificar.
        /// Los usuarios y las clases no informan este estado.
        /// </summary>
        /// <returns>Una nueva lista de solo lectura; vacía si ningún módulo se recuperó del respaldo.</returns>
        public IReadOnlyList<string> ObtenerModulosRecuperados()
        {
            Verificar(this);

            var modulos = new List<(string Nombre, bool Recuperado)>
            {
                ("Entrenadores", entrenadores.DatosRecuperadosDelRespaldo),
                ("Rutinas", rutinas.DatosRecuperadosDelRespaldo),
                ("Asignaciones de rutinas", asignaciones.DatosRecuperadosDelRespaldo),
                ("Metas", metas.DatosRecuperadosDelRespaldo),
                ("Insignias", insignias.DatosRecuperadosDelRespaldo),
                ("Notificaciones", notificaciones.DatosRecuperadosDelRespaldo),
                ("Visitas", visitas.DatosRecuperadosDelRespaldo),
                ("Mediciones", mediciones.DatosRecuperadosDelRespaldo),
                ("Cargas de entrenamiento", registrosPeso.DatosRecuperadosDelRespaldo),
                ("Cuentas de acceso", cuentas.DatosRecuperadosDelRespaldo),
                ("Mensualidades", pagos.DatosRecuperadosDelRespaldo),
                ("Catálogo de ejercicios", catalogoEjercicios.DatosRecuperadosDelRespaldo)
            };

            return modulos.Where(m => m.Recuperado).Select(m => m.Nombre).ToList().AsReadOnly();
        }


        /// <summary>
        /// Indica si el tipo corresponde a uno de los controladores o notificadores del contexto.
        /// </summary>
        internal static bool EsComponente(Type tipo) => tiposDeComponentes.Contains(tipo);


        private T Verificar<T>(T componente)
        {
            if (!operacionActiva())
                throw new InvalidOperationException(MensajeFueraDeOperacion);

            return componente;
        }
    }
}
