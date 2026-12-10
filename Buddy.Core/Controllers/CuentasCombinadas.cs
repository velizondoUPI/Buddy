using System;
using System.Linq;

namespace Buddy.Controllers
{
    /// <summary>
    /// Reúne varias fuentes de cuentas para que un controlador compruebe, con una sola consulta,
    /// que un nombre de usuario o correo no esté registrado en ninguna de ellas.
    /// Por ejemplo, los socios se validan contra los entrenadores y los administradores.
    /// </summary>
    public sealed class CuentasCombinadas : ICuentasRegistradas
    {
        private readonly ICuentasRegistradas[] fuentes;

        /// <summary>
        /// Crea la combinación de las fuentes indicadas.
        /// </summary>
        public CuentasCombinadas(params ICuentasRegistradas[] fuentes)
        {
            if (fuentes == null || fuentes.Length == 0 || fuentes.Any(f => f == null))
                throw new ArgumentException("Debe indicar al menos una fuente de cuentas.", nameof(fuentes));

            this.fuentes = fuentes;
        }

        /// <inheritdoc />
        public bool ExisteNombreUsuario(string nombreUsuario) =>
            fuentes.Any(f => f.ExisteNombreUsuario(nombreUsuario));

        /// <inheritdoc />
        public bool ExisteCorreo(string correoElectronico) =>
            fuentes.Any(f => f.ExisteCorreo(correoElectronico));
    }
}
