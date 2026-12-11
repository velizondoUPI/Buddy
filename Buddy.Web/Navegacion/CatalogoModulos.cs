using Buddy.Models;
using Buddy.Servicios;

namespace Buddy.Web.Navegacion;

/// <summary>
/// Módulo funcional de Buddy.Web.
/// </summary>
/// <param name="Titulo">Nombre visible en el menú.</param>
/// <param name="Descripcion">Qué permitirá hacer el módulo.</param>
/// <param name="Ruta">Ruta prevista para su página.</param>
/// <param name="Politica">Política de <see cref="PoliticasAcceso"/> que decide qué roles lo ven.</param>
/// <param name="Disponible">
/// Solo es true cuando la página existe y está terminada. Mientras sea false,
/// el menú lo muestra como próximo y no enlaza a ninguna página.
/// </param>
public sealed record ModuloBuddy(string Titulo, string Descripcion, string Ruta, string Politica, bool Disponible = false);

/// <summary>
/// Grupo de módulos relacionados del menú lateral.
/// </summary>
public sealed record AreaBuddy(string Titulo, IReadOnlyList<ModuloBuddy> Modulos);

/// <summary>
/// Fuente única de la navegación: el menú lateral y la página de inicio se generan a partir de ella,
/// mostrando a cada rol solo los módulos que permite su política.
/// Para habilitar un módulo, se crea su página y se marca como disponible.
/// </summary>
public static class CatalogoModulos
{
    /// <summary>
    /// Áreas del sistema con sus módulos, en el orden en que aparecen en el menú.
    /// </summary>
    public static IReadOnlyList<AreaBuddy> Areas { get; } =
    [
        new("Socios",
        [
            new("Usuarios", "Registro y actualización de los socios del gimnasio.", "socios/usuarios", PoliticasAcceso.GestionGimnasio, Disponible: true),
            new("Visitas", "Control de entradas y salidas del gimnasio.", "socios/visitas", PoliticasAcceso.GestionGimnasio, Disponible: true),
            new("Mediciones físicas", "Peso, estatura, perímetros y porcentaje de grasa.", "socios/mediciones", PoliticasAcceso.Seguimiento, Disponible: true),
            new("Metas personales", "Objetivos de cada socio y su avance.", "socios/metas", PoliticasAcceso.Seguimiento, Disponible: true)
        ]),
        new("Equipo y clases",
        [
            new("Entrenadores", "Registro y datos de los entrenadores.", "equipo/entrenadores", PoliticasAcceso.GestionGimnasio, Disponible: true),
            new("Clases grupales", "Horarios, cupos e instructores de las clases.", "equipo/clases", PoliticasAcceso.GestionGimnasio, Disponible: true)
        ]),
        new("Entrenamiento",
        [
            new("Catálogo de ejercicios", "Ejercicios que se pueden elegir en las rutinas.", "entrenamiento/ejercicios", PoliticasAcceso.GestionGimnasio, Disponible: true),
            new("Rutinas", "Creación y modificación de rutinas de ejercicio.", "entrenamiento/rutinas", PoliticasAcceso.Entrenamiento, Disponible: true),
            new("Asignación de rutinas", "Rutinas asignadas a cada socio y su vigencia.", "entrenamiento/asignaciones", PoliticasAcceso.Entrenamiento, Disponible: true),
            new("Cargas de entrenamiento", "Peso, series y repeticiones por ejercicio.", "entrenamiento/cargas", PoliticasAcceso.Seguimiento, Disponible: true),
            new("Historial de rutinas", "Rutinas asignadas anteriormente a cada socio.", "entrenamiento/historial", PoliticasAcceso.Seguimiento, Disponible: true)
        ]),
        new("Seguimiento",
        [
            new("Estadísticas de progreso", "Evolución de las mediciones físicas.", "seguimiento/estadisticas", PoliticasAcceso.Seguimiento, Disponible: true),
            new("Insignias", "Logros obtenidos al cumplir metas.", "seguimiento/insignias", PoliticasAcceso.Seguimiento, Disponible: true),
            new("Notificaciones", "Avisos generados para cada socio.", "seguimiento/notificaciones", PoliticasAcceso.Seguimiento, Disponible: true)
        ]),
        new("Pagos",
        [
            new("Control de mensualidades", "Registro de pagos y situación de cada socio.", "pagos/mensualidades", PoliticasAcceso.GestionGimnasio, Disponible: true),
            new("Historial de pagos", "Pagos realizados por cada socio y sus facturas.", "pagos/historial", PoliticasAcceso.ConsultaPagos, Disponible: true)
        ]),
        new("Reportes",
        [
            new("Reporte financiero", "Ingresos por período y situación de las mensualidades.", "reportes/financiero", PoliticasAcceso.GestionGimnasio, Disponible: true),
            new("Reporte operativo", "Socios, entrenadores, rutinas y clases según su estado.", "reportes/operativo", PoliticasAcceso.GestionGimnasio, Disponible: true)
        ])
    ];

    /// <summary>
    /// Áreas con los módulos que puede ver un rol. Las áreas sin módulos permitidos no se incluyen.
    /// </summary>
    public static IReadOnlyList<AreaBuddy> AreasPara(RolAcceso rol) =>
        Areas.Select(a => a with { Modulos = a.Modulos.Where(m => PoliticasAcceso.Permite(m.Politica, rol)).ToList() })
            .Where(a => a.Modulos.Count > 0)
            .ToList();

    /// <summary>
    /// Cantidad total de módulos.
    /// </summary>
    public static int TotalModulos => Areas.Sum(a => a.Modulos.Count);

    /// <summary>
    /// Cantidad de módulos ya disponibles.
    /// </summary>
    public static int ModulosDisponibles => Areas.Sum(a => a.Modulos.Count(m => m.Disponible));
}
