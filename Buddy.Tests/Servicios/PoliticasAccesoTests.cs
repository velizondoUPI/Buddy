using Buddy.Models;
using Buddy.Servicios;

namespace Buddy.Tests.Servicios;

/// <summary>
/// Pruebas de <see cref="PoliticasAcceso"/>: qué roles entran a cada grupo de módulos.
/// </summary>
[TestClass]
public sealed class PoliticasAccesoTests
{
    [TestMethod]
    [DataRow(PoliticasAcceso.GestionGimnasio, RolAcceso.Administrador, true)]
    [DataRow(PoliticasAcceso.GestionGimnasio, RolAcceso.Entrenador, false)]
    [DataRow(PoliticasAcceso.GestionGimnasio, RolAcceso.Usuario, false)]
    [DataRow(PoliticasAcceso.Entrenamiento, RolAcceso.Administrador, true)]
    [DataRow(PoliticasAcceso.Entrenamiento, RolAcceso.Entrenador, true)]
    [DataRow(PoliticasAcceso.Entrenamiento, RolAcceso.Usuario, false)]
    [DataRow(PoliticasAcceso.Seguimiento, RolAcceso.Administrador, true)]
    [DataRow(PoliticasAcceso.Seguimiento, RolAcceso.Entrenador, true)]
    [DataRow(PoliticasAcceso.Seguimiento, RolAcceso.Usuario, true)]
    [DataRow(PoliticasAcceso.ConsultaPagos, RolAcceso.Administrador, true)]
    [DataRow(PoliticasAcceso.ConsultaPagos, RolAcceso.Entrenador, false)]
    [DataRow(PoliticasAcceso.ConsultaPagos, RolAcceso.Usuario, true)]
    public void Permite_AplicaLaTablaDePermisos(string politica, RolAcceso rol, bool esperado)
    {
        // Act y Assert
        Assert.AreEqual(esperado, PoliticasAcceso.Permite(politica, rol));
        Assert.AreEqual(esperado, PoliticasAcceso.RolesDe(politica).Contains(rol));
    }

    [TestMethod]
    public void PoliticaInexistente_NoPermiteNingunRol()
    {
        // Act y Assert
        Assert.IsFalse(PoliticasAcceso.Permite("Desconocida", RolAcceso.Administrador));
        Assert.ThrowsExactly<ArgumentException>(() => PoliticasAcceso.RolesDe("Desconocida"));
        CollectionAssert.AreEquivalent(
            new[]
            {
                PoliticasAcceso.GestionGimnasio, PoliticasAcceso.Entrenamiento,
                PoliticasAcceso.Seguimiento, PoliticasAcceso.ConsultaPagos
            },
            PoliticasAcceso.Nombres.ToArray());
    }
}
