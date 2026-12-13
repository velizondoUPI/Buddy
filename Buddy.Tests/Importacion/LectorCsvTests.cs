using System.Text;
using Buddy.Importacion;

namespace Buddy.Tests.Importacion;

/// <summary>
/// Pruebas de <see cref="LectorCsv"/>: encabezados, comillas, BOM, codificación, saltos de línea,
/// archivos vacíos, límites de tamaño y de registros, y filas con una cantidad incorrecta de valores.
/// El contenido de cada archivo es ficticio y se construye en memoria.
/// </summary>
[TestClass]
public sealed class LectorCsvTests
{
    private static readonly string[] columnas = ["nombre", "correo", "edad"];

    private static byte[] Utf8(string texto) => Encoding.UTF8.GetBytes(texto);

    private static ArchivoCsv Leer(string texto) => LectorCsv.Leer(Utf8(texto), columnas);

    private static string ErrorDeEstructura(byte[] contenido) =>
        Assert.ThrowsExactly<ArgumentException>(() => LectorCsv.Leer(contenido, columnas)).Message;

    private static string ErrorDeEstructura(string texto) => ErrorDeEstructura(Utf8(texto));

    // --- Lectura correcta ---

    [TestMethod]
    public void Leer_ArchivoValido_DevuelveLasFilasConSuLinea()
    {
        // Act
        ArchivoCsv archivo = Leer("nombre,correo,edad\nAna Ficticia,ana@ejemplo.test,30\nLuis Ficticio,luis@ejemplo.test,41");

        // Assert
        Assert.HasCount(2, archivo.Filas);
        Assert.IsEmpty(archivo.FilasRechazadas);
        Assert.AreEqual(2, archivo.Filas[0].Linea);
        Assert.AreEqual("Ana Ficticia", archivo.Filas[0].Valor("nombre"));
        Assert.AreEqual("ana@ejemplo.test", archivo.Filas[0].Valor("correo"));
        Assert.AreEqual("30", archivo.Filas[0].Valor("edad"));
        Assert.AreEqual(3, archivo.Filas[1].Linea);
        Assert.AreEqual("Luis Ficticio", archivo.Filas[1].Valor("nombre"));
    }

    [TestMethod]
    public void Leer_ColumnasEnOtroOrdenYConMayusculas_LasReconoce()
    {
        ArchivoCsv archivo = Leer(" EDAD ,Nombre,CORREO\n30,Ana,ana@ejemplo.test");

        FilaCsv fila = archivo.Filas[0];
        Assert.AreEqual("Ana", fila.Valor("nombre"));
        Assert.AreEqual("ana@ejemplo.test", fila.Valor("CORREO"));
        Assert.AreEqual("30", fila.Valor("edad"));
    }

    [TestMethod]
    public void Leer_ValoresConEspacios_LosConservaSinCambios()
    {
        ArchivoCsv archivo = Leer("nombre,correo,edad\n  Ana  ,ana@ejemplo.test, 30");

        Assert.AreEqual("  Ana  ", archivo.Filas[0].Valor("nombre"));
        Assert.AreEqual(" 30", archivo.Filas[0].Valor("edad"));
    }

    [TestMethod]
    public void Leer_ValoresVacios_LosDevuelveComoCadenaVacia()
    {
        ArchivoCsv archivo = Leer("nombre,correo,edad\nAna,,");

        Assert.AreEqual(string.Empty, archivo.Filas[0].Valor("correo"));
        Assert.AreEqual(string.Empty, archivo.Filas[0].Valor("edad"));
    }

    [TestMethod]
    [DataRow("\r\n", DisplayName = "Windows (CRLF)")]
    [DataRow("\n", DisplayName = "Unix (LF)")]
    [DataRow("\r", DisplayName = "Mac antiguo (CR)")]
    public void Leer_CualquierSaltoDeLinea_CuentaLasLineasCorrectamente(string salto)
    {
        ArchivoCsv archivo = Leer($"nombre,correo,edad{salto}Ana,a@ejemplo.test,30{salto}Luis,l@ejemplo.test,41{salto}");

        Assert.HasCount(2, archivo.Filas);
        Assert.AreEqual(2, archivo.Filas[0].Linea);
        Assert.AreEqual(3, archivo.Filas[1].Linea);
        Assert.AreEqual("30", archivo.Filas[0].Valor("edad"));
    }

    [TestMethod]
    public void Leer_LineasEnBlanco_LasIgnoraYConservaLaNumeracion()
    {
        ArchivoCsv archivo = Leer("\nnombre,correo,edad\n\n   \nAna,a@ejemplo.test,30\n\n");

        Assert.HasCount(1, archivo.Filas);
        Assert.AreEqual(5, archivo.Filas[0].Linea);
    }

    [TestMethod]
    public void Leer_ConBom_QuitaLaMarcaDelPrimerEncabezado()
    {
        byte[] contenido = [0xEF, 0xBB, 0xBF, .. Utf8("nombre,correo,edad\nAna,a@ejemplo.test,30")];

        ArchivoCsv archivo = LectorCsv.Leer(contenido, columnas);

        Assert.AreEqual("Ana", archivo.Filas[0].Valor("nombre"));
    }

    [TestMethod]
    public void Leer_TextoConTildesYEnie_LoDecodificaComoUtf8()
    {
        ArchivoCsv archivo = Leer("nombre,correo,edad\nMaría Núñez Peña,maria@ejemplo.test,30");

        Assert.AreEqual("María Núñez Peña", archivo.Filas[0].Valor("nombre"));
    }

    // --- Comillas ---

    [TestMethod]
    public void Leer_ValorEntreComillasConComas_LoTomaComoUnSoloValor()
    {
        ArchivoCsv archivo = Leer("nombre,correo,edad\n\"Ficticia, Ana\",a@ejemplo.test,30");

        Assert.AreEqual("Ficticia, Ana", archivo.Filas[0].Valor("nombre"));
    }

    [TestMethod]
    public void Leer_ComillasEscapadas_LasConvierteEnUnaComilla()
    {
        ArchivoCsv archivo = Leer("nombre,correo,edad\n\"Ana \"\"la Fuerte\"\"\",a@ejemplo.test,30");

        Assert.AreEqual("Ana \"la Fuerte\"", archivo.Filas[0].Valor("nombre"));
    }

    [TestMethod]
    public void Leer_ValorEntreComillasVacio_DevuelveCadenaVacia()
    {
        ArchivoCsv archivo = Leer("nombre,correo,edad\n\"\",a@ejemplo.test,\"\"");

        Assert.AreEqual(string.Empty, archivo.Filas[0].Valor("nombre"));
        Assert.AreEqual(string.Empty, archivo.Filas[0].Valor("edad"));
    }

    [TestMethod]
    public void Leer_SaltoDeLineaEntreComillas_LoConservaYAjustaLasLineasSiguientes()
    {
        ArchivoCsv archivo = Leer("nombre,correo,edad\n\"Ana\r\nFicticia\",a@ejemplo.test,30\nLuis,l@ejemplo.test,41");

        Assert.AreEqual("Ana\r\nFicticia", archivo.Filas[0].Valor("nombre"));
        Assert.AreEqual(2, archivo.Filas[0].Linea);
        Assert.AreEqual(4, archivo.Filas[1].Linea);
    }

    [TestMethod]
    public void Leer_RetornoDeCarroSoloEntreComillas_CuentaLaLinea()
    {
        ArchivoCsv archivo = Leer("nombre,correo,edad\n\"Ana\rFicticia\",a@ejemplo.test,30\nLuis,l@ejemplo.test,41");

        Assert.AreEqual("Ana\rFicticia", archivo.Filas[0].Valor("nombre"));
        Assert.AreEqual(4, archivo.Filas[1].Linea);
    }

    [TestMethod]
    [DataRow("  \"Ana, Ficticia\"  ", DisplayName = "Espacios")]
    [DataRow("\t\"Ana, Ficticia\"\t", DisplayName = "Tabuladores")]
    public void Leer_EspaciosAlrededorDeLasComillas_LosIgnora(string valor)
    {
        ArchivoCsv archivo = Leer($"nombre,correo,edad\n{valor},a@ejemplo.test,30");

        Assert.AreEqual("Ana, Ficticia", archivo.Filas[0].Valor("nombre"));
    }

    [TestMethod]
    public void Leer_ComillaSinCerrar_RechazaElArchivoIndicandoLaLinea()
    {
        string mensaje = ErrorDeEstructura("nombre,correo,edad\nAna,a@ejemplo.test,30\n\"Luis,l@ejemplo.test,41\nEva,e@ejemplo.test,22");

        Assert.AreEqual("Línea 3: hay una comilla que no se cerró.", mensaje);
    }

    [TestMethod]
    [DataRow("Ana \"la Fuerte\",a@ejemplo.test,30", DisplayName = "Comilla dentro de un valor sin comillas")]
    [DataRow("\"Ana\" \"Ficticia\",a@ejemplo.test,30", DisplayName = "Segunda comilla después de cerrar")]
    public void Leer_ComillaDentroDeUnValor_RechazaElArchivo(string fila)
    {
        string mensaje = ErrorDeEstructura($"nombre,correo,edad\n{fila}");

        Assert.StartsWith("Línea 2: hay una comilla dentro de un valor.", mensaje);
    }

    [TestMethod]
    public void Leer_TextoDespuesDeCerrarComillas_RechazaElArchivo()
    {
        string mensaje = ErrorDeEstructura("nombre,correo,edad\n\"Ana\"Ficticia,a@ejemplo.test,30");

        Assert.AreEqual("Línea 2: después de un valor entre comillas debe seguir una coma o un salto de línea.", mensaje);
    }

    // --- Archivos vacíos, codificación y límites ---

    [TestMethod]
    public void Leer_ArchivoSinBytes_RechazaElArchivo()
    {
        Assert.AreEqual(LectorCsv.MensajeArchivoVacio, ErrorDeEstructura([]));
    }

    [TestMethod]
    [DataRow("", DisplayName = "Solo BOM")]
    [DataRow("\r\n\r\n   \n", DisplayName = "Solo líneas en blanco")]
    public void Leer_ArchivoSinContenido_RechazaElArchivo(string texto)
    {
        byte[] contenido = [0xEF, 0xBB, 0xBF, .. Utf8(texto)];

        Assert.AreEqual(LectorCsv.MensajeArchivoVacio, ErrorDeEstructura(contenido));
    }

    [TestMethod]
    public void Leer_SoloEncabezados_RechazaElArchivo()
    {
        Assert.AreEqual(LectorCsv.MensajeSinRegistros, ErrorDeEstructura("nombre,correo,edad\n\n"));
    }

    [TestMethod]
    public void Leer_Utf8Invalido_RechazaElArchivo()
    {
        // "María" guardado en Windows-1252 (ANSI): la "í" es el byte 0xED, que no es UTF-8 válido aquí.
        byte[] contenido = [.. Utf8("nombre,correo,edad\nMar"), 0xED, .. Utf8("a,m@ejemplo.test,30")];

        Assert.AreEqual(LectorCsv.MensajeCodificacionInvalida, ErrorDeEstructura(contenido));
    }

    [TestMethod]
    public void Leer_ArchivoEnElTamanoMaximo_LoAcepta()
    {
        string inicio = "nombre,correo,edad\nAna,a@ejemplo.test,30\n";
        byte[] contenido = Utf8(inicio + new string(' ', LectorCsv.TamanoMaximoBytes - inicio.Length));

        ArchivoCsv archivo = LectorCsv.Leer(contenido, columnas);

        Assert.HasCount(1, archivo.Filas);
    }

    [TestMethod]
    public void Leer_ArchivoMayorAlTamanoMaximo_RechazaElArchivo()
    {
        byte[] contenido = new byte[LectorCsv.TamanoMaximoBytes + 1];

        Assert.AreEqual("El archivo supera el tamaño máximo permitido de 1 MB.", ErrorDeEstructura(contenido));
    }

    [TestMethod]
    public void Leer_CantidadMaximaDeRegistros_LaAcepta()
    {
        ArchivoCsv archivo = Leer(ArchivoConRegistros(LectorCsv.MaximoRegistros));

        Assert.HasCount(LectorCsv.MaximoRegistros, archivo.Filas);
    }

    [TestMethod]
    public void Leer_MasRegistrosDeLosPermitidos_RechazaElArchivo()
    {
        string mensaje = ErrorDeEstructura(ArchivoConRegistros(LectorCsv.MaximoRegistros + 1));

        Assert.AreEqual("El archivo tiene 1001 registros; el máximo permitido es 1000.", mensaje);
    }

    private static string ArchivoConRegistros(int cantidad)
    {
        StringBuilder texto = new("nombre,correo,edad\n");
        for (int i = 1; i <= cantidad; i++)
            texto.Append("Socio ").Append(i).Append(",socio").Append(i).Append("@ejemplo.test,30\n");
        return texto.ToString();
    }

    // --- Encabezados ---

    [TestMethod]
    public void Leer_SeparadoPorPuntoYComa_RechazaElArchivoConUnaIndicacion()
    {
        Assert.AreEqual(LectorCsv.MensajeSeparadorPuntoYComa, ErrorDeEstructura("nombre;correo;edad\nAna;a@ejemplo.test;30"));
    }

    [TestMethod]
    public void Leer_EncabezadoSinNombre_RechazaElArchivo()
    {
        Assert.AreEqual("La columna 2 del encabezado no tiene nombre.", ErrorDeEstructura("nombre, ,edad\nAna,a@ejemplo.test,30"));
    }

    [TestMethod]
    public void Leer_ColumnaDuplicada_RechazaElArchivo()
    {
        string mensaje = ErrorDeEstructura("nombre,correo,edad,Correo\nAna,a@ejemplo.test,30,b@ejemplo.test");

        Assert.AreEqual("El encabezado repite la columna \"correo\".", mensaje);
    }

    [TestMethod]
    public void Leer_ColumnasFaltantes_RechazaElArchivoNombrandolas()
    {
        Assert.AreEqual("Faltan columnas obligatorias en el encabezado: correo, edad.", ErrorDeEstructura("nombre\nAna"));
    }

    [TestMethod]
    public void Leer_ColumnaNoReconocida_RechazaElArchivoNombrandola()
    {
        string mensaje = ErrorDeEstructura("nombre,correo,edad,contrasena\nAna,a@ejemplo.test,30,x");

        Assert.AreEqual("El encabezado contiene columnas no reconocidas: contrasena.", mensaje);
    }

    // --- Filas con cantidad incorrecta de valores ---

    [TestMethod]
    public void Leer_FilaConValoresDeMasODeMenos_SoloRechazaEsaFila()
    {
        // Act
        ArchivoCsv archivo = Leer("nombre,correo,edad\nAna,a@ejemplo.test\nLuis,l@ejemplo.test,41\nEva,e@ejemplo.test,22,extra");

        // Assert
        Assert.HasCount(1, archivo.Filas);
        Assert.AreEqual("Luis", archivo.Filas[0].Valor("nombre"));
        Assert.HasCount(2, archivo.FilasRechazadas);
        Assert.AreEqual(new RegistroRechazado(2, "", "La fila tiene 2 valores y el encabezado define 3 columnas."),
            archivo.FilasRechazadas[0]);
        Assert.AreEqual(new RegistroRechazado(4, "", "La fila tiene 4 valores y el encabezado define 3 columnas."),
            archivo.FilasRechazadas[1]);
    }

    // --- Argumentos ---

    [TestMethod]
    public void Leer_ContenidoNull_LanzaArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => LectorCsv.Leer(null!, columnas));
    }

    [TestMethod]
    public void Leer_ColumnasNull_LanzaArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => LectorCsv.Leer(Utf8("a\n1"), null!));
    }

    [TestMethod]
    [DataRow("", DisplayName = "Sin columnas")]
    [DataRow("nombre| ", DisplayName = "Columna en blanco")]
    [DataRow("nombre|NOMBRE", DisplayName = "Columna repetida")]
    public void Leer_DefinicionDeColumnasInvalida_LanzaArgumentException(string definicion)
    {
        string[] lista = definicion.Length == 0 ? [] : definicion.Split('|');

        ArgumentException error = Assert.ThrowsExactly<ArgumentException>(() => LectorCsv.Leer(Utf8("nombre\nAna"), lista));

        Assert.AreEqual("columnas", error.ParamName);
    }

    // --- FilaCsv ---

    [TestMethod]
    public void FilaCsv_ColumnaInexistente_LanzaKeyNotFoundException()
    {
        FilaCsv fila = Leer("nombre,correo,edad\nAna,a@ejemplo.test,30").Filas[0];

        Assert.ThrowsExactly<KeyNotFoundException>(() => fila.Valor("telefono"));
    }

    [TestMethod]
    public void FilaCsv_LineaInvalida_LanzaArgumentOutOfRangeException()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new FilaCsv(0, new Dictionary<string, string>()));
    }

    [TestMethod]
    public void FilaCsv_ValoresNull_LanzaArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new FilaCsv(1, null!));
    }
}
