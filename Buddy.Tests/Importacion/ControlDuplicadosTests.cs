using Buddy.Importacion;

namespace Buddy.Tests.Importacion;

/// <summary>
/// Pruebas de <see cref="ControlDuplicados"/>: valores repetidos dentro de un archivo, sin distinguir
/// mayúsculas ni espacios, por columna, y sin reservar los valores de una fila rechazada.
/// </summary>
[TestClass]
public sealed class ControlDuplicadosTests
{
    private static string Error(Action accion) => Assert.ThrowsExactly<ArgumentException>(accion).Message;

    [TestMethod]
    public void Verificar_ValoresDistintos_LosReservaTodos()
    {
        ControlDuplicados control = new();

        control.Verificar(2, ("nombre_usuario", "ana"), ("correo", "ana@ejemplo.test"));
        control.Verificar(3, ("nombre_usuario", "luis"), ("correo", "luis@ejemplo.test"));

        Assert.AreEqual("El valor de la columna \"correo\" se repite en el archivo: ya aparece en la línea 3.",
            Error(() => control.Verificar(4, ("nombre_usuario", "eva"), ("correo", "luis@ejemplo.test"))));
    }

    [TestMethod]
    public void Verificar_ValorRepetidoConOtrasMayusculasYEspacios_IndicaLaPrimeraLinea()
    {
        // Arrange
        ControlDuplicados control = new();
        control.Verificar(2, ("nombre_usuario", "ana"));
        control.Verificar(3, ("nombre_usuario", "luis"));

        // Act y Assert
        Assert.AreEqual("El valor de la columna \"nombre_usuario\" se repite en el archivo: ya aparece en la línea 2.",
            Error(() => control.Verificar(4, ("nombre_usuario", "  ANA "))));
        Assert.AreEqual("El valor de la columna \"NOMBRE_USUARIO\" se repite en el archivo: ya aparece en la línea 3.",
            Error(() => control.Verificar(5, ("NOMBRE_USUARIO", "Luis"))));
    }

    [TestMethod]
    public void Verificar_MismoValorEnColumnasDistintas_NoEsDuplicado()
    {
        ControlDuplicados control = new();
        control.Verificar(2, ("nombre_usuario", "ana"));

        control.Verificar(3, ("correo", "ana"));

        Assert.AreEqual("El valor de la columna \"correo\" se repite en el archivo: ya aparece en la línea 3.",
            Error(() => control.Verificar(4, ("correo", "ana"))));
    }

    [TestMethod]
    public void Verificar_FilaRechazada_NoReservaSusValores()
    {
        // Arrange: la fila 3 repite el nombre de usuario, así que su correo no queda reservado.
        ControlDuplicados control = new();
        control.Verificar(2, ("nombre_usuario", "ana"), ("correo", "ana@ejemplo.test"));
        Error(() => control.Verificar(3, ("nombre_usuario", "ana"), ("correo", "otro@ejemplo.test")));

        // Act y Assert
        control.Verificar(4, ("nombre_usuario", "eva"), ("correo", "otro@ejemplo.test"));
        Assert.AreEqual("El valor de la columna \"correo\" se repite en el archivo: ya aparece en la línea 4.",
            Error(() => control.Verificar(5, ("nombre_usuario", "max"), ("correo", "OTRO@ejemplo.test"))));
    }

    [TestMethod]
    public void Verificar_ValoresNull_LanzaArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new ControlDuplicados().Verificar(2, null!));
    }
}
