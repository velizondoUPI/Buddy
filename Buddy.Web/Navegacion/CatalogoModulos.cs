namespace Buddy.Web.Navegacion;

/// <summary>
/// Módulo funcional de Buddy.Web.
/// </summary>
/// <param name="Titulo">Nombre visible en el menú.</param>
/// <param name="Descripcion">Qué permitirá hacer el módulo.</param>
/// <param name="Ruta">Ruta prevista para su página.</param>
/// <param name="Disponible">
/// Solo es true cuando la página existe y está terminada. Mientras sea false,
/// el menú lo muestra como próximo y no enlaza a ninguna página.
/// </param>
public sealed record ModuloBuddy(string Titulo, string Descripcion, string Ruta, bool Disponible = false);

/// <summary>
/// Grupo de módulos relacionados del menú lateral.
/// </summary>
public sealed record AreaBuddy(string Titulo, IReadOnlyList<ModuloBuddy> Modulos);

/// <summary>
/// Fuente única de la navegación: el menú lateral y la página de inicio se generan a partir de ella.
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
            new("Usuarios", "Registro y actualización de los socios del gimnasio.", "socios/usuarios"),
            new("Visitas", "Control de entradas y salidas del gimnasio.", "socios/visitas"),
            new("Mediciones físicas", "Peso, estatura, perímetros y porcentaje de grasa.", "socios/mediciones"),
            new("Metas personales", "Objetivos de cada socio y su avance.", "socios/metas")
        ]),
        new("Equipo y clases",
        [
            new("Entrenadores", "Registro y datos de los entrenadores.", "equipo/entrenadores"),
            new("Clases grupales", "Horarios, cupos e instructores de las clases.", "equipo/clases")
        ]),
        new("Entrenamiento",
        [
            new("Rutinas", "Creación y modificación de rutinas de ejercicio.", "entrenamiento/rutinas"),
            new("Asignación de rutinas", "Rutinas asignadas a cada socio y su vigencia.", "entrenamiento/asignaciones"),
            new("Cargas de entrenamiento", "Peso, series y repeticiones por ejercicio.", "entrenamiento/cargas"),
            new("Historial de rutinas", "Rutinas asignadas anteriormente a cada socio.", "entrenamiento/historial")
        ]),
        new("Seguimiento",
        [
            new("Estadísticas de progreso", "Evolución de las mediciones físicas.", "seguimiento/estadisticas"),
            new("Insignias", "Logros obtenidos al cumplir metas.", "seguimiento/insignias"),
            new("Notificaciones", "Avisos generados para cada socio.", "seguimiento/notificaciones")
        ])
    ];

    /// <summary>
    /// Cantidad total de módulos.
    /// </summary>
    public static int TotalModulos => Areas.Sum(a => a.Modulos.Count);

    /// <summary>
    /// Cantidad de módulos ya disponibles.
    /// </summary>
    public static int ModulosDisponibles => Areas.Sum(a => a.Modulos.Count(m => m.Disponible));
}
