using Buddy.Servicios;

namespace Buddy.Web.Seguimiento;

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
