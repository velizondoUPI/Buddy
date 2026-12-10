using System.Security.Claims;
using Buddy.Controllers;
using Buddy.Servicios;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;

namespace Buddy.Web.Configuracion;

/// <summary>
/// Inicio de sesión con cookie, políticas por rol y cierre de sesión.
/// Usa solo lo que incluye ASP.NET Core: sin Identity, sin base de datos y sin paquetes adicionales.
/// </summary>
public static class AutenticacionBuddy
{
    /// <summary>Página de inicio de sesión.</summary>
    public const string RutaInicioSesion = "/iniciar-sesion";

    /// <summary>Página que se muestra cuando el rol no tiene permiso.</summary>
    public const string RutaAccesoDenegado = "/acceso-denegado";

    /// <summary>Dirección a la que el formulario de cierre de sesión envía su POST.</summary>
    public const string RutaCerrarSesion = "/cerrar-sesion";

    private static readonly TimeSpan duracionSesion = TimeSpan.FromHours(8);


    /// <summary>
    /// Registra la cookie de sesión, las tres políticas de acceso y la revalidación de las sesiones abiertas.
    /// </summary>
    public static WebApplicationBuilder AgregarAutenticacionBuddy(this WebApplicationBuilder builder)
    {
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(ConfigurarCookie);

        builder.Services.AddAuthorization(RegistrarPoliticas);
        builder.Services.AddCascadingAuthenticationState();
        builder.Services.AddScoped<AuthenticationStateProvider, RevalidacionSesion>();

        return builder;
    }


    /// <summary>
    /// Registra el cierre de sesión. Solo acepta el formulario de Buddy (con su token antifalsificación).
    /// </summary>
    public static void MapearCierreSesion(this WebApplication app) =>
        app.MapPost(RutaCerrarSesion, CerrarSesionAsync);


    /// <summary>
    /// Indica si el usuario autenticado sigue teniendo una cuenta activa.
    /// </summary>
    internal static async Task<bool> SesionSigueActivaAsync(
        AccesoBuddy acceso, ClaimsPrincipal usuario, CancellationToken cancelacion = default)
    {
        SesionIniciada? sesion = SesionClaims.ObtenerSesion(usuario);

        return sesion != null && await acceso.EjecutarAsync(c => c.Cuentas.EstaActiva(sesion), cancelacion);
    }


    private static void ConfigurarCookie(CookieAuthenticationOptions opciones)
    {
        opciones.LoginPath = RutaInicioSesion;
        opciones.AccessDeniedPath = RutaAccesoDenegado;
        opciones.ExpireTimeSpan = duracionSesion;
        opciones.SlidingExpiration = true;
        opciones.Cookie.Name = "Buddy.Sesion";
        opciones.Cookie.HttpOnly = true;
        opciones.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        opciones.Cookie.SameSite = SameSiteMode.Lax;
        opciones.Events.OnValidatePrincipal = ValidarSesionAsync;
    }


    private static void RegistrarPoliticas(AuthorizationOptions opciones)
    {
        foreach (string politica in PoliticasAcceso.Nombres)
        {
            string[] roles = PoliticasAcceso.RolesDe(politica).Select(r => r.ToString()).ToArray();
            opciones.AddPolicy(politica, requisitos => requisitos.RequireRole(roles));
        }
    }


    // En cada solicitud HTTP: si la cuenta se desactivó, la cookie deja de servir.
    private static async Task ValidarSesionAsync(CookieValidatePrincipalContext contexto)
    {
        AccesoBuddy acceso = contexto.HttpContext.RequestServices.GetRequiredService<AccesoBuddy>();

        if (contexto.Principal == null || !await SesionSigueActivaAsync(acceso, contexto.Principal))
        {
            contexto.RejectPrincipal();
            await contexto.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }


    private static async Task<IResult> CerrarSesionAsync(HttpContext http, IAntiforgery antiforgery)
    {
        if (!await antiforgery.IsRequestValidAsync(http))
            return Results.BadRequest();

        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Results.LocalRedirect("~" + RutaInicioSesion);
    }
}
