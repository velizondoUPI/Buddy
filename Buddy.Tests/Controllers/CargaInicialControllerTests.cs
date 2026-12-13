using System.Text;
using Buddy.Controllers;
using Buddy.Data;
using Buddy.Importacion;
using Buddy.Models;
using Buddy.Servicios;
using Buddy.Tests.Infraestructura;

namespace Buddy.Tests.Controllers;

/// <summary>
/// Pruebas de <see cref="CargaInicialController"/>: importación de socios y entrenadores desde CSV,
/// filas inválidas, duplicados dentro del archivo, contra los registros existentes y entre roles,
/// errores de estructura, permisos, contraseñas, respaldos, conservación de los datos existentes
/// y errores de guardado. Se usa <see cref="ContextoBuddy"/> para probar las mismas conexiones que usa
/// Buddy.Web. Los datos son ficticios y se guardan en una carpeta temporal.
/// </summary>
[TestClass]
public sealed class CargaInicialControllerTests : PruebaConDatosTemporales
{
    private const string Clave = "ClaveFicticia1";
    private const string ContrasenaInicial = "InicialDemo2026";

    private static readonly SesionIniciada Administrador = new(1, RolAcceso.Administrador, "admin.buddy");

    private string ArchivoUsuarios => Path.Combine(Carpeta, "usuarios.json");
    private string ArchivoEntrenadores => Path.Combine(Carpeta, "entrenadores.json");

    private ContextoBuddy CrearContexto() => new(Carpeta, () => true);

    // Agrega al administrador sobre los datos que ya existan en la carpeta.
    private ContextoBuddy CrearContextoConAdministrador()
    {
        ContextoBuddy contexto = CrearContexto();
        contexto.Cuentas.CrearAdministradorInicial("admin.buddy", Clave, Clave);
        return contexto;
    }

    private static byte[] Csv(IReadOnlyList<string> columnas, params string[] filas) =>
        Encoding.UTF8.GetBytes(string.Join(',', columnas) + "\n" + string.Join('\n', filas));

    private static byte[] CsvUsuarios(params string[] filas) => Csv(CargaInicialController.ColumnasUsuarios, filas);

    private static byte[] CsvEntrenadores(params string[] filas) => Csv(CargaInicialController.ColumnasEntrenadores, filas);

    // Socio ficticio n: socio.NN, socioNN@ejemplo.test, peso y altura dentro de los límites.
    private static string FilaSocio(int n) =>
        $"Socio Ficticio {n},socio.{n:D2},1990-01-{n % 28 + 1:D2},{60 + n}.5,1.{60 + n % 30},socio{n:D2}@ejemplo.test";

    // Entrenador ficticio n: FIC-NNNN, entrena.NN, entrenadorNN@ejemplo.test, teléfono 8800-NNNN.
    private static string FilaEntrenador(int n, string tipo = "EntrenadorPersonal", string especialidad = "EntrenamientoFuerza") =>
        $"FIC-{n:D4},Nombre{n},Ficticio,Solano,1988-03-{n % 28 + 1:D2},entrenador{n:D2}@ejemplo.test," +
        $"entrena.{n:D2},8800-{n:D4},{tipo},{especialidad},\"NSCA, Primeros auxilios\",{n % 15}";

    private static string[] Filas(int cantidad, Func<int, string> fila) =>
        Enumerable.Range(1, cantidad).Select(fila).ToArray();

    private static string Rechazos(ResultadoImportacion resultado) =>
        string.Join('\n', resultado.Rechazados.Select(r => $"{r.Linea}|{r.Identificador}|{r.Motivo}"));

    private static string Importados(ResultadoImportacion resultado) =>
        string.Join(',', resultado.Importados.Select(r => $"{r.Linea}:{r.Identificador}"));

    private string Huellas() =>
        string.Join('|', Directory.GetFiles(Carpeta).Order().Select(a => $"{Path.GetFileName(a)}:{Huella(a)}"));

    // ===================== Construcción =====================

    [TestMethod]
    public void Constructor_ControladorNull_LanzaArgumentNullException()
    {
        // Arrange
        ContextoBuddy contexto = CrearContexto();
        CuentaController c = contexto.Cuentas;
        UsuarioController u = contexto.Usuarios;
        EntrenadorController e = contexto.Entrenadores;
        RutinaController r = contexto.Rutinas;
        CatalogoEjerciciosController k = contexto.CatalogoEjercicios;

        // Act y Assert
        Assert.ThrowsExactly<ArgumentNullException>(() => new CargaInicialController(null!, u, e, r, k));
        Assert.ThrowsExactly<ArgumentNullException>(() => new CargaInicialController(c, null!, e, r, k));
        Assert.ThrowsExactly<ArgumentNullException>(() => new CargaInicialController(c, u, null!, r, k));
        Assert.ThrowsExactly<ArgumentNullException>(() => new CargaInicialController(c, u, e, null!, k));
        Assert.ThrowsExactly<ArgumentNullException>(() => new CargaInicialController(c, u, e, r, null!));
    }

    // ===================== Socios =====================

    [TestMethod]
    public void ImportarUsuarios_ArchivoValido_RegistraLosSociosSinCuentaYLosGuarda()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConAdministrador();

        // Act
        ResultadoImportacion resultado = contexto.CargaInicial.ImportarUsuarios(Administrador, CsvUsuarios(
            "Ana Ficticia Mora,ana.ficticia,1998-04-12,61.5,1.64,ana.ficticia@ejemplo.test",
            "\"Mora, Luis\", luis.ficticio ,2001-12-31,80,1.8,luis@ejemplo.test"));

        // Assert
        Assert.AreEqual("2:ana.ficticia,3:luis.ficticio", Importados(resultado));
        Assert.IsEmpty(resultado.Rechazados);

        List<Usuario> guardados = CrearContexto().Usuarios.ObtenerUsuarios();
        Assert.HasCount(2, guardados);
        Usuario ana = guardados[0];
        Assert.AreEqual("1|Ana Ficticia Mora|ana.ficticia|ana.ficticia@ejemplo.test|61.5|1.64",
            $"{ana.Id}|{ana.Nombre}|{ana.NombreUsuario}|{ana.CorreoElectronico}|{ana.PesoKg.ToString(System.Globalization.CultureInfo.InvariantCulture)}|{ana.AlturaMetros.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        Assert.AreEqual(DatosFicticios.Fecha(1998, 4, 12), ana.FechaNacimiento);
        Assert.AreEqual("2|Mora, Luis|luis.ficticio", $"{guardados[1].Id}|{guardados[1].Nombre}|{guardados[1].NombreUsuario}");
        Assert.IsTrue(guardados.All(u => contexto.Cuentas.ObtenerEstadoCuentaUsuario(u.Id) == null));
    }

    [TestMethod]
    public void ImportarUsuarios_FilasInvalidas_RechazaSoloEsasFilasConSuMotivo()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConAdministrador();

        // Act
        ResultadoImportacion resultado = contexto.CargaInicial.ImportarUsuarios(Administrador, CsvUsuarios(
            FilaSocio(1),
            ",sin.nombre,1990-01-01,60,1.60,sin.nombre@ejemplo.test",
            "Fecha Mal,fecha.mal,12/04/1998,60,1.60,fecha.mal@ejemplo.test",
            "Coma Decimal,coma.decimal,1990-01-01,\"61,5\",1.60,coma@ejemplo.test",
            "Peso Alto,peso.alto,1990-01-01,800,1.60,peso.alto@ejemplo.test",
            "Futuro,futuro,2999-01-01,60,1.60,futuro@ejemplo.test",
            "Correo Mal,correo.mal,1990-01-01,60,1.60,correo-sin-arroba",
            "Faltan Valores,faltan.valores,1990-01-01",
            FilaSocio(2)));

        // Assert
        Assert.AreEqual("2:socio.01,10:socio.02", Importados(resultado));
        Assert.AreEqual(
            "3|sin.nombre|La columna \"nombre\" es obligatoria.\n" +
            "4|fecha.mal|La columna \"fecha_nacimiento\" debe contener una fecha válida con formato año-mes-día, por ejemplo 1998-04-12.\n" +
            "5|coma.decimal|La columna \"peso_kg\" debe usar punto decimal, por ejemplo 61.5.\n" +
            "6|peso.alto|El peso debe ser mayor que 0 y menor o igual a 700 kilogramos.\n" +
            "7|futuro|La fecha de nacimiento debe ser anterior a hoy.\n" +
            "8|correo.mal|Debe ingresar un correo electrónico válido.\n" +
            "9||La fila tiene 3 valores y el encabezado define 6 columnas.",
            Rechazos(resultado));
        Assert.AreEqual(9, resultado.TotalProcesados);
        Assert.HasCount(2, CrearContexto().Usuarios.ObtenerUsuarios());
    }

    [TestMethod]
    public void ImportarUsuarios_SinNombreDeUsuario_RechazaLaFilaSinIdentificador()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConAdministrador();

        // Act
        ResultadoImportacion resultado = contexto.CargaInicial.ImportarUsuarios(Administrador, CsvUsuarios(
            "Sin Usuario,  ,1990-01-01,60,1.60,sin.usuario@ejemplo.test"));

        // Assert
        Assert.IsEmpty(resultado.Importados);
        Assert.AreEqual("2||La columna \"nombre_usuario\" es obligatoria.", Rechazos(resultado));
    }

    [TestMethod]
    public void ImportarUsuarios_DuplicadosDentroDelArchivo_ConservaElPrimeroYRechazaLosDemas()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConAdministrador();

        // Act: la comparación no distingue mayúsculas ni espacios.
        ResultadoImportacion resultado = contexto.CargaInicial.ImportarUsuarios(Administrador, CsvUsuarios(
            "Uno,repetido,1990-01-01,60,1.60,uno@ejemplo.test",
            "Dos, REPETIDO ,1990-01-01,60,1.60,dos@ejemplo.test",
            "Tres,tres,1990-01-01,60,1.60,UNO@ejemplo.test",
            "Cuatro,cuatro,1990-01-01,60,1.60,dos@ejemplo.test"));

        // Assert: la fila 3 se rechazó, así que su correo no impide importar la fila 5.
        Assert.AreEqual("2:repetido,5:cuatro", Importados(resultado));
        Assert.AreEqual(
            "3|REPETIDO|El valor de la columna \"nombre_usuario\" se repite en el archivo: ya aparece en la línea 2.\n" +
            "4|tres|El valor de la columna \"correo\" se repite en el archivo: ya aparece en la línea 2.",
            Rechazos(resultado));
    }

    [TestMethod]
    public void ImportarUsuarios_DuplicadosConRegistrosExistentesDeCualquierRol_LosRechaza()
    {
        // Arrange: un socio, un entrenador y el administrador ya existen.
        DatosFicticios.UsuariosRegistrados(Carpeta);
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1));
        ContextoBuddy contexto = CrearContextoConAdministrador();

        // Act
        ResultadoImportacion resultado = contexto.CargaInicial.ImportarUsuarios(Administrador, CsvUsuarios(
            "Socio,FICTICIA.UNO,1990-01-01,60,1.60,nuevo1@ejemplo.test",
            "Socio,nuevo.dos,1990-01-01,60,1.60,Dos@Ejemplo.com",
            "Socio,entrenador.1,1990-01-01,60,1.60,nuevo3@ejemplo.test",
            "Socio,nuevo.cuatro,1990-01-01,60,1.60,entrenador1@ejemplo.com",
            "Socio,admin.buddy,1990-01-01,60,1.60,nuevo5@ejemplo.test",
            FilaSocio(1)));

        // Assert
        Assert.AreEqual("7:socio.01", Importados(resultado));
        Assert.AreEqual(
            "2|FICTICIA.UNO|El nombre de usuario ya está registrado.\n" +
            "3|nuevo.dos|El correo electrónico ya está registrado.\n" +
            "4|entrenador.1|El nombre de usuario ya está registrado.\n" +
            "5|nuevo.cuatro|El correo electrónico ya está registrado.\n" +
            "6|admin.buddy|El nombre de usuario ya está registrado.",
            Rechazos(resultado));
    }

    [TestMethod]
    public void ImportarUsuarios_ConservaLosDatosExistentesSinModificarlos()
    {
        // Arrange
        DatosFicticios.UsuariosRegistrados(Carpeta);
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1));
        ContextoBuddy contexto = CrearContextoConAdministrador();
        string antes = string.Join('\n', contexto.Usuarios.ObtenerUsuarios().Select(DescribirUsuario));
        string huellaEntrenadores = Huella(ArchivoEntrenadores);
        string huellaCuentas = Huella(Path.Combine(Carpeta, "cuentas_acceso.json"));

        // Act
        ResultadoImportacion resultado = contexto.CargaInicial.ImportarUsuarios(Administrador, CsvUsuarios(FilaSocio(1), FilaSocio(2)));

        // Assert: los socios existentes conservan sus datos e identificadores; los nuevos continúan la numeración.
        Assert.HasCount(2, resultado.Importados);
        List<Usuario> guardados = CrearContexto().Usuarios.ObtenerUsuarios();
        Assert.AreEqual(antes, string.Join('\n', guardados.Take(2).Select(DescribirUsuario)));
        Assert.AreEqual("3,4", string.Join(',', guardados.Skip(2).Select(u => u.Id)));
        Assert.AreEqual(huellaEntrenadores, Huella(ArchivoEntrenadores));
        Assert.AreEqual(huellaCuentas, Huella(Path.Combine(Carpeta, "cuentas_acceso.json")));

        static string DescribirUsuario(Usuario u) =>
            $"{u.Id}|{u.Nombre}|{u.NombreUsuario}|{u.CorreoElectronico}|{u.FechaNacimiento:yyyy-MM-dd}|{u.PesoKg}|{u.AlturaMetros}";
    }

    // ===================== Errores de estructura =====================

    [TestMethod]
    [DataRow("", LectorCsv.MensajeArchivoVacio, DisplayName = "Vacío")]
    [DataRow("nombre,nombre_usuario,fecha_nacimiento,peso_kg,altura_m,correo\n", LectorCsv.MensajeSinRegistros, DisplayName = "Solo encabezados")]
    [DataRow("nombre,nombre_usuario,fecha_nacimiento,peso_kg,correo\nAna,ana,1990-01-01,60,a@ejemplo.test",
        "Faltan columnas obligatorias en el encabezado: altura_m.", DisplayName = "Columna faltante")]
    [DataRow("nombre;nombre_usuario;fecha_nacimiento;peso_kg;altura_m;correo\nAna;ana;1990-01-01;60;1.6;a@ejemplo.test",
        LectorCsv.MensajeSeparadorPuntoYComa, DisplayName = "Punto y coma")]
    [DataRow("nombre,nombre_usuario,fecha_nacimiento,peso_kg,altura_m,correo\n\"Ana,ana,1990-01-01,60,1.6,a@ejemplo.test\nLuis,luis,1990-01-01,60,1.6,l@ejemplo.test",
        "Línea 2: hay una comilla que no se cerró.", DisplayName = "Comilla sin cerrar")]
    public void ImportarUsuarios_ErrorDeEstructura_RechazaElArchivoSinGuardarNada(string texto, string mensaje)
    {
        // Arrange
        DatosFicticios.UsuariosRegistrados(Carpeta);
        ContextoBuddy contexto = CrearContextoConAdministrador();
        string antes = Huellas();

        // Act
        ArgumentException error = Assert.ThrowsExactly<ArgumentException>(
            () => contexto.CargaInicial.ImportarUsuarios(Administrador, Encoding.UTF8.GetBytes(texto)));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.AreEqual(antes, Huellas());
        Assert.HasCount(2, contexto.Usuarios.ObtenerUsuarios());
    }

    [TestMethod]
    public void ImportarUsuarios_ContenidoNull_LanzaArgumentNullException()
    {
        ContextoBuddy contexto = CrearContextoConAdministrador();

        Assert.ThrowsExactly<ArgumentNullException>(() => contexto.CargaInicial.ImportarUsuarios(Administrador, null!));
    }

    // ===================== Entrenadores =====================

    [TestMethod]
    public void ImportarEntrenadores_ArchivoValido_RegistraEntrenadoresActivosConSusDatos()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConAdministrador();

        // Act: el segundo no tiene segundo apellido ni certificaciones, y usa mayúsculas distintas en los enumerados.
        ResultadoImportacion resultado = contexto.CargaInicial.ImportarEntrenadores(Administrador, CsvEntrenadores(
                FilaEntrenador(1),
                "FIC-0002,Eva,Ficticia,,1992-07-15,eva@ejemplo.test,eva.instructora,+506 8800-0002," +
                "instructorclasesgrupales,YOGA,,0"),
            ContrasenaInicial, ContrasenaInicial);

        // Assert
        Assert.AreEqual("2:entrena.01,3:eva.instructora", Importados(resultado));
        Assert.IsEmpty(resultado.Rechazados);

        List<Entrenador> guardados = CrearContexto().Entrenadores.ObtenerEntrenadores();
        Entrenador carlos = guardados[0];
        Assert.AreEqual("1|FIC-0001|Nombre1|Ficticio|Solano|entrenador01@ejemplo.test|entrena.01|88000001|EntrenadorPersonal|EntrenamientoFuerza|NSCA, Primeros auxilios|1|Activo",
            $"{carlos.Id}|{carlos.Identificacion}|{carlos.Nombre}|{carlos.PrimerApellido}|{carlos.SegundoApellido}|" +
            $"{carlos.CorreoElectronico}|{carlos.NombreUsuario}|{carlos.Telefono}|{carlos.Tipo}|{carlos.Especialidad}|" +
            $"{carlos.Certificaciones}|{carlos.AniosExperiencia}|{carlos.Estado}");
        Assert.AreEqual(DatosFicticios.Fecha(1988, 3, 2), carlos.FechaNacimiento);
        Entrenador eva = guardados[1];
        Assert.AreEqual("2|88000002|InstructorClasesGrupales|Yoga|0", $"{eva.Id}|{eva.Telefono}|{eva.Tipo}|{eva.Especialidad}|{eva.AniosExperiencia}");
        Assert.IsNull(eva.SegundoApellido);
        Assert.IsNull(eva.Certificaciones);
    }

    [TestMethod]
    public void ImportarEntrenadores_ContrasenaInicial_SeGuardaConHashYSalPropiosYPermiteIniciarSesion()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConAdministrador();

        // Act: la tercera fila se rechaza, para revisar también los motivos.
        ResultadoImportacion resultado = contexto.CargaInicial.ImportarEntrenadores(Administrador, CsvEntrenadores(
                FilaEntrenador(1), FilaEntrenador(2), FilaEntrenador(3, tipo: "Nutricionista")),
            ContrasenaInicial, ContrasenaInicial);

        // Assert
        List<Entrenador> guardados = CrearContexto().Entrenadores.ObtenerEntrenadores();
        Assert.HasCount(2, guardados);
        Assert.IsTrue(guardados.All(e => ServicioContrasenas.VerificarContrasena(ContrasenaInicial, e.ContrasenaHash, e.ContrasenaSalt)));
        Assert.AreNotEqual(guardados[0].ContrasenaSalt, guardados[1].ContrasenaSalt);
        Assert.AreNotEqual(guardados[0].ContrasenaHash, guardados[1].ContrasenaHash);

        // La contraseña no aparece en el archivo guardado ni en el resumen.
        Assert.DoesNotContain(ContrasenaInicial, File.ReadAllText(ArchivoEntrenadores));
        string resumen = Importados(resultado) + Rechazos(resultado);
        Assert.DoesNotContain(ContrasenaInicial, resumen);

        SesionIniciada? sesion = CrearContexto().Cuentas.IniciarSesion("entrena.02", ContrasenaInicial);
        Assert.IsNotNull(sesion);
        Assert.AreEqual(RolAcceso.Entrenador, sesion.Rol);
    }

    [TestMethod]
    [DataRow("corta", "corta", "La contraseña debe tener al menos 8 caracteres.", DisplayName = "Muy corta")]
    [DataRow("", "", "La contraseña debe tener al menos 8 caracteres.", DisplayName = "Vacía")]
    [DataRow(ContrasenaInicial, "OtraClave2026", "La confirmación no coincide con la contraseña.", DisplayName = "Confirmación distinta")]
    public void ImportarEntrenadores_ContrasenaInicialInvalida_NoImportaNadaNiMuestraLaContrasena(
        string contrasena, string confirmacion, string mensaje)
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConAdministrador();
        string antes = Huellas();

        // Act: la contraseña se valida antes de leer el archivo, aunque este también sea inválido.
        ArgumentException error = Assert.ThrowsExactly<ArgumentException>(() =>
            contexto.CargaInicial.ImportarEntrenadores(Administrador, [], contrasena, confirmacion));

        // Assert
        Assert.AreEqual(mensaje, error.Message);
        Assert.AreEqual(antes, Huellas());
        Assert.IsEmpty(contexto.Entrenadores.ObtenerEntrenadores());
    }

    [TestMethod]
    public void ImportarEntrenadores_ColumnaDeContrasena_RechazaElArchivo()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConAdministrador();
        byte[] contenido = Csv([.. CargaInicialController.ColumnasEntrenadores, "contrasena"], FilaEntrenador(1) + ",Secreta2026");

        // Act
        ArgumentException error = Assert.ThrowsExactly<ArgumentException>(() =>
            contexto.CargaInicial.ImportarEntrenadores(Administrador, contenido, ContrasenaInicial, ContrasenaInicial));

        // Assert
        Assert.AreEqual("El encabezado contiene columnas no reconocidas: contrasena.", error.Message);
        Assert.IsFalse(File.Exists(ArchivoEntrenadores));
    }

    [TestMethod]
    public void ImportarEntrenadores_FilasInvalidas_RechazaSoloEsasFilasConSuMotivo()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConAdministrador();

        // Act
        ResultadoImportacion resultado = contexto.CargaInicial.ImportarEntrenadores(Administrador, CsvEntrenadores(
                FilaEntrenador(1),
                FilaEntrenador(2).Replace("Ficticio,Solano", ",Solano"),
                FilaEntrenador(3, tipo: "Nutricionista"),
                FilaEntrenador(4, especialidad: "Pilates"),
                FilaEntrenador(5).Replace(",5", ",cinco"),
                FilaEntrenador(6).Replace(",6", ",-1"),
                FilaEntrenador(7).Replace("8800-0007", "123"),
                FilaEntrenador(8).Replace("FIC-0008", "FIC 0008"),
                FilaEntrenador(9).Replace("1988-03-10", "1988-02-30")),
            ContrasenaInicial, ContrasenaInicial);

        // Assert
        Assert.AreEqual("2:entrena.01", Importados(resultado));
        Assert.AreEqual(
            "3|entrena.02|La columna \"primer_apellido\" es obligatoria.\n" +
            "4|entrena.03|La columna \"tipo\" tiene un valor no válido. Valores permitidos: EntrenadorPersonal, InstructorClasesGrupales.\n" +
            "5|entrena.04|La columna \"especialidad\" tiene un valor no válido. Valores permitidos: " +
            "EntrenamientoFuerza, AcondicionamientoFisico, Yoga, Zumba, Spinning, Crossfit.\n" +
            "6|entrena.05|La columna \"anios_experiencia\" debe contener un número entero, por ejemplo 12.\n" +
            "7|entrena.06|Los años de experiencia deben ser un número entero mayor o igual a cero.\n" +
            "8|entrena.07|El teléfono debe tener 8 dígitos, por ejemplo 8888-1234 o +506 8888-1234.\n" +
            "9|entrena.08|La identificación solo puede contener letras, números y guiones, con un máximo de 20 caracteres.\n" +
            "10|entrena.09|La columna \"fecha_nacimiento\" debe contener una fecha válida con formato año-mes-día, por ejemplo 1998-04-12.",
            Rechazos(resultado));
    }

    [TestMethod]
    public void ImportarEntrenadores_DuplicadosEnElArchivoYConRegistrosExistentes_LosRechaza()
    {
        // Arrange: un socio, un entrenador (ID-1) y el administrador ya existen.
        DatosFicticios.UsuariosRegistrados(Carpeta);
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1));
        ContextoBuddy contexto = CrearContextoConAdministrador();

        // Act: la identificación se compara sin guiones ni mayúsculas, igual que en el registro manual.
        ResultadoImportacion resultado = contexto.CargaInicial.ImportarEntrenadores(Administrador, CsvEntrenadores(
                FilaEntrenador(1),
                FilaEntrenador(2).Replace("FIC-0002", "fic0001"),
                FilaEntrenador(3).Replace("entrena.03", "Entrena.01"),
                FilaEntrenador(4).Replace("FIC-0004", "id1"),
                FilaEntrenador(5).Replace("entrena.05", "ficticia.uno"),
                FilaEntrenador(6).Replace("entrenador06@ejemplo.test", "dos@ejemplo.com"),
                FilaEntrenador(7).Replace("entrena.07", "admin.buddy"),
                FilaEntrenador(8).Replace("entrenador08@ejemplo.test", "ENTRENADOR1@ejemplo.com")),
            ContrasenaInicial, ContrasenaInicial);

        // Assert
        Assert.AreEqual("2:entrena.01", Importados(resultado));
        Assert.AreEqual(
            "3|entrena.02|El valor de la columna \"identificacion\" se repite en el archivo: ya aparece en la línea 2.\n" +
            "4|Entrena.01|El valor de la columna \"nombre_usuario\" se repite en el archivo: ya aparece en la línea 2.\n" +
            "5|entrena.04|La identificación ya está registrada.\n" +
            "6|ficticia.uno|El nombre de usuario ya está registrado.\n" +
            "7|entrena.06|El correo electrónico ya está registrado.\n" +
            "8|admin.buddy|El nombre de usuario ya está registrado.\n" +
            "9|entrena.08|El correo electrónico ya está registrado.",
            Rechazos(resultado));
        Assert.HasCount(2, CrearContexto().Entrenadores.ObtenerEntrenadores());
    }

    [TestMethod]
    public void ImportarEntrenadores_ErrorDeEstructura_RechazaElArchivoSinGuardarNada()
    {
        // Arrange
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1));
        ContextoBuddy contexto = CrearContextoConAdministrador();
        string antes = Huellas();

        // Act
        ArgumentException error = Assert.ThrowsExactly<ArgumentException>(() =>
            contexto.CargaInicial.ImportarEntrenadores(Administrador, CsvEntrenadores(), ContrasenaInicial, ContrasenaInicial));

        // Assert
        Assert.AreEqual(LectorCsv.MensajeSinRegistros, error.Message);
        Assert.AreEqual(antes, Huellas());
    }

    // ===================== Carga de demostración =====================

    [TestMethod]
    public void Importar_CuarentaSociosYCuarentaEntrenadores_LosRegistraTodos()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConAdministrador();
        string[] entrenadores = Filas(40, n => FilaEntrenador(n, n % 3 == 0 ? "InstructorClasesGrupales" : "EntrenadorPersonal"));

        // Act
        ResultadoImportacion socios = contexto.CargaInicial.ImportarUsuarios(Administrador, CsvUsuarios(Filas(40, FilaSocio)));
        ResultadoImportacion personal = contexto.CargaInicial.ImportarEntrenadores(
            Administrador, CsvEntrenadores(entrenadores), ContrasenaInicial, ContrasenaInicial);

        // Assert: los datos se leen de nuevo desde los archivos.
        Assert.HasCount(40, socios.Importados);
        Assert.IsEmpty(socios.Rechazados);
        Assert.HasCount(40, personal.Importados);
        Assert.IsEmpty(personal.Rechazados);

        ContextoBuddy recargado = CrearContexto();
        ReporteOperativo reporte = recargado.Reportes.ObtenerReporteOperativo(Administrador, DateTime.Today);
        Assert.AreEqual("40:40", $"{reporte.TotalSocios}:{reporte.SociosSinCuenta}");
        Assert.AreEqual("40:40", $"{reporte.TotalEntrenadores}:{reporte.EntrenadoresActivos}");
        Assert.AreEqual(27, recargado.Entrenadores.ObtenerEntrenadores().Count(e => e.Tipo == TipoEntrenador.EntrenadorPersonal));
        Assert.AreEqual(40, recargado.Usuarios.ObtenerUsuarios().Select(u => u.NombreUsuario).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        CollectionAssert.AreEqual(Enumerable.Range(1, 40).ToArray(), recargado.Entrenadores.ObtenerEntrenadores().Select(e => e.Id).ToArray());
    }

    // ===================== Permisos =====================

    [TestMethod]
    public void Importar_SinUnAdministradorActivo_LanzaUnauthorizedAccessExceptionSinGuardarNada()
    {
        // Arrange: el administrador 99 no existe.
        ContextoBuddy contexto = CrearContextoConAdministrador();
        string antes = Huellas();
        SesionIniciada[] sesiones =
        [
            new(1, RolAcceso.Usuario, "Socio"),
            new(1, RolAcceso.Entrenador, "Entrenador"),
            new(99, RolAcceso.Administrador, "Inexistente")
        ];

        // Act y Assert
        foreach (SesionIniciada sesion in sesiones)
        {
            Assert.AreEqual(CuentaController.MensajeSinPermiso, Assert.ThrowsExactly<UnauthorizedAccessException>(
                () => contexto.CargaInicial.ImportarUsuarios(sesion, CsvUsuarios(FilaSocio(1)))).Message);
            Assert.AreEqual(CuentaController.MensajeSinPermiso, Assert.ThrowsExactly<UnauthorizedAccessException>(
                () => contexto.CargaInicial.ImportarEntrenadores(sesion, CsvEntrenadores(FilaEntrenador(1)), ContrasenaInicial, ContrasenaInicial)).Message);
            Assert.AreEqual(CuentaController.MensajeSinPermiso, Assert.ThrowsExactly<UnauthorizedAccessException>(
                () => contexto.CargaInicial.ImportarRutinas(sesion, CsvRutinas(FilaRutina("R1")), CsvEjercicios(FilaEjercicio("R1")))).Message);
        }

        Assert.ThrowsExactly<ArgumentNullException>(() => contexto.CargaInicial.ImportarUsuarios(null!, CsvUsuarios(FilaSocio(1))));
        Assert.ThrowsExactly<ArgumentNullException>(() =>
            contexto.CargaInicial.ImportarEntrenadores(null!, CsvEntrenadores(FilaEntrenador(1)), ContrasenaInicial, ContrasenaInicial));
        Assert.AreEqual(antes, Huellas());
    }

    [TestMethod]
    public void Importar_AdministradorInactivo_LanzaUnauthorizedAccessException()
    {
        // Arrange
        new CuentaAccesoRepository(Carpeta).GuardarCuentas(
            [new CuentaAcceso(1, RolAcceso.Administrador, "admin.buddy", null, "hash", "sal", EstadoCuenta.Inactivo, DatosFicticios.Fecha(2026, 1, 1))]);
        ContextoBuddy contexto = CrearContexto();

        // Act y Assert
        Assert.ThrowsExactly<UnauthorizedAccessException>(() => contexto.CargaInicial.ImportarUsuarios(Administrador, CsvUsuarios(FilaSocio(1))));
        Assert.ThrowsExactly<UnauthorizedAccessException>(() =>
            contexto.CargaInicial.ImportarEntrenadores(Administrador, CsvEntrenadores(FilaEntrenador(1)), ContrasenaInicial, ContrasenaInicial));
        Assert.IsFalse(File.Exists(ArchivoUsuarios));
        Assert.IsFalse(File.Exists(ArchivoEntrenadores));
    }

    // ===================== Respaldos =====================

    [TestMethod]
    public void ImportarUsuarios_SociosRecuperadosDelRespaldo_NoImportaNada()
    {
        // Arrange: el archivo principal está dañado y los socios se recuperan de la copia de respaldo.
        DatosFicticios.UsuariosRegistrados(Carpeta);
        File.Copy(ArchivoUsuarios, ArchivoUsuarios + ".bak", overwrite: true);
        File.WriteAllText(ArchivoUsuarios, "[ dañado");
        ContextoBuddy contexto = CrearContextoConAdministrador();
        string antes = Huellas();

        // Act
        InvalidOperationException error = Assert.ThrowsExactly<InvalidOperationException>(
            () => contexto.CargaInicial.ImportarUsuarios(Administrador, CsvUsuarios(FilaSocio(1))));

        // Assert
        Assert.AreEqual("Los socios fueron recuperados desde una copia de respaldo. Por seguridad, no se permite " +
            "importar registros hasta revisar y restaurar el archivo principal.", error.Message);
        Assert.AreEqual(antes, Huellas());
        Assert.HasCount(2, contexto.Usuarios.ObtenerUsuarios());
    }

    [TestMethod]
    public void ImportarEntrenadores_EntrenadoresRecuperadosDelRespaldo_NoImportaNada()
    {
        // Arrange
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1));
        File.Copy(ArchivoEntrenadores, ArchivoEntrenadores + ".bak", overwrite: true);
        File.WriteAllText(ArchivoEntrenadores, "[ dañado");
        ContextoBuddy contexto = CrearContextoConAdministrador();
        string antes = Huellas();

        // Act
        InvalidOperationException error = Assert.ThrowsExactly<InvalidOperationException>(() =>
            contexto.CargaInicial.ImportarEntrenadores(Administrador, CsvEntrenadores(FilaEntrenador(1)), ContrasenaInicial, ContrasenaInicial));

        // Assert
        Assert.StartsWith("Los entrenadores fueron recuperados desde una copia de respaldo.", error.Message);
        Assert.AreEqual(antes, Huellas());
    }

    // ===================== Errores de guardado =====================

    [TestMethod]
    public void ImportarUsuarios_ErrorDeGuardado_SeDetieneYReportaCadaFila()
    {
        // Arrange: el archivo de socios es de solo lectura, así que el primer guardado falla.
        DatosFicticios.UsuariosRegistrados(Carpeta);
        ContextoBuddy contexto = CrearContextoConAdministrador();
        ImportacionInterrumpidaException? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoUsuarios, () =>
            error = Assert.ThrowsExactly<ImportacionInterrumpidaException>(() =>
                contexto.CargaInicial.ImportarUsuarios(Administrador, CsvUsuarios(
                    FilaSocio(1), "Fecha Mal,fecha.mal,ayer,60,1.60,fecha.mal@ejemplo.test", FilaSocio(2), FilaSocio(3)))));

        // Assert: el mensaje no expone rutas ni detalles internos; el error original se conserva para registrarlo.
        Assert.IsNotNull(error);
        Assert.AreEqual("La importación se detuvo en la línea 2 porque no se pudieron guardar los datos. " +
            "Se importaron 0 registros antes del error; las filas siguientes no se procesaron.", error.Message);
        Assert.AreEqual(2, error.Linea);
        Assert.IsTrue(error.InnerException is IOException or UnauthorizedAccessException);
        Assert.IsEmpty(error.Resultado.Importados);
        Assert.AreEqual(
            $"2|socio.01|{CargaInicialController.MotivoErrorDeGuardado}\n" +
            "3|fecha.mal|La columna \"fecha_nacimiento\" debe contener una fecha válida con formato año-mes-día, por ejemplo 1998-04-12.\n" +
            "4|socio.02|No se procesó porque la importación se detuvo en la línea 2.\n" +
            "5|socio.03|No se procesó porque la importación se detuvo en la línea 2.",
            Rechazos(error.Resultado));
        Assert.HasCount(2, contexto.Usuarios.ObtenerUsuarios());
        Assert.HasCount(2, CrearContexto().Usuarios.ObtenerUsuarios());
    }

    [TestMethod]
    public void ImportarEntrenadores_ErrorDeGuardado_SeDetieneSinDejarElEntrenadorEnMemoria()
    {
        // Arrange
        DatosFicticios.GuardarEntrenadores(Carpeta, DatosFicticios.EntrenadorFicticio(1));
        ContextoBuddy contexto = CrearContextoConAdministrador();
        ImportacionInterrumpidaException? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoEntrenadores, () =>
            error = Assert.ThrowsExactly<ImportacionInterrumpidaException>(() =>
                contexto.CargaInicial.ImportarEntrenadores(Administrador, CsvEntrenadores(FilaEntrenador(1)), ContrasenaInicial, ContrasenaInicial)));

        // Assert
        Assert.IsNotNull(error);
        Assert.AreEqual($"2|entrena.01|{CargaInicialController.MotivoErrorDeGuardado}", Rechazos(error.Resultado));
        Assert.DoesNotContain(ContrasenaInicial, error.Message);
        Assert.HasCount(1, contexto.Entrenadores.ObtenerEntrenadores());
    }

    // ===================== Rutinas =====================

    private string ArchivoRutinas => Path.Combine(Carpeta, "rutinas.json");

    private static byte[] CsvRutinas(params string[] filas) => Csv(CargaInicialController.ColumnasRutinas, filas);

    private static byte[] CsvEjercicios(params string[] filas) => Csv(CargaInicialController.ColumnasEjerciciosRutina, filas);

    private static string FilaRutina(string clave, string entrenador = "entrena.01", string nombre = "") =>
        $"{clave},{entrenador},{(nombre.Length == 0 ? "Rutina " + clave : nombre)},DesarrolloFuerza,Intermedio,Rutina ficticia {clave},60";

    private static string FilaEjercicio(string clave, string dia = "Lunes", int orden = 1, string ejercicio = "Sentadillas") =>
        $"{clave},{dia},{orden},{ejercicio},4,10,90,,";

    // Contexto con administrador, el entrenador personal entrena.01 y el instructor de clases entrena.02.
    private ContextoBuddy CrearContextoConEntrenadores()
    {
        ContextoBuddy contexto = CrearContextoConAdministrador();
        contexto.CargaInicial.ImportarEntrenadores(Administrador,
            CsvEntrenadores(FilaEntrenador(1), FilaEntrenador(2, "InstructorClasesGrupales", "Yoga")), ContrasenaInicial, ContrasenaInicial);
        return contexto;
    }

    [TestMethod]
    public void ImportarRutinas_ArchivosValidos_CreaLasRutinasConSusEjerciciosDiasYDescripcionesDelCatalogo()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConEntrenadores();

        // Act: los ejercicios pueden venir desordenados y con otra escritura del nombre del catálogo.
        ResultadoImportacion resultado = contexto.CargaInicial.ImportarRutinas(Administrador,
            CsvRutinas(FilaRutina("R1", nombre: "Fuerza básica"), FilaRutina("r2", "ENTRENA.01")),
            CsvEjercicios(
                "R1,Miercoles,1,press de banca,3,8,120,40.5,Bajar lento",
                FilaEjercicio("R1", "Lunes", 2, "Peso muerto"),
                FilaEjercicio("R1", "Lunes", 1, " sentadillas "),
                FilaEjercicio("R2", "Viernes")));

        // Assert: se leen de nuevo desde los archivos.
        Assert.AreEqual("2:R1,3:r2", Importados(resultado));
        Assert.IsEmpty(resultado.Rechazados);

        List<Rutina> guardadas = CrearContexto().Rutinas.ObtenerRutinas();
        Assert.HasCount(2, guardadas);
        Rutina fuerza = guardadas[0];
        Assert.AreEqual("Fuerza básica|DesarrolloFuerza|Intermedio|60|1|Activa|Lunes,Miercoles",
            $"{fuerza.Nombre}|{fuerza.Objetivo}|{fuerza.Dificultad}|{fuerza.DuracionMinutos}|{fuerza.IdEntrenadorCreador}|" +
            $"{fuerza.Estado}|{string.Join(',', fuerza.DiasEntrenamiento)}");
        Assert.AreEqual("Lunes 1 Sentadillas 4x10 90s |Lunes 2 Peso muerto 4x10 90s |Miercoles 1 Press de banca 3x8 120s 40.5|",
            string.Concat(fuerza.Ejercicios.Select(e =>
                $"{e.Dia} {e.Orden} {e.Nombre} {e.Series}x{e.Repeticiones} {e.DescansoSegundos}s " +
                $"{e.PesoRecomendadoKg?.ToString(System.Globalization.CultureInfo.InvariantCulture)}|")));
        Assert.AreEqual("Bajar lento", fuerza.Ejercicios[2].Indicaciones);
        EjercicioCatalogo sentadillas = contexto.CatalogoEjercicios.ObtenerEjercicios().First(e => e.Nombre == "Sentadillas");
        Assert.AreEqual(sentadillas.Descripcion, fuerza.Ejercicios[0].Descripcion);
        Assert.AreEqual("Rutina r2|Viernes", $"{guardadas[1].Nombre}|{string.Join(',', guardadas[1].DiasEntrenamiento)}");
    }

    [TestMethod]
    public void ImportarRutinas_RegistrosInvalidos_RechazaLaRutinaCompletaConSuMotivo()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConEntrenadores();
        string[] rutinas =
        [
            FilaRutina("R1"),
            FilaRutina("R2", "no.existe"),
            FilaRutina("R3", "entrena.02"),
            FilaRutina("R4"),
            FilaRutina("R5"),
            FilaRutina("R6"),
            FilaRutina("R1", nombre: "Otra"),
            FilaRutina("R8", nombre: "Rutina R1"),
            "R9,entrena.01,Objetivo malo,Correr,Intermedio,Descripción,60",
            ",entrena.01,Sin clave,DesarrolloFuerza,Intermedio,Descripción,60",
            "R11,entrena.01,Faltan valores"
        ];
        string[] ejercicios =
        [
            FilaEjercicio("R1"), FilaEjercicio("R2"), FilaEjercicio("R3"),
            FilaEjercicio("R4", ejercicio: "Salto mortal"),
            "R5,Lunes,1,Sentadillas,tres,10,90,,",
            FilaEjercicio("R8"), FilaEjercicio("R9"),
            FilaEjercicio("R99"), FilaEjercicio(""), FilaEjercicio("R11")
        ];

        // Act
        ResultadoImportacion resultado = contexto.CargaInicial.ImportarRutinas(Administrador, CsvRutinas(rutinas), CsvEjercicios(ejercicios));

        // Assert: R6 no tiene ejercicios; R1 y "Rutina R1" se repiten; las tres últimas filas son ejercicios sin rutina.
        Assert.AreEqual("2:R1", Importados(resultado));
        static bool SinRutina(RegistroRechazado r) => r.Motivo.EndsWith(CargaInicialController.MotivoEjercicioSinRutina);
        Dictionary<int, string> motivos = resultado.Rechazados.Where(r => !SinRutina(r))
            .ToDictionary(r => r.Linea, r => $"{r.Identificador}|{r.Motivo}");
        StringAssert.StartsWith(motivos[3], "R2|No existe un entrenador con el nombre de usuario \"no.existe\".");
        StringAssert.StartsWith(motivos[4], "R3|Solo un entrenador personal puede crear rutinas");
        StringAssert.Contains(motivos[5], "no está disponible en el catálogo");
        StringAssert.StartsWith(motivos[6], "R5|Archivo de ejercicios, línea 6: La columna \"series\" debe contener un número entero");
        Assert.AreEqual("R6|La rutina no tiene ejercicios en el archivo de ejercicios.", motivos[7]);
        Assert.AreEqual("R1|El valor de la columna \"clave\" se repite en el archivo: ya aparece en la línea 2.", motivos[8]);
        Assert.AreEqual("R8|El valor de la columna \"entrenador y nombre\" se repite en el archivo: ya aparece en la línea 2.", motivos[9]);
        StringAssert.StartsWith(motivos[10], "R9|La columna \"objetivo\" tiene un valor no válido.");
        StringAssert.StartsWith(motivos[11], "|La columna \"clave\" es obligatoria.");
        StringAssert.StartsWith(motivos[12], "|La fila tiene 3 valores");
        Assert.AreEqual(
            $"9|R99|Archivo de ejercicios, línea 9: {CargaInicialController.MotivoEjercicioSinRutina}\n" +
            $"10||Archivo de ejercicios, línea 10: {CargaInicialController.MotivoEjercicioSinRutina}\n" +
            $"11|R11|Archivo de ejercicios, línea 11: {CargaInicialController.MotivoEjercicioSinRutina}",
            string.Join('\n', resultado.Rechazados.Where(SinRutina).Select(r => $"{r.Linea}|{r.Identificador}|{r.Motivo}")));
        Assert.AreEqual(14, resultado.TotalProcesados);
        Assert.HasCount(1, CrearContexto().Rutinas.ObtenerRutinas());
    }

    [TestMethod]
    public void ImportarRutinas_RutinaConElMismoNombreDelMismoEntrenador_LaRechazaYConservaLosDatos()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConEntrenadores();
        contexto.CargaInicial.ImportarRutinas(Administrador, CsvRutinas(FilaRutina("R1", nombre: "Fuerza Básica")), CsvEjercicios(FilaEjercicio("R1")));
        string antes = Huellas();

        // Act
        ResultadoImportacion resultado = contexto.CargaInicial.ImportarRutinas(Administrador,
            CsvRutinas(FilaRutina("A", nombre: " fuerza basica ")), CsvEjercicios(FilaEjercicio("A", "Martes")));

        // Assert
        Assert.AreEqual("2|A|El entrenador ya tiene una rutina activa con ese nombre.", Rechazos(resultado));
        Assert.AreEqual(antes, Huellas());
        Assert.AreEqual("Lunes", string.Join(',', CrearContexto().Rutinas.ObtenerRutinas().Single().DiasEntrenamiento));
    }

    [TestMethod]
    public void ImportarRutinas_ErrorDeEstructura_RechazaAmbosArchivosSinGuardarNada()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConEntrenadores();
        string antes = Huellas();

        // Act
        ArgumentException malFormada = Assert.ThrowsExactly<ArgumentException>(() => contexto.CargaInicial.ImportarRutinas(
            Administrador, CsvRutinas(FilaRutina("R1")), CsvEjercicios(FilaEjercicio("R1"), "R1,Lunes,2")));
        ArgumentException sinColumnas = Assert.ThrowsExactly<ArgumentException>(() => contexto.CargaInicial.ImportarRutinas(
            Administrador, Encoding.UTF8.GetBytes("clave,nombre\nR1,Rutina"), CsvEjercicios(FilaEjercicio("R1"))));
        ArgumentException vacio = Assert.ThrowsExactly<ArgumentException>(() => contexto.CargaInicial.ImportarRutinas(
            Administrador, CsvRutinas(FilaRutina("R1")), []));

        // Assert
        Assert.AreEqual("Archivo de ejercicios, línea 3: La fila tiene 3 valores y el encabezado define 9 columnas.", malFormada.Message);
        StringAssert.StartsWith(sinColumnas.Message, "Archivo de rutinas: Faltan columnas obligatorias en el encabezado: entrenador,");
        Assert.AreEqual($"Archivo de ejercicios: {LectorCsv.MensajeArchivoVacio}", vacio.Message);
        Assert.ThrowsExactly<ArgumentNullException>(() => contexto.CargaInicial.ImportarRutinas(Administrador, null!, CsvEjercicios(FilaEjercicio("R1"))));
        Assert.AreEqual(antes, Huellas());
    }

    [TestMethod]
    public void ImportarRutinas_RutinasRecuperadasDelRespaldo_NoImportaNada()
    {
        // Arrange
        ContextoBuddy inicial = CrearContextoConEntrenadores();
        inicial.CargaInicial.ImportarRutinas(Administrador, CsvRutinas(FilaRutina("R1")), CsvEjercicios(FilaEjercicio("R1")));
        File.Copy(ArchivoRutinas, ArchivoRutinas + ".bak", overwrite: true);
        File.WriteAllText(ArchivoRutinas, "[ dañado");
        ContextoBuddy contexto = CrearContexto();
        string antes = Huellas();

        // Act
        InvalidOperationException error = Assert.ThrowsExactly<InvalidOperationException>(() =>
            contexto.CargaInicial.ImportarRutinas(Administrador, CsvRutinas(FilaRutina("R2")), CsvEjercicios(FilaEjercicio("R2"))));

        // Assert
        Assert.StartsWith("Las rutinas fueron recuperadas desde una copia de respaldo.", error.Message);
        Assert.AreEqual(antes, Huellas());
    }

    [TestMethod]
    public void ImportarRutinas_ErrorDeGuardado_SeDetieneYReportaCadaRutina()
    {
        // Arrange
        ContextoBuddy contexto = CrearContextoConEntrenadores();
        contexto.CargaInicial.ImportarRutinas(Administrador, CsvRutinas(FilaRutina("R1")), CsvEjercicios(FilaEjercicio("R1")));
        ImportacionInterrumpidaException? error = null;

        // Act
        ConArchivoDeSoloLectura(ArchivoRutinas, () =>
            error = Assert.ThrowsExactly<ImportacionInterrumpidaException>(() => contexto.CargaInicial.ImportarRutinas(
                Administrador, CsvRutinas(FilaRutina("R2"), FilaRutina("R3")), CsvEjercicios(FilaEjercicio("R2"), FilaEjercicio("R3")))));

        // Assert
        Assert.IsNotNull(error);
        Assert.AreEqual($"2|R2|{CargaInicialController.MotivoErrorDeGuardado}\n" +
            "3|R3|No se procesó porque la importación se detuvo en la línea 2.", Rechazos(error.Resultado));
        Assert.HasCount(1, contexto.Rutinas.ObtenerRutinas());
    }

    [TestMethod]
    public void Importar_CuarentaRutinas_LasRegistraTodas()
    {
        // Arrange: 40 rutinas de dos días con tres ejercicios cada una, repartidas entre dos entrenadores personales.
        ContextoBuddy contexto = CrearContextoConAdministrador();
        contexto.CargaInicial.ImportarEntrenadores(Administrador, CsvEntrenadores(FilaEntrenador(1), FilaEntrenador(3)), ContrasenaInicial, ContrasenaInicial);
        string[] rutinas = Filas(40, n => FilaRutina($"R{n}", n % 2 == 0 ? "entrena.01" : "entrena.03"));
        string[] ejercicios = Enumerable.Range(1, 40).SelectMany(n => new[]
        {
            FilaEjercicio($"R{n}", "Lunes", 1, "Sentadillas"),
            FilaEjercicio($"R{n}", "Lunes", 2, "Flexiones"),
            FilaEjercicio($"R{n}", "Jueves", 1, "Caminata rápida")
        }).ToArray();

        // Act
        ResultadoImportacion resultado = contexto.CargaInicial.ImportarRutinas(Administrador, CsvRutinas(rutinas), CsvEjercicios(ejercicios));

        // Assert
        Assert.HasCount(40, resultado.Importados);
        Assert.IsEmpty(resultado.Rechazados);
        List<Rutina> guardadas = CrearContexto().Rutinas.ObtenerRutinas();
        Assert.HasCount(40, guardadas);
        Assert.IsTrue(guardadas.All(r => r.Ejercicios.Count == 3 && r.Estado == EstadoRutina.Activa));
    }
}
