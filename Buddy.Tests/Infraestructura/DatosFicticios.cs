using Buddy.Controllers;
using Buddy.Models;

namespace Buddy.Tests.Infraestructura;

/// <summary>
/// Datos ficticios válidos y reutilizables. Cada prueba cambia solo el dato que le interesa,
/// para que el escenario quede claro y no se repitan los demás valores.
/// </summary>
public static class DatosFicticios
{
    /// <summary>
    /// Fecha de nacimiento válida para los usuarios ficticios.
    /// </summary>
    public static DateTime Nacimiento { get; } = new(1995, 1, 1);

    /// <summary>
    /// Registra un usuario ficticio con datos válidos, salvo los que se indiquen.
    /// </summary>
    /// <returns>El usuario registrado.</returns>
    public static Usuario RegistrarUsuario(
        UsuarioController controlador,
        string nombreUsuario = "ficticia.uno",
        string correo = "uno@ejemplo.com",
        string nombre = "Persona Ficticia",
        DateTime? fechaNacimiento = null,
        decimal pesoKg = 60m,
        decimal alturaMetros = 1.65m) =>
        controlador.RegistrarUsuario(
            nombre, nombreUsuario, fechaNacimiento ?? Nacimiento, pesoKg, alturaMetros, correo);

    /// <summary>
    /// Actualiza un usuario con datos válidos, salvo los que se indiquen.
    /// </summary>
    public static void ActualizarUsuario(
        UsuarioController controlador,
        int id,
        string nombreUsuario = "ficticia.uno",
        string correo = "uno@ejemplo.com",
        string nombre = "Persona Ficticia",
        decimal pesoKg = 60m,
        decimal alturaMetros = 1.65m) =>
        controlador.ActualizarUsuario(id, nombre, nombreUsuario, Nacimiento, pesoKg, alturaMetros, correo);
}
