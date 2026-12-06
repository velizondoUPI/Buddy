namespace Buddy.Controllers
{

    public interface ICuentasRegistradas
    {
        /// <summary>
        /// Verifica si un nombre de usuario ya se encuentra registrado.
        /// </summary>
        /// <param name="nombreUsuario">Nombre de usuario que se desea verificar.</param>
        /// <returns>
        /// true si el nombre de usuario existe, false en caso contrario.
        /// </returns>
        bool ExisteNombreUsuario(string nombreUsuario);

        /// <summary>
        /// Verifica si un correo electrónico ya se encuentra registrado.
        /// </summary>
        /// <param name="correoElectronico">Correo electrónico que se desea verificar.</param>
        /// <returns>
        /// true si el correo electrónico existe, false en caso contrario.
        /// </returns>
        /// 
        bool ExisteCorreo(string correoElectronico);
    }
}

