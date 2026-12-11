using Buddy.Controllers;
using Buddy.Models;
using Buddy.Servicios;
using Buddy.Tests.Infraestructura;

namespace Buddy.Tests.Servicios;

/// <summary>
/// Pruebas de <see cref="AccesoBuddy"/>: validación de la carpeta de datos, carpetas protegidas,
/// bloqueo de múltiples instancias, exclusión mutua, concurrencia de lecturas y escrituras,
/// referencias que no pueden salir de una operación, operaciones anidadas, errores,
/// cancelación y liberación.
/// </summary>
[TestClass]
public sealed class AccesoBuddyTests : PruebaConDatosTemporales
{
    // Límite para que una prueba de concurrencia falle en lugar de quedarse esperando.
    private static readonly TimeSpan limite = TimeSpan.FromSeconds(20);

    private string ArchivoBloqueo => Path.Combine(Carpeta, AccesoBuddy.NombreArchivoBloqueo);

    private static Task<Usuario> RegistrarUsuarioAsync(AccesoBuddy acceso, int numero) =>
        acceso.EjecutarAsync(c => DatosFicticios.RegistrarUsuario(
            c.Usuarios, nombreUsuario: $"socio.{numero}", correo: $"socio{numero}@ejemplo.com"));

    private static async Task<T> ConLimite<T>(Task<T> tarea)
    {
        Task terminada = await Task.WhenAny(tarea, Task.Delay(limite));
        Assert.AreSame(tarea, terminada, "La operación no terminó dentro del tiempo límite.");
        return await tarea;
    }

    // ===================== Carpeta de datos =====================

    [TestMethod]
    [DataRow("", "Debe indicar la carpeta de datos.")]
    [DataRow("   ", "Debe indicar la carpeta de datos.")]
    [DataRow("datos-relativos", "La carpeta de datos debe ser una ruta absoluta.")]
    public void Constructor_CarpetaInvalida_LanzaArgumentException(string carpeta, string mensaje)
    {
        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => new AccesoBuddy(carpeta));

        // Assert
        StringAssert.StartsWith(error.Message, mensaje);
        Assert.IsFalse(Directory.Exists(Path.Combine(Environment.CurrentDirectory, "datos-relativos")));
    }

    [TestMethod]
    [DataRow("igual")]
    [DataRow("dentro")]
    [DataRow("contiene")]
    public void Constructor_CarpetaProtegida_SeRechazaSinCrearArchivos(string relacion)
    {
        // Arrange
        string protegida = Subcarpeta("protegida");
        Directory.CreateDirectory(protegida);
        string carpeta = relacion switch
        {
            "igual" => protegida + Path.DirectorySeparatorChar,
            "dentro" => Path.Combine(protegida.ToUpperInvariant(), "datos"),
            _ => Carpeta
        };

        // Act
        var error = Assert.ThrowsExactly<ArgumentException>(() => new AccesoBuddy(carpeta, [protegida]));

        // Assert
        StringAssert.StartsWith(error.Message, "La carpeta de datos no puede coincidir con una carpeta protegida");
        Assert.IsFalse(Directory.Exists(Path.Combine(protegida, "datos")));
        Assert.IsFalse(File.Exists(Path.Combine(protegida, AccesoBuddy.NombreArchivoBloqueo)));
        Assert.IsFalse(File.Exists(ArchivoBloqueo));
    }

    [TestMethod]
    public void Constructor_CarpetaConNombreParecidoALaProtegida_SePermite()
    {
        // Arrange: "BuddyWeb" no está dentro de "Buddy" aunque empiece igual.
        string protegida = Subcarpeta("Buddy");
        Directory.CreateDirectory(protegida);

        // Act
        using var acceso = new AccesoBuddy(Subcarpeta("BuddyWeb"), [protegida]);

        // Assert
        Assert.AreEqual(Subcarpeta("BuddyWeb"), acceso.CarpetaDatos);
        Assert.IsTrue(File.Exists(Path.Combine(Subcarpeta("BuddyWeb"), AccesoBuddy.NombreArchivoBloqueo)));
    }

    [TestMethod]
    public void Constructor_CarpetaProtegidaRelativa_LanzaArgumentException()
    {
        // Act y Assert
        Assert.ThrowsExactly<ArgumentException>(() => new AccesoBuddy(Carpeta, ["relativa"]));
    }

    [TestMethod]
    public async Task Constructor_NoCargaLosDatosHastaLaPrimeraOperacion()
    {
        // Arrange: el archivo dañado solo se detecta al cargar los datos.
        await File.WriteAllTextAsync(Path.Combine(Carpeta, "usuarios.json"), "[ dañado");

        // Act
        using var acceso = new AccesoBuddy(Carpeta);
        var error = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => acceso.EjecutarAsync(c => c.Usuarios.ObtenerUsuarios()));

        // Assert
        StringAssert.Contains(error.Message, "no existe una copia de respaldo");
    }

    // ===================== Bloqueo de instancias =====================

    [TestMethod]
    public void SegundaInstancia_MismaCarpeta_SeRechaza()
    {
        // Arrange
        using var primera = new AccesoBuddy(Carpeta);

        // Act: la misma carpeta escrita de otra forma también queda bloqueada.
        var error = Assert.ThrowsExactly<InvalidOperationException>(
            () => new AccesoBuddy(Carpeta.ToUpperInvariant() + Path.DirectorySeparatorChar));

        // Assert
        Assert.AreEqual(AccesoBuddy.MensajeCarpetaEnUso, error.Message);
        Assert.IsTrue(File.Exists(ArchivoBloqueo));
    }

    [TestMethod]
    public void Liberar_EliminaElBloqueoYPermiteAbrirOtraInstancia()
    {
        // Arrange
        var primera = new AccesoBuddy(Carpeta);

        // Act
        primera.Dispose();
        bool bloqueoEliminado = !File.Exists(ArchivoBloqueo);
        using var segunda = new AccesoBuddy(Carpeta);

        // Assert
        Assert.IsTrue(bloqueoEliminado);
        Assert.IsTrue(File.Exists(ArchivoBloqueo));
    }

    [TestMethod]
    public void Instancias_EnCarpetasDiferentes_PuedenConvivir()
    {
        // Act
        using var primera = new AccesoBuddy(Subcarpeta("uno"));
        using var segunda = new AccesoBuddy(Subcarpeta("dos"));

        // Assert
        Assert.AreNotEqual(primera.CarpetaDatos, segunda.CarpetaDatos);
    }

    // ===================== Operaciones =====================

    [TestMethod]
    public async Task EjecutarAsync_DevuelveElResultadoYGuardaEnLaCarpeta()
    {
        // Arrange
        using var acceso = new AccesoBuddy(Carpeta);

        // Act
        Usuario usuario = await RegistrarUsuarioAsync(acceso, 1);
        int cantidad = await acceso.EjecutarAsync(c => c.Usuarios.ObtenerUsuarios().Count);

        // Assert
        Assert.AreEqual(1, usuario.Id);
        Assert.AreEqual(1, cantidad);
        Assert.IsTrue(File.Exists(Path.Combine(Carpeta, "usuarios.json")));
    }

    [TestMethod]
    public async Task EjecutarAsync_SinResultado_EjecutaLaOperacion()
    {
        // Arrange
        using var acceso = new AccesoBuddy(Carpeta);
        Usuario usuario = await RegistrarUsuarioAsync(acceso, 1);

        // Act
        await acceso.EjecutarAsync(c => DatosFicticios.ActualizarUsuario(
            c.Usuarios, usuario.Id, nombreUsuario: "socio.1", correo: "nuevo@ejemplo.com"));

        // Assert
        Assert.AreEqual("nuevo@ejemplo.com",
            await acceso.EjecutarAsync(c => c.Usuarios.ObtenerUsuarios().Single().CorreoElectronico));
    }

    [TestMethod]
    public async Task EjecutarAsync_OperacionNula_LanzaArgumentNullException()
    {
        // Arrange
        using var acceso = new AccesoBuddy(Carpeta);

        // Act y Assert
        Assert.ThrowsExactly<ArgumentNullException>(() => acceso.EjecutarAsync<int>(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => acceso.EjecutarAsync((Action<ContextoBuddy>)null!));
        Assert.AreEqual(0, await acceso.EjecutarAsync(c => c.Usuarios.ObtenerUsuarios().Count));
    }

    [TestMethod]
    public async Task EjecutarAsync_ErrorDeNegocio_SePropagaYLiberaElTurno()
    {
        // Arrange
        using var acceso = new AccesoBuddy(Carpeta);
        await RegistrarUsuarioAsync(acceso, 1);

        // Act
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => RegistrarUsuarioAsync(acceso, 1));
        Usuario segundo = await ConLimite(RegistrarUsuarioAsync(acceso, 2));

        // Assert
        Assert.AreEqual(2, segundo.Id);
    }

    [TestMethod]
    public async Task EjecutarAsync_DatosQueNoSePuedenCargar_ReintentaEnLaSiguienteOperacion()
    {
        // Arrange
        string archivo = Path.Combine(Carpeta, "usuarios.json");
        await File.WriteAllTextAsync(archivo, "[ dañado");
        using var acceso = new AccesoBuddy(Carpeta);
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => RegistrarUsuarioAsync(acceso, 1));

        // Act: una vez corregido el archivo, la carga se vuelve a intentar.
        File.Delete(archivo);
        Usuario usuario = await ConLimite(RegistrarUsuarioAsync(acceso, 1));

        // Assert
        Assert.AreEqual(1, usuario.Id);
    }

    [TestMethod]
    public async Task ListaDevuelta_ModificarlaNoAfectaLosDatos()
    {
        // Arrange
        using var acceso = new AccesoBuddy(Carpeta);
        await RegistrarUsuarioAsync(acceso, 1);

        // Act
        List<Usuario> lista = await acceso.EjecutarAsync(c => c.Usuarios.ObtenerUsuarios());
        lista.Clear();

        // Assert
        Assert.AreEqual(1, await acceso.EjecutarAsync(c => c.Usuarios.ObtenerUsuarios().Count));
    }

    // ===================== Concurrencia =====================

    [TestMethod]
    public async Task RegistrosSimultaneos_GeneranIdentificadoresUnicosYUnArchivoCoherente()
    {
        // Arrange
        const int cantidad = 50;
        int[] ids;

        // Act
        using (var acceso = new AccesoBuddy(Carpeta))
        {
            Usuario[] usuarios = await ConLimite(Task.WhenAll(
                Enumerable.Range(1, cantidad).Select(n => Task.Run(() => RegistrarUsuarioAsync(acceso, n)))));
            ids = usuarios.Select(u => u.Id).ToArray();
        }

        using var recargado = new AccesoBuddy(Carpeta);
        List<Usuario> guardados = await recargado.EjecutarAsync(c => c.Usuarios.ObtenerUsuarios());

        // Assert
        CollectionAssert.AreEquivalent(Enumerable.Range(1, cantidad).ToArray(), ids);
        Assert.HasCount(cantidad, guardados);
        Assert.AreEqual(cantidad, guardados.Select(u => u.NombreUsuario).Distinct().Count());
    }

    [TestMethod]
    public async Task LecturasYEscriturasSimultaneas_NuncaSeEjecutanALaVez()
    {
        // Arrange
        using var acceso = new AccesoBuddy(Carpeta);
        int activas = 0;
        int maximo = 0;

        int Medir(Func<int> trabajo)
        {
            int actuales = Interlocked.Increment(ref activas);
            InterlockedMax(ref maximo, actuales);
            Thread.Sleep(2);
            int resultado = trabajo();
            Interlocked.Decrement(ref activas);
            return resultado;
        }

        // Act: escrituras y lecturas intercaladas desde hilos distintos.
        IEnumerable<Task<int>> tareas = Enumerable.Range(1, 40).Select(n => Task.Run(() => n % 2 == 0
            ? acceso.EjecutarAsync(c => Medir(() => DatosFicticios.RegistrarUsuario(
                c.Usuarios, nombreUsuario: $"socio.{n}", correo: $"socio{n}@ejemplo.com").Id))
            : acceso.EjecutarAsync(c => Medir(() => c.Usuarios.ObtenerUsuarios().Count))));
        int[] resultados = await ConLimite(Task.WhenAll(tareas));

        // Assert
        Assert.AreEqual(1, maximo);
        Assert.IsTrue(resultados.All(r => r >= 0 && r <= 20));
        Assert.AreEqual(20, await acceso.EjecutarAsync(c => c.Usuarios.ObtenerUsuarios().Count));
    }

    private static void InterlockedMax(ref int destino, int valor)
    {
        int actual;
        do
        {
            actual = Volatile.Read(ref destino);
            if (valor <= actual)
                return;
        }
        while (Interlocked.CompareExchange(ref destino, valor, actual) != actual);
    }

    [TestMethod]
    public async Task EsperaDelTurno_SePuedeCancelar()
    {
        // Arrange: una operación retiene el turno hasta que la prueba la libera.
        using var acceso = new AccesoBuddy(Carpeta);
        using var enCurso = new ManualResetEventSlim();
        using var continuar = new ManualResetEventSlim();
        Task<int> ocupada = Task.Run(() => acceso.EjecutarAsync(c =>
        {
            enCurso.Set();
            continuar.Wait(limite);
            return 1;
        }));
        Assert.IsTrue(enCurso.Wait(limite));
        using var cancelacion = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        // Act
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => acceso.EjecutarAsync(c => c.Usuarios.ObtenerUsuarios().Count, cancelacion.Token));
        continuar.Set();

        // Assert
        Assert.AreEqual(1, await ConLimite(ocupada));
        Assert.AreEqual(0, await ConLimite(acceso.EjecutarAsync(c => c.Usuarios.ObtenerUsuarios().Count)));
    }

    // ===================== Referencias que no deben salir =====================

    [TestMethod]
    public async Task ContextoGuardadoFueraDeLaOperacion_NoSePuedeUsar()
    {
        // Arrange
        using var acceso = new AccesoBuddy(Carpeta);
        ContextoBuddy? guardado = null;

        // Act
        await acceso.EjecutarAsync(c => { guardado = c; });
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => guardado!.Usuarios);

        // Assert
        Assert.AreEqual(ContextoBuddy.MensajeFueraDeOperacion, error.Message);
    }

    [TestMethod]
    public async Task TareaIniciadaDentroDeLaOperacion_NoPuedeUsarElContextoDespues()
    {
        // Arrange
        using var acceso = new AccesoBuddy(Carpeta);
        var terminada = new TaskCompletionSource();
        Task<UsuarioController>? tarea = null;

        // Act: la tarea hereda el flujo de la operación, pero se ejecuta cuando ya terminó.
        await acceso.EjecutarAsync(c =>
        {
            tarea = Task.Run(async () =>
            {
                await terminada.Task;
                return c.Usuarios;
            });
        });
        terminada.SetResult();

        // Assert
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => ConLimite(tarea!));
    }

    [TestMethod]
    [DataRow("contexto")]
    [DataRow("controlador")]
    [DataRow("notificador")]
    [DataRow("tarea")]
    [DataRow("delegado")]
    [DataRow("consulta")]
    public async Task ResultadoQuePermiteAccesoSinSincronizar_SeRechaza(string tipo)
    {
        // Arrange
        using var acceso = new AccesoBuddy(Carpeta);
        Func<ContextoBuddy, object> operacion = tipo switch
        {
            "contexto" => c => c,
            "controlador" => c => c.Usuarios,
            "notificador" => c => c.NotificadorLogros,
            "tarea" => c => Task.FromResult(c.Usuarios.ObtenerUsuarios()),
            "delegado" => c => new Func<int>(() => c.Usuarios.ObtenerUsuarios().Count),
            _ => c => c.Usuarios.ObtenerUsuarios().Select(u => u.Id)
        };

        // Act
        var error = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => acceso.EjecutarAsync(operacion));

        // Assert: el turno queda libre después del rechazo.
        Assert.AreEqual(AccesoBuddy.MensajeResultadoNoPermitido, error.Message);
        Assert.AreEqual(0, await ConLimite(acceso.EjecutarAsync(c => c.Usuarios.ObtenerUsuarios().Count)));
    }

    [TestMethod]
    public async Task ResultadosMaterializados_SePermiten()
    {
        // Arrange
        using var acceso = new AccesoBuddy(Carpeta);
        await RegistrarUsuarioAsync(acceso, 1);

        // Act
        int[] arreglo = await acceso.EjecutarAsync(c => c.Usuarios.ObtenerUsuarios().Select(u => u.Id).ToArray());
        IReadOnlyList<Insignia> catalogo = await acceso.EjecutarAsync(c => c.Insignias.ObtenerCatalogo());
        string texto = await acceso.EjecutarAsync(c => c.Usuarios.ObtenerUsuarios().Single().NombreUsuario);

        // Assert
        CollectionAssert.AreEqual(new[] { 1 }, arreglo);
        Assert.IsNotEmpty(catalogo);
        Assert.AreEqual("socio.1", texto);
    }

    [TestMethod]
    public async Task OperacionAnidada_SeRechazaSinBloquearLaAplicacion()
    {
        // Arrange
        using var acceso = new AccesoBuddy(Carpeta);
        Exception? anidada = null;

        // Act
        await ConLimite(acceso.EjecutarAsync(c =>
        {
            anidada = Assert.ThrowsExactly<InvalidOperationException>(
                () => acceso.EjecutarAsync(otro => otro.Usuarios.ObtenerUsuarios().Count));
            return 0;
        }));

        // Assert
        Assert.AreEqual(AccesoBuddy.MensajeOperacionAnidada, anidada?.Message);
        Assert.AreEqual(0, await ConLimite(acceso.EjecutarAsync(c => c.Usuarios.ObtenerUsuarios().Count)));
    }

    // ===================== Liberación =====================

    [TestMethod]
    public async Task Liberar_EsperaLaOperacionEnCursoYRechazaLasSiguientes()
    {
        // Arrange
        var acceso = new AccesoBuddy(Carpeta);
        using var enCurso = new ManualResetEventSlim();
        Task<Usuario> operacion = Task.Run(() => acceso.EjecutarAsync(c =>
        {
            enCurso.Set();
            Thread.Sleep(200);
            return DatosFicticios.RegistrarUsuario(c.Usuarios);
        }));
        Assert.IsTrue(enCurso.Wait(limite));

        // Act
        acceso.Dispose();
        acceso.Dispose();

        // Assert
        Assert.AreEqual(1, (await ConLimite(operacion)).Id);
        Assert.ThrowsExactly<ObjectDisposedException>(() => acceso.EjecutarAsync(c => 0));
        Assert.IsFalse(File.Exists(ArchivoBloqueo));
    }

    [TestMethod]
    public async Task Liberar_DentroDeUnaOperacion_SeRechaza()
    {
        // Arrange
        using var acceso = new AccesoBuddy(Carpeta);

        // Act
        Exception? error = null;
        await acceso.EjecutarAsync(c => { error = Assert.ThrowsExactly<InvalidOperationException>(acceso.Dispose); });

        // Assert
        Assert.AreEqual(AccesoBuddy.MensajeOperacionAnidada, error?.Message);
        Assert.IsTrue(File.Exists(ArchivoBloqueo));
    }
}
