using Buddy.Controllers;
using Buddy.Servicios;

namespace Buddy.Web.Seguimiento;

/// <summary>
/// Recupera lo que quedó pendiente de un socio antes de consultar sus metas, insignias o notificaciones:
/// las notificaciones de rutinas, mediciones, logros y mensualidades, y las insignias por logros e incumplimiento.
/// Solo coordina a los notificadores de Buddy.Core, que no duplican insignias ni notificaciones,
/// por lo que puede ejecutarse todas las veces que se abra una página.
/// </summary>
/// <remarks>
/// Debe llamarse dentro de una operación de <see cref="AccesoBuddy"/>. Los datos recuperados desde
/// un respaldo no admiten escritura, por lo que se consultan antes de cada paso en lugar de provocar
/// excepciones; lo que no pueda procesarse se informa como pendiente y se recupera más adelante.
/// </remarks>
public static class SincronizacionSeguimiento
{
    /// <summary>Aviso que se muestra cuando algo no pudo procesarse.</summary>
    public const string AvisoPendientes =
        "Algunas notificaciones o insignias del socio quedaron pendientes porque hay datos recuperados " +
        "desde una copia de respaldo o no se pudieron guardar. Se generarán más adelante.";

    /// <summary>Aviso que se muestra cuando no pudieron generarse las notificaciones de mensualidades.</summary>
    public const string AvisoPagosPendientes =
        "Las notificaciones de mensualidades quedaron pendientes porque hay datos recuperados " +
        "desde una copia de respaldo. Se generarán más adelante.";

    /// <summary>
    /// Comprueba que la sesión pueda acceder al socio y procesa sus notificaciones e insignias pendientes.
    /// </summary>
    /// <param name="contexto">Contexto de la operación de <see cref="AccesoBuddy"/> en curso.</param>
    /// <param name="sesion">Sesión de la persona que consulta.</param>
    /// <param name="idSocio">Socio cuyos datos se sincronizan.</param>
    /// <returns>true si algo quedó pendiente; false si no quedó nada pendiente.</returns>
    /// <exception cref="UnauthorizedAccessException">La sesión no puede acceder a ese socio.</exception>
    public static bool Sincronizar(ContextoBuddy contexto, SesionIniciada sesion, int idSocio)
    {
        contexto.ControlAcceso.VerificarAccesoAUsuario(sesion, idSocio);
        bool notificacionesBloqueadas = contexto.Notificaciones.DatosRecuperadosDelRespaldo;
        bool medicionesBloqueadas = contexto.Mediciones.DatosRecuperadosDelRespaldo;
        bool insigniasBloqueadas = contexto.Metas.DatosRecuperadosDelRespaldo || contexto.Insignias.DatosRecuperadosDelRespaldo;
        if (!notificacionesBloqueadas)
        {
            contexto.NotificadorRutinas.SincronizarNotificaciones(idSocio);
            if (!medicionesBloqueadas)
                contexto.NotificadorMediciones.SincronizarNotificaciones(idSocio);
        }
        // NotificadorLogros consulta por sí mismo los respaldos de metas, insignias y notificaciones.
        ResultadoLogros logros = contexto.NotificadorLogros.SincronizarNotificaciones(idSocio);
        bool pagosPendientes = SincronizarPagos(contexto, idSocio);
        // Las insignias por incumplimiento no generan notificaciones (decisión S).
        if (!insigniasBloqueadas)
            contexto.Insignias.EvaluarInsigniasIncumplimiento(idSocio);
        return notificacionesBloqueadas || medicionesBloqueadas || insigniasBloqueadas ||
               pagosPendientes || logros.InsigniasPendientes || logros.NotificacionesPendientes;
    }

    /// <summary>
    /// Genera las notificaciones de pagos y vencimientos que falten. La usan <see cref="AvisosVencimiento"/>,
    /// al iniciar Buddy.Web y cada hora, y las páginas que muestran avisos, que comprueban antes los permisos.
    /// </summary>
    /// <param name="contexto">Contexto de la operación de <see cref="AccesoBuddy"/> en curso.</param>
    /// <param name="idSocio">Socio que se sincroniza, o null para todos.</param>
    /// <returns>true si las notificaciones quedaron pendientes por datos recuperados desde un respaldo.</returns>
    public static bool SincronizarPagos(ContextoBuddy contexto, int? idSocio)
    {
        if (contexto.Notificaciones.DatosRecuperadosDelRespaldo || contexto.Pagos.DatosRecuperadosDelRespaldo)
            return true;
        contexto.NotificadorPagos.SincronizarNotificaciones(idSocio);
        return false;
    }
}
