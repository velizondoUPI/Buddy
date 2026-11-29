using System;
using System.Collections.Generic;
using System.Linq;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Gestiona el registro de las clases del gimnasio: valida los datos
    /// ingresados, impide nombres duplicados y guarda las clases
    /// mediante <see cref="ClaseRepository"/>.
    /// Los límites de longitud, duración y capacidad se definen en
    /// <see cref="ClaseGimnasio"/> y <see cref="HorarioClase"/>.
    /// </summary>
    public class ClaseController
    {
        private readonly List<ClaseGimnasio> clases;
        private readonly ClaseRepository repositorio;
        private int siguienteId;

        /// <summary>
        /// Inicializa el controlador de clases con el repositorio predeterminado.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar las clases almacenadas.
        /// </exception>
        public ClaseController()
            : this(new ClaseRepository())
        {
        }

        /// <summary>
        /// Inicializa el controlador de clases con el repositorio indicado,
        /// carga las clases almacenadas y determina el siguiente identificador.
        /// </summary>
        /// <param name="repositorio">Repositorio utilizado para cargar y guardar las clases.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando el repositorio es null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar las clases almacenadas.
        /// </exception>
        public ClaseController(ClaseRepository repositorio)
        {
            this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
            clases = repositorio.CargarClases();
            siguienteId = clases.Count > 0 ? clases.Max(c => c.Id) + 1 : 1;
        }

        /// <summary>
        /// Registra una nueva clase del gimnasio en estado activo.
        /// Valida el nombre, la descripción, los horarios y la capacidad,
        /// comprueba que el nombre no esté registrado y guarda la clase.
        /// Si el guardado falla, la clase no queda en memoria
        /// y su identificador no se consume.
        /// </summary>
        /// <param name="nombre">
        /// Nombre de la clase. Se eliminan los espacios sobrantes y no puede
        /// coincidir con otra clase, sin distinguir mayúsculas pero sí tildes.
        /// </param>
        /// <param name="descripcion">Descripción obligatoria de la clase.</param>
        /// <param name="horarios">
        /// Horarios semanales de la clase. Debe haber al menos uno y no pueden
        /// superponerse entre sí; los horarios consecutivos están permitidos.
        /// Las coincidencias con horarios de otras clases no se validan.
        /// </param>
        /// <param name="capacidadMaxima">Cantidad máxima de participantes por sesión.</param>
        /// <returns>La clase registrada y guardada.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando algún dato es inválido o el nombre ya está registrado.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando los datos se recuperaron desde el respaldo
        /// y el guardado está bloqueado.
        /// </exception>
        /// <remarks>
        /// La verificación de nombres duplicados y el siguiente identificador se calculan
        /// con los datos en memoria y no contemplan varias sesiones simultáneas. Esta limitación de concurrencia
        /// debe revisarse durante la migración a Blazor.
        /// </remarks>
        public ClaseGimnasio RegistrarClase(
            string nombre,
            string descripcion,
            IReadOnlyList<DatosHorario> horarios,
            int capacidadMaxima)
        {
            string nombreNormalizado = ValidarNombre(nombre);
            string descripcionValidada = ValidarDescripcion(descripcion);
            List<HorarioClase> horariosClase = ValidarHorarios(horarios);
            ValidarCapacidad(capacidadMaxima);
            ValidarNombreDisponible(nombreNormalizado);
            ClaseGimnasio nuevaClase = new ClaseGimnasio(
                siguienteId,
                nombreNormalizado,
                descripcionValidada,
                horariosClase,
                capacidadMaxima,
                DateTime.Now,
                EstadoClase.Activa);
            clases.Add(nuevaClase);
            try
            {
                repositorio.GuardarClases(clases);
            }
            catch
            {
                // Si no se pudo guardar, la clase no queda en memoria.
                clases.Remove(nuevaClase);
                throw;
            }
            siguienteId++;
            return nuevaClase;
        }

        /// <summary>
        /// Busca una clase registrada mediante su identificador.
        /// </summary>
        /// <param name="id">Identificador de la clase.</param>
        /// <returns>La clase correspondiente, o null si no existe.</returns>
        public ClaseGimnasio? ObtenerClasePorId(int id) => clases.FirstOrDefault(c => c.Id == id);

        // Elimina los espacios al inicio, al final y los repetidos entre palabras.
        private static string NormalizarNombre(string nombre) =>
            string.Join(' ', nombre.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        private static string ValidarNombre(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException("Debe ingresar el nombre de la clase.");
            string normalizado = NormalizarNombre(nombre);
            if (normalizado.Length > ClaseGimnasio.LongitudMaximaNombre)
                throw new ArgumentException(
                    $"El nombre de la clase no puede superar {ClaseGimnasio.LongitudMaximaNombre} caracteres.");
            return normalizado;
        }

        private static string ValidarDescripcion(string descripcion)
        {
            if (string.IsNullOrWhiteSpace(descripcion))
                throw new ArgumentException("Debe ingresar la descripción de la clase.");
            string recortada = descripcion.Trim();
            if (recortada.Length > ClaseGimnasio.LongitudMaximaDescripcion)
                throw new ArgumentException(
                    $"La descripción de la clase no puede superar {ClaseGimnasio.LongitudMaximaDescripcion} caracteres.");
            return recortada;
        }

        // Valida cada horario con las reglas de HorarioClase e indica su número en los mensajes.
        private static List<HorarioClase> ValidarHorarios(IReadOnlyList<DatosHorario> horarios)
        {
            if (horarios == null || horarios.Count == 0)
                throw new ArgumentException("Debe agregar al menos un horario.");
            List<HorarioClase> resultado = new List<HorarioClase>();
            for (int i = 0; i < horarios.Count; i++)
            {
                int numero = i + 1;
                DatosHorario? datos = horarios[i];
                if (datos == null)
                    throw new ArgumentException(ConNumeroHorario("Faltan los datos del horario.", numero));
                if (datos.Dia == null)
                    throw new ArgumentException(ConNumeroHorario("Debe seleccionar el día.", numero));
                if (datos.HoraInicio == null)
                    throw new ArgumentException(ConNumeroHorario("Debe indicar la hora de inicio.", numero));
                if (datos.HoraFin == null)
                    throw new ArgumentException(ConNumeroHorario("Debe indicar la hora de finalización.", numero));
                string? error = HorarioClase.ObtenerErrorValidacion(
                    datos.Dia.Value, datos.HoraInicio.Value, datos.HoraFin.Value);
                if (error != null)
                    throw new ArgumentException(ConNumeroHorario(error, numero));
                HorarioClase horario = new HorarioClase(datos.Dia.Value, datos.HoraInicio.Value, datos.HoraFin.Value);
                int superpuesto = resultado.FindIndex(horario.SeSuperponeCon);
                if (superpuesto >= 0)
                    throw new ArgumentException($"Los horarios {superpuesto + 1} y {numero} se superponen.");
                resultado.Add(horario);
            }
            return resultado;
        }

        private static void ValidarCapacidad(int capacidadMaxima)
        {
            if (capacidadMaxima < ClaseGimnasio.CapacidadMinimaPermitida ||
                capacidadMaxima > ClaseGimnasio.CapacidadMaximaPermitida)
                throw new ArgumentException(
                    $"La capacidad máxima debe estar entre {ClaseGimnasio.CapacidadMinimaPermitida} " +
                    $"y {ClaseGimnasio.CapacidadMaximaPermitida} personas.");
        }

        // Compara sin distinguir mayúsculas, pero sí tildes, igual que la búsqueda de rutinas.
        private void ValidarNombreDisponible(string nombreNormalizado)
        {
            if (clases.Any(c => string.Equals(
                    NormalizarNombre(c.Nombre), nombreNormalizado, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException(
                    $"Ya existe una clase registrada con el nombre \"{nombreNormalizado}\".");
        }

        // Agrega el número del horario al final del mensaje: "... (horario 2)."
        private static string ConNumeroHorario(string mensaje, int numero) =>
            $"{mensaje.TrimEnd('.')} (horario {numero}).";
    }
}
