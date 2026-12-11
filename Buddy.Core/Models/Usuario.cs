
using System;
using System.Text.Json.Serialization;

namespace Buddy.Models
{

    /// <summary>
    /// Representa a un usuario registrado en el sistema Buddy.
    /// Almacena su información personal y física, y permite
    /// calcular su edad e índice de masa corporal (IMC).
    /// </summary>
    public class Usuario
    {
        /// <summary>
        /// Altura mínima admitida al registrar o actualizar, en metros.
        /// </summary>
        public const decimal AlturaMinimaMetros = 1.00m;

        /// <summary>
        /// Altura máxima admitida al registrar o actualizar, en metros.
        /// </summary>
        public const decimal AlturaMaximaMetros = 2.50m;

        /// <summary>
        /// Peso máximo admitido al registrar o actualizar, en kilogramos. Es el mismo de las mediciones físicas.
        /// </summary>
        public const decimal PesoMaximoKg = MedicionFisica.PesoMaximoKg;

        /// <summary>
        /// Obtiene el identificador único del usuario.
        /// </summary>
        public int Id { get; private set; }

        /// <summary>
        /// Obtiene el nombre completo del usuario.
        /// </summary>
        public string Nombre { get; private set; }

        /// <summary>
        /// Obtiene el nombre de usuario registrado.
        /// </summary>
        public string NombreUsuario { get; private set; }

        /// <summary>
        /// Obtiene el correo electrónico del usuario, si está disponible.
        /// </summary>
        public string? CorreoElectronico { get; private set; }

        /// <summary>
        /// Obtiene la fecha de nacimiento del usuario.
        /// </summary>
        public DateTime FechaNacimiento { get; private set; }

        /// <summary>
        /// Obtiene el peso del usuario en kilogramos.
        /// </summary>
        public decimal PesoKg { get; private set; }

        /// <summary>
        /// Obtiene la altura del usuario en metros.
        /// </summary>
        public decimal AlturaMetros { get; private set; }


        /// <summary>
        /// Calcula la edad actual del usuario en años cumplidos,
        /// considerando su fecha de nacimiento.
        /// </summary>
        public int Edad
        {
            get
            {
                int edad = DateTime.Today.Year - FechaNacimiento.Year;

                if (FechaNacimiento.Date > DateTime.Today.AddYears(-edad))
                {
                    edad--;
                }

                return edad;
            }
        }


        /// <summary>
        /// Calcula el índice de masa corporal (IMC) del usuario
        /// utilizando su peso y altura.
        /// El resultado se redondea a dos decimales.
        /// </summary>
        public decimal IMC
        {
            get
            {
                return Math.Round(
                    PesoKg / (AlturaMetros * AlturaMetros),
                    2
                );
            }
        }




        /// <summary>
        /// Comprueba que el peso y la altura estén dentro de los límites admitidos.
        /// Se usa al registrar y al actualizar. El constructor no lo aplica, porque también lee los
        /// usuarios guardados y un dato antiguo fuera de rango impediría cargarlos a todos.
        /// </summary>
        /// <param name="pesoKg">Peso en kilogramos.</param>
        /// <param name="alturaMetros">Altura en metros.</param>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el peso o la altura están fuera de los límites.
        /// </exception>
        public static void ValidarPesoYAltura(decimal pesoKg, decimal alturaMetros)
        {
            if (pesoKg <= 0 || pesoKg > PesoMaximoKg)
                throw new ArgumentException(
                    "El peso debe ser mayor que 0 y menor o igual a 700 kilogramos.");

            if (alturaMetros < AlturaMinimaMetros || alturaMetros > AlturaMaximaMetros)
                throw new ArgumentException(
                    "La altura debe estar entre 1,00 y 2,50 metros. Por ejemplo: 1,75.");
        }


        /// <summary>
        /// Inicializa un nuevo usuario del sistema Buddy,
        /// validando sus datos personales y físicos.
        /// </summary>
        /// <param name="id">Identificador único del usuario.</param>
        /// <param name="nombre">Nombre completo del usuario.</param>
        /// <param name="nombreUsuario">Nombre de usuario registrado.</param>
        /// <param name="fechaNacimiento">Fecha de nacimiento del usuario.</param>
        /// <param name="pesoKg">Peso del usuario en kilogramos.</param>
        /// <param name="alturaMetros">Altura del usuario en metros.</param>
        /// <param name="correoElectronico">
        /// Correo electrónico opcional del usuario.
        /// </param>
        /// <exception cref="ArgumentException">
        /// Se produce cuando un dato obligatorio es inválido
        /// o cuando la fecha de nacimiento no es válida.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Se produce cuando el identificador, peso o altura
        /// son menores o iguales a cero.
        /// </exception>

        [JsonConstructor]
        public Usuario(
            int id,
            string nombre,
            string nombreUsuario,
            DateTime fechaNacimiento,
            decimal pesoKg,
            decimal alturaMetros,
            string? correoElectronico = null)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));

            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException(
                    "El nombre es obligatorio.", nameof(nombre));

            if (string.IsNullOrWhiteSpace(nombreUsuario))
                throw new ArgumentException(
                    "El nombre de usuario es obligatorio.",
                    nameof(nombreUsuario));

            if (correoElectronico != null &&
                string.IsNullOrWhiteSpace(correoElectronico))
                throw new ArgumentException(
                    "El correo electrónico no puede estar vacío.",
                    nameof(correoElectronico));

            if (fechaNacimiento.Date >= DateTime.Today)
                throw new ArgumentException(
                    "La fecha de nacimiento debe ser anterior a hoy.",
                    nameof(fechaNacimiento));

            if (pesoKg <= 0)
                throw new ArgumentOutOfRangeException(nameof(pesoKg));

            if (alturaMetros <= 0)
                throw new ArgumentOutOfRangeException(nameof(alturaMetros));

            Id = id;
            Nombre = nombre.Trim();
            NombreUsuario = nombreUsuario.Trim();
            CorreoElectronico = correoElectronico?.Trim();
            FechaNacimiento = fechaNacimiento;
            PesoKg = pesoKg;
            AlturaMetros = alturaMetros;
        }





        /// <summary>
        /// Actualiza los datos personales y físicos del usuario,
        /// verificando que los valores ingresados sean válidos.
        /// </summary>
        /// <param name="nombre">Nuevo nombre completo del usuario.</param>
        /// <param name="nombreUsuario">Nuevo nombre de usuario.</param>
        /// <param name="fechaNacimiento">Nueva fecha de nacimiento.</param>
        /// <param name="pesoKg">Nuevo peso en kilogramos.</param>
        /// <param name="alturaMetros">Nueva altura en metros.</param>
        /// <param name="correoElectronico">Nuevo correo electrónico.</param>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún dato obligatorio está vacío,
        /// la fecha de nacimiento no es válida o el peso o altura
        /// están fuera de los límites admitidos.
        /// </exception>

        public void ActualizarDatos(
            string nombre,
            string nombreUsuario,
            DateTime fechaNacimiento,
            decimal pesoKg,
            decimal alturaMetros,
            string correoElectronico)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException(
                    "El nombre es obligatorio.");

            if (string.IsNullOrWhiteSpace(nombreUsuario))
                throw new ArgumentException(
                    "El nombre de usuario es obligatorio.");

            if (string.IsNullOrWhiteSpace(correoElectronico))
                throw new ArgumentException(
                    "El correo electrónico es obligatorio.");

            if (fechaNacimiento.Date >= DateTime.Today)
                throw new ArgumentException(
                    "La fecha de nacimiento debe ser anterior a hoy.");

            ValidarPesoYAltura(pesoKg, alturaMetros);

            Nombre = nombre.Trim();
            NombreUsuario = nombreUsuario.Trim();
            CorreoElectronico = correoElectronico.Trim();
            FechaNacimiento = fechaNacimiento;
            PesoKg = pesoKg;
            AlturaMetros = alturaMetros;
        }
    }

}
