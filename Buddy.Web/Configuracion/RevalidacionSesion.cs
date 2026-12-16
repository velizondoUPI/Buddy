using Buddy.Servicios;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;

namespace Buddy.Web.Configuracion;

internal sealed class RevalidacionSesion(ILoggerFactory registro, AccesoBuddy acceso)
    : RevalidatingServerAuthenticationStateProvider(registro)
{
    protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(1);

    protected override async Task<bool> ValidateAuthenticationStateAsync(
        AuthenticationState authenticationState, CancellationToken cancellationToken) =>
        authenticationState.User.Identity?.IsAuthenticated != true ||
        await AutenticacionBuddy.SesionSigueActivaAsync(acceso, authenticationState.User, cancellationToken);
}
