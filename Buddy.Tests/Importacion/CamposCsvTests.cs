using System.Globalization;
using Buddy.Importacion;
using Buddy.Models;

namespace Buddy.Tests.Importacion;

/// <summary>
/// Pruebas de <see cref="CamposCsv"/>: textos obligatorios y opcionales, enteros, decimales,
/// fechas y enumerados, con sus mensajes de error y sin depender de la configuración regional.
/// </summary>
[TestClass]
public sealed class CamposCsvTests
{
    private const string Columna = "valor";

    private static FilaCsv Fila(string valor) =>
        new(2, new Dictionary<string, string> { [Columna] = valor });

    private static string Error(Action accion) => Assert.ThrowsExactly<ArgumentException>(accion).Message;

    private const string MensajeObligatorio = "La columna \"valor\" es obligatoria.";

    // --- Texto ---

    [TestMethod]
    public void Texto_ConEspacios_DevuelveElTextoLimpio()
    {
        Assert.AreEqual("Ana Ficticia", CamposCsv.Texto(Fila("  Ana Ficticia  "), Columna));
    }

    [TestMethod]
    [DataRow("", DisplayName = "Vacío")]
    [DataRow("   ", DisplayName = "Solo espacios")]
    public void Texto_Vacio_IndicaQueEsObligatorio(string valor)
    {
        Assert.AreEqual(MensajeObligatorio, Error(() => CamposCsv.Texto(Fila(valor), Columna)));
    }

    [TestMethod]
    public void TextoOpcional_Vacio_DevuelveNull()
    {
        Assert.IsNull(CamposCsv.TextoOpcional(Fila("  "), Columna));
    }

    [TestMethod]
    public void TextoOpcional_ConValor_DevuelveElTextoLimpio()
    {
        Assert.AreEqual("Solano", CamposCsv.TextoOpcional(Fila(" Solano "), Columna));
    }

    [TestMethod]
    public void TextoOpcional_FilaNull_LanzaArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => CamposCsv.TextoOpcional(null!, Columna));
    }

    // --- Entero ---

    [TestMethod]
    [DataRow("12", 12)]
    [DataRow(" -3 ", -3)]
    [DataRow("0", 0)]
    public void Entero_Valido_DevuelveElNumero(string valor, int esperado)
    {
        Assert.AreEqual(esperado, CamposCsv.Entero(Fila(valor), Columna));
    }

    [TestMethod]
    [DataRow("12.5", DisplayName = "Decimal")]
    [DataRow("1,000", DisplayName = "Separador de miles")]
    [DataRow("doce", DisplayName = "Texto")]
    [DataRow("99999999999", DisplayName = "Fuera del rango de int")]
    public void Entero_Invalido_IndicaElFormatoEsperado(string valor)
    {
        Assert.AreEqual("La columna \"valor\" debe contener un número entero, por ejemplo 12.",
            Error(() => CamposCsv.Entero(Fila(valor), Columna)));
    }

    [TestMethod]
    public void Entero_Vacio_IndicaQueEsObligatorio()
    {
        Assert.AreEqual(MensajeObligatorio, Error(() => CamposCsv.Entero(Fila(""), Columna)));
    }

    // --- Decimal ---

    [TestMethod]
    [DataRow("61.5", "61.5")]
    [DataRow("70", "70")]
    [DataRow("-2.25", "-2.25")]
    [DataRow(".5", "0.5")]
    public void Decimal_Valido_DevuelveElNumero(string valor, string esperado)
    {
        Assert.AreEqual(decimal.Parse(esperado, CultureInfo.InvariantCulture), CamposCsv.Decimal(Fila(valor), Columna));
    }

    [TestMethod]
    public void Decimal_ConComaDecimal_PideUsarPunto()
    {
        Assert.AreEqual("La columna \"valor\" debe usar punto decimal, por ejemplo 61.5.",
            Error(() => CamposCsv.Decimal(Fila("61,5"), Columna)));
    }

    [TestMethod]
    [DataRow("sesenta", DisplayName = "Texto")]
    [DataRow("1e3", DisplayName = "Notación científica")]
    [DataRow("1.2.3", DisplayName = "Dos puntos")]
    public void Decimal_Invalido_IndicaElFormatoEsperado(string valor)
    {
        Assert.AreEqual("La columna \"valor\" debe contener un número, por ejemplo 61.5.",
            Error(() => CamposCsv.Decimal(Fila(valor), Columna)));
    }

    [TestMethod]
    public void Decimal_Vacio_IndicaQueEsObligatorio()
    {
        Assert.AreEqual(MensajeObligatorio, Error(() => CamposCsv.Decimal(Fila(" "), Columna)));
    }

    [TestMethod]
    public void DecimalOpcional_Vacio_DevuelveNull()
    {
        Assert.IsNull(CamposCsv.DecimalOpcional(Fila(""), Columna));
    }

    [TestMethod]
    public void DecimalOpcional_ConValor_DevuelveElNumero()
    {
        Assert.AreEqual(20m, CamposCsv.DecimalOpcional(Fila("20"), Columna));
    }

    [TestMethod]
    public void Decimal_ConCulturaQueUsaComa_SigueLeyendoElPunto()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("es-CR");

            Assert.AreEqual(61.5m, CamposCsv.Decimal(Fila("61.5"), Columna));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    // --- Fecha ---

    [TestMethod]
    public void Fecha_Valida_DevuelveLaFechaSinHora()
    {
        DateTime fecha = CamposCsv.Fecha(Fila(" 1998-04-12 "), Columna);

        Assert.AreEqual(new DateTime(1998, 4, 12, 0, 0, 0, DateTimeKind.Unspecified), fecha);
    }

    [TestMethod]
    public void Fecha_AnioBisiesto_LaAcepta()
    {
        Assert.AreEqual(29, CamposCsv.Fecha(Fila("2024-02-29"), Columna).Day);
    }

    [TestMethod]
    [DataRow("12/04/1998", DisplayName = "Día/mes/año")]
    [DataRow("1998-4-12", DisplayName = "Sin ceros")]
    [DataRow("1998-02-30", DisplayName = "Día inexistente")]
    [DataRow("2023-02-29", DisplayName = "No bisiesto")]
    [DataRow("1998-04-12 10:00", DisplayName = "Con hora")]
    [DataRow("ayer", DisplayName = "Texto")]
    public void Fecha_Invalida_IndicaElFormatoEsperado(string valor)
    {
        Assert.AreEqual(
            "La columna \"valor\" debe contener una fecha válida con formato año-mes-día, por ejemplo 1998-04-12.",
            Error(() => CamposCsv.Fecha(Fila(valor), Columna)));
    }

    [TestMethod]
    public void Fecha_Vacia_IndicaQueEsObligatoria()
    {
        Assert.AreEqual(MensajeObligatorio, Error(() => CamposCsv.Fecha(Fila(""), Columna)));
    }

    // --- Enumerado ---

    [TestMethod]
    [DataRow("EntrenadorPersonal", TipoEntrenador.EntrenadorPersonal)]
    [DataRow(" instructorclasesgrupales ", TipoEntrenador.InstructorClasesGrupales)]
    public void Enumerado_NombreValido_DevuelveElValor(string valor, TipoEntrenador esperado)
    {
        Assert.AreEqual(esperado, CamposCsv.Enumerado<TipoEntrenador>(Fila(valor), Columna));
    }

    [TestMethod]
    [DataRow("0", DisplayName = "Número de un valor existente")]
    [DataRow("7", DisplayName = "Número inexistente")]
    [DataRow("Entrenador Personal", DisplayName = "Con espacio")]
    [DataRow("Nutricionista", DisplayName = "Nombre inexistente")]
    public void Enumerado_ValorInvalido_IndicaLosValoresPermitidos(string valor)
    {
        Assert.AreEqual(
            "La columna \"valor\" tiene un valor no válido. Valores permitidos: EntrenadorPersonal, InstructorClasesGrupales.",
            Error(() => CamposCsv.Enumerado<TipoEntrenador>(Fila(valor), Columna)));
    }

    [TestMethod]
    public void Enumerado_Vacio_IndicaQueEsObligatorio()
    {
        Assert.AreEqual(MensajeObligatorio, Error(() => CamposCsv.Enumerado<DiaSemana>(Fila(""), Columna)));
    }

    [TestMethod]
    public void Enumerado_DiaSinTilde_DevuelveElDia()
    {
        Assert.AreEqual(DiaSemana.Miercoles, CamposCsv.Enumerado<DiaSemana>(Fila("Miercoles"), Columna));
    }
}
