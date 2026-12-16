using Buddy.Servicios;
using Buddy.Web.Components;
using Buddy.Web.Configuracion;
using Buddy.Web.Seguimiento;

var builder = WebApplication.CreateBuilder(args);

builder.AgregarBuddy();
builder.AgregarAutenticacionBuddy();
builder.Services.AddHostedService<AvisosVencimiento>();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

AccesoBuddy acceso = app.Services.GetRequiredService<AccesoBuddy>();
app.Logger.LogInformation("Buddy.Web utiliza la carpeta de datos {CarpetaDatos}.", acceso.CarpetaDatos);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseRequestLocalization();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.MapearCierreSesion();

await app.RunAsync();
