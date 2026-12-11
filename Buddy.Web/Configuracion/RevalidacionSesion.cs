using Buddy.Servicios;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;

namespace Buddy.Web.Configuracion;

/// <summary>
/// En Blazor Server, una pestaña abierta mantiene la sesión sin hacer nuevas solicitudes HTTP.
/// Esta clase comprueba cada minuto que la cuenta siga activa; si se desactivó, la sesión
/// se cierra y la página redirige al inicio de sesión.
/// </summary>
internal sealed class RevalidacionSesion(ILoggerFactory registro, AccesoBuddy acceso)
    : RevalidatingServerAuthenticationStateProvider(registro)
{
    protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(1);

    protected override async Task<bool> ValidateAuthenticationStateAsync(
        AuthenticationState authenticationState, CancellationToken cancellationToken) =>
        authenticationState.User.Identity?.IsAuthenticated != true ||
        await AutenticacionBuddy.SesionSigueActivaAsync(acceso, authenticationState.User, cancellationToken);
}
