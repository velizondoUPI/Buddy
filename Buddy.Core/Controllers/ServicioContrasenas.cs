using System;
using System.Security.Cryptography;

namespace Buddy.Controllers
{

    /// <summary>
    /// Proporciona funciones de seguridad para generar
    /// y verificar hashes de contraseñas en el sistema.
    /// Utiliza el algoritmo PBKDF2 con SHA-256 y una sal
    /// criptográfica aleatoria para proteger las contraseñas.
    /// </summary>
    public static class ServicioContrasenas
    {
        private const int TamanoSalBytes = 16;
        private const int TamanoHashBytes = 32;
        private const int Iteraciones = 600_000;


        /// <summary>
        /// Genera un hash seguro a partir de una contraseña
        /// utilizando PBKDF2 con SHA-256 y una sal aleatoria.
        /// Devuelve el hash y la sal codificados en Base64
        /// para permitir su almacenamiento.
        /// </summary>
        /// <param name="contrasena">
        /// Contraseña original de la cual se generará el hash.
        /// </param>
        /// <returns>
        /// Una tupla que contiene el hash de la contraseña
        /// y la sal criptográfica utilizada, ambos en Base64.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Se produce cuando la contraseña proporcionada es null.
        /// </exception>
        public static (string Hash, string Sal) GenerarHash(string contrasena)
        {
            ArgumentNullException.ThrowIfNull(contrasena);

            
            byte[] sal = RandomNumberGenerator.GetBytes(TamanoSalBytes);

            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                contrasena,
                sal,
                Iteraciones,
                HashAlgorithmName.SHA256,
                TamanoHashBytes);

            return (Convert.ToBase64String(hash), Convert.ToBase64String(sal));
        }


        /// <summary>
        /// Verifica si una contraseña coincide con un hash
        /// previamente almacenado utilizando PBKDF2 con SHA-256.
        /// Calcula nuevamente el hash con la sal guardada
        /// y realiza una comparación de tiempo constante.
        /// </summary>
        /// <param name="contrasena">
        /// Contraseña ingresada que se desea verificar.
        /// </param>
        /// <param name="hashGuardado">
        /// Hash previamente almacenado, codificado en Base64.
        /// </param>
        /// <param name="salGuardada">
        /// Sal criptográfica utilizada al generar el hash original,
        /// codificada en Base64.
        /// </param>
        /// <returns>
        /// true si la contraseña coincide con el hash almacenado;
        /// false si no coincide, si faltan datos o si el hash
        /// o la sal tienen un formato Base64 inválido.
        /// </returns>
        public static bool VerificarContrasena(
            string contrasena,
            string hashGuardado,
            string salGuardada)
        {
            if (contrasena == null ||
                string.IsNullOrWhiteSpace(hashGuardado) ||
                string.IsNullOrWhiteSpace(salGuardada))
                return false;

            byte[] hashEsperado;
            byte[] sal;

            try
            {
                hashEsperado = Convert.FromBase64String(hashGuardado);
                sal = Convert.FromBase64String(salGuardada);
            }
            catch (FormatException)
            {
                return false;
            }

            byte[] hashCalculado = Rfc2898DeriveBytes.Pbkdf2(
                contrasena,
                sal,
                Iteraciones,
                HashAlgorithmName.SHA256,
                hashEsperado.Length);

            
            return CryptographicOperations.FixedTimeEquals(
                hashCalculado, hashEsperado);
        }
    }
}
