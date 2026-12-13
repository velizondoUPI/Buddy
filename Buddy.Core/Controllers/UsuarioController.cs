
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using Buddy.Models;
using Buddy.Data;

namespace Buddy.Controllers
{
    /// <summary>
    /// Administra el registro, la consulta y la actualización
    /// de usuarios del sistema Buddy.
    /// Implementa la interfaz ICuentasRegistradas para verificar
    /// nombres de usuario y correos electrónicos existentes.
    /// </summary>
    public class UsuarioController : ICuentasRegistradas
    {
        private readonly List<Usuario> usuarios;
        private readonly UsuarioRepository repositorio;
        private int siguienteId;

    
        private ICuentasRegistradas? cuentasExternas;

        /// <summary>
        /// Inicializa el controlador con el repositorio predeterminado,
        /// que utiliza la carpeta de datos de Buddy.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar los usuarios almacenados.
        /// </exception>
        public UsuarioController()
            : this(new UsuarioRepository())
        {
        }

        /// <summary>
        /// Inicializa el controlador con el repositorio indicado,
        /// carga los usuarios almacenados y determina
        /// el siguiente identificador disponible.
        /// </summary>
        /// <param name="repositorio">
        /// Repositorio utilizado para cargar y guardar los usuarios.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Se produce cuando el repositorio es nulo.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar los usuarios almacenados.
        /// </exception>
        public UsuarioController(UsuarioRepository repositorio)
        {
            this.repositorio = repositorio
                ?? throw new ArgumentNullException(nameof(repositorio));

            
            usuarios = repositorio.CargarUsuarios();

            
            siguienteId = usuarios.Count > 0
                ? usuarios.Max(u => u.Id) + 1
                : 1;
        }

        /// <summary>
        /// Indica si los usuarios se recuperaron desde la copia de respaldo.
        /// En ese caso el repositorio no permite guardar cambios.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo => repositorio.DatosRecuperadosDelRespaldo;

        /// <summary>
        /// Configura un componente externo para verificar si existen
        /// nombres de usuario o correos electrónicos registrados.
        /// </summary>
        /// <param name="cuentas">
        /// Componente que implementa la interfaz ICuentasRegistradas.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Se produce cuando el componente recibido es nulo.
        /// </exception>
        public void ConfigurarCuentasExternas(ICuentasRegistradas cuentas)
        {
            cuentasExternas = cuentas
                ?? throw new ArgumentNullException(nameof(cuentas));
        }

        /// <summary>
        /// Verifica si un nombre de usuario ya está registrado.
        /// La comparación no distingue entre mayúsculas y minúsculas.
        /// </summary>
        /// <param name="nombreUsuario">
        /// Nombre de usuario que se desea verificar.
        /// </param>
        /// <returns>
        /// true si el nombre de usuario existe; false en caso contrario.
        /// </returns>
        public bool ExisteNombreUsuario(string nombreUsuario)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario))
                return false;

            string buscado = nombreUsuario.Trim();

            return usuarios.Any(u =>
                u.NombreUsuario.Equals(buscado, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Verifica si un correo electrónico ya está registrado.
        /// La comparación no distingue entre mayúsculas y minúsculas.
        /// </summary>
        /// <param name="correoElectronico">
        /// Correo electrónico que se desea verificar.
        /// </param>
        /// <returns>
        /// true si el correo electrónico existe; false en caso contrario.
        /// </returns>
        public bool ExisteCorreo(string correoElectronico)
        {
            if (string.IsNullOrWhiteSpace(correoElectronico))
                return false;

            string buscado = correoElectronico.Trim();

            return usuarios.Any(u =>
                !string.IsNullOrWhiteSpace(u.CorreoElectronico) &&
                u.CorreoElectronico.Equals(buscado, StringComparison.OrdinalIgnoreCase));
        }

        
        private void ValidarCuentasExternas(string? nombreUsuario, string correoElectronico)
        {
            if (cuentasExternas == null)
                return;

            if (cuentasExternas.ExisteNombreUsuario(nombreUsuario ?? string.Empty))
                throw new ArgumentException(
                    "El nombre de usuario ya está registrado.");

            if (cuentasExternas.ExisteCorreo(correoElectronico))
                throw new ArgumentException(
                    "El correo electrónico ya está registrado.");
        }






        /// <summary>
        /// Registra un nuevo usuario en el sistema Buddy,
        /// validando su correo electrónico y verificando
        /// que no existan nombres de usuario o correos duplicados.
        /// Guarda la información mediante el repositorio.
        /// </summary>
        /// <param name="nombre">Nombre completo del usuario.</param>
        /// <param name="nombreUsuario">Nombre de usuario para su identificación.</param>
        /// <param name="fechaNacimiento">Fecha de nacimiento del usuario.</param>
        /// <param name="pesoKg">Peso del usuario en kilogramos.</param>
        /// <param name="alturaMetros">Altura del usuario en metros.</param>
        /// <param name="correoElectronico">Correo electrónico del usuario.</param>
        /// <returns>
        /// El objeto Usuario creado y registrado correctamente.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el correo es inválido, el nombre de
        /// usuario o correo ya están registrados, o el peso o la
        /// altura están fuera de los límites admitidos.
        /// </exception>
        public Usuario RegistrarUsuario(
            string nombre,
            string nombreUsuario,
            DateTime fechaNacimiento,
            decimal pesoKg,
            decimal alturaMetros,
            string correoElectronico)
        {
         
            if (string.IsNullOrWhiteSpace(correoElectronico))
            {
                throw new ArgumentException(
                    "Debe ingresar un correo electrónico.");
            }

            correoElectronico = correoElectronico.Trim();

           
            try
            {
                var direccion = new MailAddress(correoElectronico);

                if (!direccion.Address.Equals(
                    correoElectronico,
                    StringComparison.OrdinalIgnoreCase))
                {
                    throw new FormatException();
                }
            }
            catch (FormatException)
            {
                throw new ArgumentException(
                    "Debe ingresar un correo electrónico válido.");
            }

      
            if (usuarios.Any(u =>
                u.NombreUsuario.Equals(
                    nombreUsuario?.Trim(),
                    StringComparison.OrdinalIgnoreCase)))
            {
                throw new ArgumentException(
                    "El nombre de usuario ya está registrado.");
            }

           
            if (usuarios.Any(u =>
                !string.IsNullOrWhiteSpace(u.CorreoElectronico) &&
                u.CorreoElectronico.Equals(
                    correoElectronico,
                    StringComparison.OrdinalIgnoreCase)))
            {
                throw new ArgumentException(
                    "El correo electrónico ya está registrado.");
            }

           
            ValidarCuentasExternas(nombreUsuario, correoElectronico);

            
            Usuario.ValidarPesoYAltura(pesoKg, alturaMetros);

            Usuario nuevoUsuario = new Usuario(
                siguienteId,
                nombre,
                nombreUsuario,
                fechaNacimiento,
                pesoKg,
                alturaMetros,
                correoElectronico
            );

            
            usuarios.Add(nuevoUsuario);

            try
            {
                
                repositorio.GuardarUsuarios(usuarios);
            }
            catch
            {
                
                usuarios.Remove(nuevoUsuario);
                throw;
            }

            siguienteId++;

            return nuevoUsuario;
        }




        /// <summary>
        /// Obtiene una lista de los usuarios registrados
        /// en el sistema Buddy.
        /// </summary>
        /// <returns>
        /// Una nueva lista que contiene los usuarios registrados.
        /// </returns>
        public List<Usuario> ObtenerUsuarios()
        {
            return new List<Usuario>(usuarios);
        }




        /// <summary>
        /// Actualiza los datos de un usuario registrado en Buddy.
        /// Verifica que el usuario exista, valida su correo electrónico
        /// y comprueba que no existan datos duplicados.
        /// Guarda los cambios mediante el repositorio.
        /// </summary>
        /// <param name="id">Identificador del usuario que se actualizará.</param>
        /// <param name="nombre">Nuevo nombre completo del usuario.</param>
        /// <param name="nombreUsuario">Nuevo nombre de usuario.</param>
        /// <param name="fechaNacimiento">Nueva fecha de nacimiento.</param>
        /// <param name="pesoKg">Nuevo peso en kilogramos.</param>
        /// <param name="alturaMetros">Nueva altura en metros.</param>
        /// <param name="correoElectronico">Nuevo correo electrónico.</param>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el usuario no existe, el correo es inválido,
        /// existen nombres de usuario o correos duplicados, o el peso
        /// o la altura están fuera de los límites admitidos.
        /// </exception>

        public void ActualizarUsuario(
            int id,
            string nombre,
            string nombreUsuario,
            DateTime fechaNacimiento,
            decimal pesoKg,
            decimal alturaMetros,
            string correoElectronico)
        {
            
            if (!usuarios.Exists(u => u.Id == id))
                throw new ArgumentException("El usuario no existe.");

            
            if (string.IsNullOrWhiteSpace(correoElectronico))
                throw new ArgumentException("El correo es obligatorio.");

            correoElectronico = correoElectronico.Trim();

            try
            {
                var direccion = new MailAddress(correoElectronico);

                if (!direccion.Address.Equals(
                    correoElectronico,
                    StringComparison.OrdinalIgnoreCase))
                    throw new FormatException();
            }
            catch (FormatException)
            {
                throw new ArgumentException("El correo electrónico no es válido.");
            }

            
            if (usuarios.Any(u =>
                u.Id != id &&
                u.NombreUsuario.Equals(
                    nombreUsuario?.Trim(),
                    StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException(
                    "El nombre de usuario ya está registrado.");

            if (usuarios.Any(u =>
                u.Id != id &&
                !string.IsNullOrWhiteSpace(u.CorreoElectronico) &&
                u.CorreoElectronico.Equals(
                    correoElectronico,
                    StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException(
                    "El correo electrónico ya está registrado.");

            
            ValidarCuentasExternas(nombreUsuario, correoElectronico);

            
            Usuario.ValidarPesoYAltura(pesoKg, alturaMetros);

            Usuario actualizado = new Usuario(
                id,
                nombre,
                nombreUsuario,
                fechaNacimiento,
                pesoKg,
                alturaMetros,
                correoElectronico);

            
            List<Usuario> usuariosActualizados = usuarios
                .Select(u => u.Id == id ? actualizado : u)
                .ToList();

            
            repositorio.GuardarUsuarios(usuariosActualizados);

           
            int indice = usuarios.FindIndex(u => u.Id == id);
            usuarios[indice] = actualizado;
        }

    }
}
