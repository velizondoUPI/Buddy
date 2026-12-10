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
    /// <summary>Mensaje que se muestra cuando falla algo que no es una validación.</summary>
    protected const string MensajeErrorGeneral =
        "No fue posible completar la operación. El detalle quedó registrado en el servidor.";

    [Inject]
    protected AccesoBuddy Acceso { get; set; } = default!;

    [Inject]
    private ILogger<PaginaBuddy> Registro { get; set; } = default!;

    [CascadingParameter]
    private Task<AuthenticationState> EstadoAutenticacion { get; set; } = default!;

    /// <summary>Sesión de la persona que usa la página.</summary>
    protected SesionIniciada Sesion { get; private set; } = default!;

    /// <summary>Último mensaje de error (validación o permiso).</summary>
    protected string? MensajeError { get; set; }

    /// <summary>Último mensaje de operación exitosa.</summary>
    protected string? MensajeExito { get; set; }

    /// <summary>Política de <see cref="PoliticasAcceso"/> que protege la página y sus operaciones.</summary>
    protected abstract string Politica { get; }


    protected override async Task OnInitializedAsync()
    {
        AuthenticationState estado = await EstadoAutenticacion;
        Sesion = SesionClaims.ObtenerSesion(estado.User)
            ?? throw new InvalidOperationException("La página requiere una sesión iniciada.");

        await CargarAsync();
    }


    /// <summary>Carga los datos iniciales de la página.</summary>
    protected virtual Task CargarAsync() => Task.CompletedTask;


    /// <summary>
    /// Ejecuta una operación que modifica datos.
    /// </summary>
    /// <returns>true si se completó; false si se mostró un mensaje de error.</returns>
    protected async Task<bool> EjecutarAsync(Action<ContextoBuddy> operacion, string? mensajeExito = null)
    {
        LimpiarMensajes();
        bool completada = await IntentarAsync(contexto => { operacion(contexto); return true; });

        if (completada)
            MensajeExito = mensajeExito;

        return completada;
    }


    /// <summary>
    /// Ejecuta una consulta. No borra los mensajes, para conservar el resultado de la operación anterior.
    /// </summary>
    /// <returns>El resultado, o el valor predeterminado si se mostró un mensaje de error.</returns>
    protected async Task<T?> ConsultarAsync<T>(Func<ContextoBuddy, T> consulta) =>
        await IntentarAsync(consulta);


    /// <summary>Borra los mensajes de la operación anterior.</summary>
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


    // La política se vuelve a comprobar en cada operación, no solo al abrir la página.
    private void VerificarPermiso(ContextoBuddy contexto)
    {
        if (!contexto.Cuentas.EstaActiva(Sesion) || !PoliticasAcceso.Permite(Politica, Sesion.Rol))
            throw new UnauthorizedAccessException(CuentaController.MensajeSinPermiso);
    }


    // Los mensajes de validación de Buddy.Core están pensados para mostrarse en pantalla.
    // Un acceso denegado por un archivo (UnauthorizedAccessException del sistema) no se muestra,
    // porque puede incluir rutas.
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
