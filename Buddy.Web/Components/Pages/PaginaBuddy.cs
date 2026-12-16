using Buddy.Controllers;
using Buddy.Servicios;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace Buddy.Web.Components.Pages;

/// <summary>
/// Base de las páginas de los módulos. Hace tres cosas:
/// <list type="bullet">
/// <item>Obtiene la sesión de la persona que usa la página.</item>
/// <item>Ejecuta cada operación con <see cref="AccesoBuddy"/>, comprobando antes que la cuenta siga
/// activa y que su rol tenga permiso para el módulo.</item>
/// <item>Muestra los mensajes de validación de Buddy.Core; los errores técnicos se registran
/// y la página muestra un mensaje general, sin detalles internos.</item>
/// </list>
/// </summary>
public abstract class PaginaBuddy : ComponentBase
{
    protected const string MensajeErrorGeneral =
        "No fue posible completar la operación. El detalle quedó registrado en el servidor.";

    [Inject]
    protected AccesoBuddy Acceso { get; set; } = default!;

    [Inject]
    private ILogger<PaginaBuddy> Registro { get; set; } = default!;

    [CascadingParameter]
    private Task<AuthenticationState> EstadoAutenticacion { get; set; } = default!;

    protected SesionIniciada Sesion { get; private set; } = default!;

    protected string? MensajeError { get; set; }

    protected string? MensajeExito { get; set; }

    protected abstract string Politica { get; }


    protected override async Task OnInitializedAsync()
    {
        AuthenticationState estado = await EstadoAutenticacion;
        Sesion = SesionClaims.ObtenerSesion(estado.User)
            ?? throw new InvalidOperationException("La página requiere una sesión iniciada.");

        await CargarAsync();
    }


    protected virtual Task CargarAsync() => Task.CompletedTask;


    protected async Task<bool> EjecutarAsync(Action<ContextoBuddy> operacion, string? mensajeExito = null)
    {
        LimpiarMensajes();
        bool completada = await IntentarAsync(contexto => { operacion(contexto); return true; });

        if (completada)
            MensajeExito = mensajeExito;

        return completada;
    }


    protected async Task<T?> ConsultarAsync<T>(Func<ContextoBuddy, T> consulta) =>
        await IntentarAsync(consulta);


    protected void LimpiarMensajes()
    {
        MensajeError = null;
        MensajeExito = null;
    }


    private async Task<T?> IntentarAsync<T>(Func<ContextoBuddy, T> operacion)
    {
        try
        {
            return await Acceso.EjecutarAsync(contexto =>
            {
                VerificarPermiso(contexto);
                return operacion(contexto);
            });
        }
        catch (Exception ex) when (EsMensajeParaLaPersona(ex))
        {
            MensajeError = ex.Message;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException
                                       or ArgumentNullException)
        {
            Registro.LogError(ex, "Falló una operación de Buddy.Web.");
            MensajeError = MensajeErrorGeneral;
        }

        return default;
    }


    private void VerificarPermiso(ContextoBuddy contexto)
    {
        if (!contexto.Cuentas.EstaActiva(Sesion) || !PoliticasAcceso.Permite(Politica, Sesion.Rol))
            throw new UnauthorizedAccessException(CuentaController.MensajeSinPermiso);
    }


    private static bool EsMensajeParaLaPersona(Exception ex) => ex switch
    {
        ArgumentNullException => false,
        ArgumentException => true,
        UnauthorizedAccessException => ex.Message == CuentaController.MensajeSinPermiso,
        InvalidOperationException => ex.Message != AccesoBuddy.MensajeOperacionAnidada &&
                                     ex.Message != AccesoBuddy.MensajeResultadoNoPermitido,
        _ => false
    };
}
