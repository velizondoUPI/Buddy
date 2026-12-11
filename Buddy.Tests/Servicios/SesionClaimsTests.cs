using System.Security.Claims;
using Buddy.Controllers;
using Buddy.Models;
using Buddy.Servicios;

namespace Buddy.Tests.Servicios;

/// <summary>
/// Pruebas de <see cref="SesionClaims"/>: la sesión se guarda en la cookie con el rol, el ID
/// de la persona y la versión de sesión, y se rechazan los datos incompletos o alterados.
/// </summary>
[TestClass]
public sealed class SesionClaimsTests
{
    private const string Esquema = "Cookies";

    [TestMethod]
    [DataRow(RolAcceso.Administrador)]
    [DataRow(RolAcceso.Entrenador)]
    [DataRow(RolAcceso.Usuario)]
    public void CrearPrincipalYObtenerSesion_ConservanRolIdNombreYVersion(RolAcceso rol)
    {
        // Arrange
        var sesion = new SesionIniciada(7, rol, "Persona Ficticia", 3);

        // Act
        ClaimsPrincipal principal = SesionClaims.CrearPrincipal(sesion, Esquema);

        // Assert
        Assert.AreEqual(sesion, SesionClaims.ObtenerSesion(principal));
        Assert.IsTrue(principal.IsInRole(rol.ToString()));
    }

    [TestMethod]
    [DataRow("7", "Invitado")]
    [DataRow("7", "")]
    [DataRow("0", "Usuario")]
    [DataRow("-3", "Usuario")]
    [DataRow("siete", "Usuario")]
    [DataRow("7", "99")]
    public void ObtenerSesion_DatosInvalidos_DevuelveNull(string id, string rol)
    {
        // Arrange
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, id),
            new Claim(ClaimTypes.Role, rol),
            new Claim(ClaimTypes.Name, "Persona")
        ], Esquema));

        // Act y Assert
        Assert.IsNull(SesionClaims.ObtenerSesion(principal));
    }

    [TestMethod]
    [DataRow(null, 0)]
    [DataRow("2", 2)]
    [DataRow("-1", null)]
    [DataRow("dos", null)]
    public void ObtenerSesion_VersionAusenteOInvalida_UsaCeroORechazaLaSesion(string? version, int? esperada)
    {
        // Arrange: las cookies anteriores a este dato no incluyen la versión.
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, "7"),
            new(ClaimTypes.Role, nameof(RolAcceso.Usuario)),
            new(ClaimTypes.Name, "Persona")
        ];
        if (version != null)
            claims.Add(new Claim("Buddy.VersionSesion", version));

        // Act y Assert
        Assert.AreEqual(esperada, SesionClaims.ObtenerSesion(new ClaimsPrincipal(new ClaimsIdentity(claims, Esquema)))?.Version);
    }

    [TestMethod]
    public void ObtenerSesion_UsuarioSinAutenticar_DevuelveNull()
    {
        // Act y Assert
        Assert.IsNull(SesionClaims.ObtenerSesion(null));
        Assert.IsNull(SesionClaims.ObtenerSesion(new ClaimsPrincipal(new ClaimsIdentity())));
    }
}
