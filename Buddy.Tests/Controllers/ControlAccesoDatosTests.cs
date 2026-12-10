using Buddy.Controllers;
using Buddy.Models;
using Buddy.Servicios;
using Buddy.Tests.Infraestructura;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="ControlAccesoDatos"/>: el administrador accede a todos los socios,
/// cada socio solo a sus datos y cada entrenador solo a los socios a los que asignó rutinas.
/// Una cuenta desactivada pierde el acceso aunque su sesión siga abierta.
/// </summary>
[TestClass]
public sealed class ControlAccesoDatosTests : PruebaConDatosTemporales
{
    private const string Clave = "ClaveBuddy1";
    private static readonly SesionIniciada SesionAdministrador = new(1, RolAcceso.Administrador, "admin");

    // Socios 1 y 2, entrenadores 1 y 2 activos, y una rutina asignada por el entrenador 1 al socio 1.
    // El administrador y el socio 1 tienen cuenta de acceso.
    private ContextoBuddy CrearContexto()
    {
        DatosFicticios.UsuariosRegistrados(Carpeta);
        DatosFicticios.GuardarEntrenadores(Carpeta,
            DatosFicticios.EntrenadorFicticio(1), DatosFicticios.EntrenadorFicticio(2));
        DatosFicticios.GuardarAsignaciones(Carpeta,
            DatosFicticios.Asignacion(1, 1, DateTime.Today.AddDays(-10), DateTime.Today.AddDays(20)));

        var contexto = new ContextoBuddy(Carpeta, () => true);
        contexto.Cuentas.CrearAdministradorInicial("admin", Clave, Clave);
        contexto.Cuentas.CrearCuentaUsuario(SesionAdministrador, 1, Clave, Clave);
        return contexto;
    }

    [TestMethod]
    [DataRow(RolAcceso.Administrador, 1, 1, true)]
    [DataRow(RolAcceso.Administrador, 1, 2, true)]
    [DataRow(RolAcceso.Usuario, 1, 1, true)]
    [DataRow(RolAcceso.Usuario, 1, 2, false)]
    [DataRow(RolAcceso.Entrenador, 1, 1, true)]
    [DataRow(RolAcceso.Entrenador, 1, 2, false)]
    [DataRow(RolAcceso.Entrenador, 2, 1, false)]
    [DataRow(RolAcceso.Administrador, 1, 0, false)]
    public void PuedeAccederAUsuario_AplicaLasReglasDeCadaRol(RolAcceso rol, int idPersona, int idUsuario, bool esperado)
    {
        // Arrange
        ContextoBuddy contexto = CrearContexto();
        var sesion = new SesionIniciada(idPersona, rol, "Sesión");

        // Act
        bool permitido = contexto.ControlAcceso.PuedeAccederAUsuario(sesion, idUsuario);

        // Assert
        Assert.AreEqual(esperado, permitido);
    }

    [TestMethod]
    public void VerificarAccesoAUsuario_SinPermiso_LanzaUnauthorizedAccessException()
    {
        // Arrange
        ContextoBuddy contexto = CrearContexto();
        var socio = new SesionIniciada(1, RolAcceso.Usuario, "Socio");

        // Act
        contexto.ControlAcceso.VerificarAccesoAUsuario(socio, 1);
        var error = Assert.ThrowsExactly<UnauthorizedAccessException>(
            () => contexto.ControlAcceso.VerificarAccesoAUsuario(socio, 2));

        // Assert
        Assert.AreEqual(CuentaController.MensajeSinPermiso, error.Message);
    }

    [TestMethod]
    public void CuentaDesactivada_PierdeElAccesoAunqueTengaLaSesionAbierta()
    {
        // Arrange
        ContextoBuddy contexto = CrearContexto();
        var socio = new SesionIniciada(1, RolAcceso.Usuario, "Socio");

        // Act
        contexto.Cuentas.DesactivarCuentaUsuario(SesionAdministrador, 1);

        // Assert
        Assert.IsFalse(contexto.ControlAcceso.PuedeAccederAUsuario(socio, 1));
        Assert.ThrowsExactly<UnauthorizedAccessException>(() => contexto.ControlAcceso.VerificarAccesoAUsuario(socio, 1));
    }
}
