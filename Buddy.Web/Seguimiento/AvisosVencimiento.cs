using Buddy.Servicios;

namespace Buddy.Web.Seguimiento;

/// <summary>
/// Genera los avisos de vencimiento de las mensualidades sin que nadie tenga que abrir una página:
/// revisa a todos los socios al iniciar Buddy.Web y después cada hora.
/// </summary>
/// <remarks>
/// Reutiliza <see cref="SincronizacionSeguimiento.SincronizarPagos"/> dentro de <see cref="AccesoBuddy"/>,
/// por lo que espera su turno como cualquier página y no repite los avisos ya generados.
/// Limitación: con el servidor apagado no se generan avisos. Los que falten se crean al volver a iniciarlo
/// y, si la mensualidad venció mientras tanto, se genera directamente el aviso de mensualidad vencida.
/// </remarks>
internal sealed class AvisosVencimiento(AccesoBuddy acceso, ILogger<AvisosVencimiento> registro) : BackgroundService
{
    private static readonly TimeSpan intervalo = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer temporizador = new(intervalo);

        try
        {
            do
            {
                await RevisarAsync(stoppingToken);
            }
            while (await temporizador.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            registro.LogInformation("La revisión de mensualidades terminó porque Buddy.Web se está cerrando.");
        }
    }

    // Un error se registra y se reintenta en la siguiente revisión; no debe detener el servidor.
    private async Task RevisarAsync(CancellationToken cancelacion)
    {
        try
        {
            bool pendientes = await acceso.EjecutarAsync(
                contexto => SincronizacionSeguimiento.SincronizarPagos(contexto, idSocio: null), cancelacion);

            if (pendientes)
                registro.LogWarning("Los avisos de mensualidades quedaron pendientes: hay datos recuperados desde un respaldo.");
            else
                registro.LogInformation("Se revisaron los vencimientos de las mensualidades.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            registro.LogError(ex, "No se pudieron revisar los vencimientos. Se intentará de nuevo en una hora.");
        }
    }
}
