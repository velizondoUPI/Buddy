using System.Globalization;
using Buddy.Servicios;
using Microsoft.AspNetCore.Localization;

namespace Buddy.Web.Configuracion;

/// <summary>
/// Registra los servicios de Buddy en Buddy.Web.
/// </summary>
public static class ConfiguracionBuddy
{
    // Carpeta propia de Buddy.Web y carpeta de los datos de Windows Forms, que nunca se usa.
    private const string CarpetaWeb = "BuddyWeb";
    private const string CarpetaWindowsForms = "Buddy";
    private const string ArchivoSolucion = "Buddy.slnx";

    /// <summary>
    /// Registra el acceso sincronizado a los datos y la cultura de la interfaz.
    /// <para>
    /// Solo se registra <see cref="AccesoBuddy"/>. El contexto, los controladores y los repositorios
    /// no se registran, para que ningún componente pueda usarlos sin sincronización.
    /// </para>
    /// </summary>
    public static WebApplicationBuilder AgregarBuddy(this WebApplicationBuilder builder)
    {
        OpcionesBuddy opciones = builder.Configuration.GetSection(OpcionesBuddy.Seccion).Get<OpcionesBuddy>()
            ?? new OpcionesBuddy();

        string carpetaDatos = ResolverCarpetaDatos(opciones.CarpetaDatos);
        IReadOnlyList<string> carpetasProtegidas = ObtenerCarpetasProtegidas(builder.Environment.ContentRootPath);

        // Singleton: las listas en memoria de los controladores son la fuente de verdad de todas
        // las sesiones. El contenedor crea la instancia y la libera al detenerse, soltando el bloqueo.
        builder.Services.AddSingleton(_ => new AccesoBuddy(carpetaDatos, carpetasProtegidas));

        ConfigurarCultura(builder.Services, opciones.Cultura);

        return builder;
    }


    private static string ResolverCarpetaDatos(string? configurada) =>
        string.IsNullOrWhiteSpace(configurada)
            ? Path.Combine(DatosLocales(), CarpetaWeb)
            : Environment.ExpandEnvironmentVariables(configurada.Trim());


    // Los datos de Windows Forms y el código fuente (sincronizado con OneDrive y Git) nunca se usan como datos.
    private static IReadOnlyList<string> ObtenerCarpetasProtegidas(string raizContenido)
    {
        var protegidas = new List<string>
        {
            Path.Combine(DatosLocales(), CarpetaWindowsForms),
            raizContenido
        };

        for (DirectoryInfo? carpeta = new(raizContenido); carpeta != null; carpeta = carpeta.Parent)
        {
            if (File.Exists(Path.Combine(carpeta.FullName, ArchivoSolucion)))
            {
                protegidas.Add(carpeta.FullName);
                break;
            }
        }

        return protegidas;
    }


    private static string DatosLocales() =>
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);


    private static void ConfigurarCultura(IServiceCollection servicios, string nombreCultura)
    {
        CultureInfo cultura = CultureInfo.GetCultureInfo(nombreCultura);

        CultureInfo.DefaultThreadCurrentCulture = cultura;
        CultureInfo.DefaultThreadCurrentUICulture = cultura;

        servicios.Configure<RequestLocalizationOptions>(opciones =>
        {
            opciones.DefaultRequestCulture = new RequestCulture(cultura);
            opciones.SupportedCultures = [cultura];
            opciones.SupportedUICultures = [cultura];
        });
    }
}
