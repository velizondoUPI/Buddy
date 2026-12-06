using System;
using System.Collections.Generic;
using System.Linq;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Controllers
{

    /// <summary>
    /// Administra las asignaciones de rutinas de entrenamiento
    /// a los usuarios del sistema Buddy.
    /// Valida los datos de las asignaciones, evita conflictos
    /// de fechas y permite consultar las asignaciones registradas.
    /// </summary>
    public class AsignacionRutinaController : IAsignacionesRutina
    {

        /// <summary>
        /// Establece la frecuencia mínima permitida
        /// para una asignación de rutina, en días por semana.
        /// </summary>
        public const int FrecuenciaMinima = 1;

        /// <summary>
        /// Establece la frecuencia máxima permitida
        /// para una asignación de rutina, en días por semana.
        /// </summary>
        public const int FrecuenciaMaxima = 7;

        /// <summary>
        /// Establece la cantidad máxima de caracteres
        /// permitidos en las indicaciones de una asignación.
        /// </summary>
        public const int LongitudMaximaIndicaciones = 500;

        private readonly List<AsignacionRutina> asignaciones;
        private readonly AsignacionRutinaRepository repositorio;

       
        private readonly Func<int, Usuario?> buscarUsuario;

        private readonly EntrenadorController entrenadorController;
        private readonly RutinaController rutinaController;

        private int siguienteId;


        /// <summary>
        /// Inicializa el controlador de asignaciones utilizando
        /// los controladores de usuarios, entrenadores y rutinas,
        /// junto con un repositorio de asignaciones predeterminado.
        /// </summary>
        /// <param name="usuarioController">
        /// Controlador utilizado para consultar los usuarios registrados.
        /// </param>
        /// <param name="entrenadorController">
        /// Controlador utilizado para consultar y validar entrenadores.
        /// </param>
        /// <param name="rutinaController">
        /// Controlador utilizado para consultar y validar rutinas.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Se produce cuando alguno de los controladores
        /// proporcionados es null.
        /// </exception>
        public AsignacionRutinaController(
            UsuarioController usuarioController,
            EntrenadorController entrenadorController,
            RutinaController rutinaController)
            : this(
                new AsignacionRutinaRepository(),
                CrearBusquedaUsuarios(usuarioController),
                entrenadorController,
                rutinaController)
        {
        }

        
        public AsignacionRutinaController(
            AsignacionRutinaRepository repositorio,
            Func<int, Usuario?> buscarUsuario,
            EntrenadorController entrenadorController,
            RutinaController rutinaController)
        {
            this.repositorio = repositorio
                ?? throw new ArgumentNullException(nameof(repositorio));
            this.buscarUsuario = buscarUsuario
                ?? throw new ArgumentNullException(nameof(buscarUsuario));
            this.entrenadorController = entrenadorController
                ?? throw new ArgumentNullException(nameof(entrenadorController));
            this.rutinaController = rutinaController
                ?? throw new ArgumentNullException(nameof(rutinaController));

            
            asignaciones = repositorio.CargarAsignaciones();

            
            siguienteId = asignaciones.Count > 0
                ? asignaciones.Max(a => a.Id) + 1
                : 1;
        }

        /// <summary>
        /// Indica si las asignaciones se recuperaron desde la copia de respaldo.
        /// En ese caso el repositorio no permite guardar cambios.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo => repositorio.DatosRecuperadosDelRespaldo;

        private static Func<int, Usuario?> CrearBusquedaUsuarios(UsuarioController usuarioController)
        {
            ArgumentNullException.ThrowIfNull(usuarioController);

            return id => usuarioController.ObtenerUsuarios().FirstOrDefault(u => u.Id == id);
        }


        /// <summary>
        /// Asigna una rutina de entrenamiento a un usuario,
        /// validando la existencia y el estado de los registros,
        /// las fechas, la frecuencia semanal y las indicaciones.
        /// También impide asignar la misma rutina al mismo usuario
        /// cuando existen períodos de asignación superpuestos.
        /// </summary>
        /// <param name="idUsuario">
        /// Identificador del usuario que recibirá la rutina.
        /// </param>
        /// <param name="idEntrenador">
        /// Identificador del entrenador personal responsable
        /// de realizar la asignación.
        /// </param>
        /// <param name="idRutina">
        /// Identificador de la rutina que se desea asignar.
        /// </param>
        /// <param name="fechaInicio">
        /// Fecha de inicio de la asignación, que no puede
        /// ser anterior a la fecha actual.
        /// </param>
        /// <param name="fechaFin">
        /// Fecha de finalización de la asignación, que no puede
        /// ser anterior a la fecha de inicio.
        /// </param>
        /// <param name="frecuenciaSemanal">
        /// Cantidad de días por semana indicada para la asignación.
        /// Debe estar entre los límites permitidos.
        /// </param>
        /// <param name="indicaciones">
        /// Indicaciones adicionales opcionales para el usuario.
        /// No pueden superar la longitud máxima permitida.
        /// </param>
        /// <returns>
        /// La nueva asignación de rutina creada y guardada.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el usuario, entrenador o rutina
        /// no son válidos; el entrenador no cumple los requisitos;
        /// las fechas, frecuencia o indicaciones son incorrectas;
        /// o existe una asignación de la misma rutina al mismo
        /// usuario con fechas superpuestas.
        /// </exception>
        public AsignacionRutina AsignarRutina(
            int? idUsuario,
            int? idEntrenador,
            int? idRutina,
            DateTime fechaInicio,
            DateTime fechaFin,
            int frecuenciaSemanal,
            string? indicaciones)
        {
           
            if (idUsuario == null)
                throw new ArgumentException("Debe seleccionar un usuario.");

            Usuario usuario = buscarUsuario(idUsuario.Value)
                ?? throw new ArgumentException("El usuario seleccionado no existe.");

            
            if (idEntrenador == null)
                throw new ArgumentException("Debe seleccionar el entrenador.");

            Entrenador entrenador = entrenadorController.ObtenerEntrenadorPorId(idEntrenador.Value)
                ?? throw new ArgumentException("El entrenador seleccionado no existe.");

            if (entrenador.Tipo != TipoEntrenador.EntrenadorPersonal)
                throw new ArgumentException(
                    "Solo un entrenador personal puede realizar asignaciones individuales de rutinas.");

            if (entrenador.Estado != EstadoCuenta.Activo)
                throw new ArgumentException("El entrenador seleccionado no tiene la cuenta activa.");

            
            if (idRutina == null)
                throw new ArgumentException("Debe seleccionar una rutina.");

            Rutina rutina = rutinaController.ObtenerRutinaPorId(idRutina.Value)
                ?? throw new ArgumentException("La rutina seleccionada no existe.");

            if (rutina.Estado != EstadoRutina.Activa)
                throw new ArgumentException(
                    "La rutina seleccionada no está disponible para asignación.");

            
            DateTime inicio = fechaInicio.Date;
            DateTime fin = fechaFin.Date;

            if (inicio < DateTime.Today)
                throw new ArgumentException("La fecha de inicio no puede ser anterior a hoy.");

            if (fin < inicio)
                throw new ArgumentException(
                    "La fecha de finalización no puede ser anterior a la fecha de inicio.");

            
            if (frecuenciaSemanal < FrecuenciaMinima || frecuenciaSemanal > FrecuenciaMaxima)
                throw new ArgumentException(
                    $"La frecuencia semanal debe ser un número entero entre " +
                    $"{FrecuenciaMinima} y {FrecuenciaMaxima} días.");

            
            if (indicaciones?.Trim().Length > LongitudMaximaIndicaciones)
                throw new ArgumentException(
                    $"Las indicaciones no pueden superar {LongitudMaximaIndicaciones} caracteres.");

            
            AsignacionRutina? coincidente = asignaciones.FirstOrDefault(a =>
                a.IdUsuario == usuario.Id &&
                a.IdRutina == rutina.Id &&
                a.SeSolapaCon(inicio, fin));

            if (coincidente != null)
                throw new ArgumentException(
                    "El usuario ya tiene asignada esta rutina del " +
                    $"{coincidente.FechaInicio:dd/MM/yyyy} al {coincidente.FechaFin:dd/MM/yyyy}. " +
                    "Las fechas no pueden coincidir.");

            AsignacionRutina nuevaAsignacion = new AsignacionRutina(
                siguienteId,
                usuario.Id,
                entrenador.Id,
                rutina.Id,
                inicio,
                fin,
                frecuenciaSemanal,
                indicaciones,
                DateTime.Now);

            asignaciones.Add(nuevaAsignacion);

            try
            {
                
                repositorio.GuardarAsignaciones(asignaciones);
            }
            catch
            {
                
                asignaciones.Remove(nuevaAsignacion);
                throw;
            }

            siguienteId++;

            return nuevaAsignacion;
        }



        /// <summary>
        /// Comprueba si la frecuencia semanal indicada coincide
        /// con la cantidad de días de entrenamiento de una rutina.
        /// Genera una advertencia cuando los valores son diferentes.
        /// </summary>
        /// <param name="idRutina">
        /// Identificador de la rutina que se desea consultar.
        /// </param>
        /// <param name="frecuenciaSemanal">
        /// Cantidad de días de entrenamiento por semana indicada.
        /// </param>
        /// <returns>
        /// Mensaje de advertencia cuando la frecuencia no coincide
        /// con los días programados, o null cuando coincide
        /// o no se encuentra la rutina.
        /// </returns>
        public string? ObtenerAdvertenciaFrecuencia(int idRutina, int frecuenciaSemanal)
        {
            Rutina? rutina = rutinaController.ObtenerRutinaPorId(idRutina);

            if (rutina == null)
                return null;

            int diasRutina = rutina.DiasEntrenamiento.Count;

            if (diasRutina == frecuenciaSemanal)
                return null;

            string textoDias = diasRutina == 1 ? "1 día" : $"{diasRutina} días";
            string textoFrecuencia = frecuenciaSemanal == 1 ? "1 día" : $"{frecuenciaSemanal} días";

            return $"La rutina \"{rutina.Nombre}\" tiene {textoDias} de entrenamiento por semana, " +
                   $"pero la frecuencia indicada es de {textoFrecuencia}.";
        }


        /// <summary>
        /// Obtiene todas las asignaciones de rutinas
        /// registradas en el controlador.
        /// </summary>
        /// <returns>
        /// Nueva lista que contiene las asignaciones registradas.
        /// </returns>
        public List<AsignacionRutina> ObtenerAsignaciones()
        {
            return new List<AsignacionRutina>(asignaciones);
        }



        /// <summary>
        /// Busca una asignación de rutina mediante
        /// su identificador único.
        /// </summary>
        /// <param name="id">
        /// Identificador de la asignación que se desea buscar.
        /// </param>
        /// <returns>
        /// La asignación encontrada, o null si no existe
        /// una asignación con el identificador indicado.
        /// </returns>
        public AsignacionRutina? ObtenerAsignacionPorId(int id)
        {
            return asignaciones.FirstOrDefault(a => a.Id == id);
        }


        /// <summary>
        /// Obtiene las asignaciones de rutinas correspondientes
        /// a un usuario específico, ordenadas desde la fecha
        /// de inicio más reciente hasta la más antigua.
        /// En caso de fechas iguales, ordena por identificador descendente.
        /// </summary>
        /// <param name="idUsuario">
        /// Identificador del usuario cuyas asignaciones
        /// se desean consultar.
        /// </param>
        /// <returns>
        /// Lista de asignaciones correspondientes al usuario,
        /// o una lista vacía si no existen coincidencias.
        /// </returns>
        public List<AsignacionRutina> ObtenerAsignacionesPorUsuario(int idUsuario)
        {
            return asignaciones
                .Where(a => a.IdUsuario == idUsuario)
                .OrderByDescending(a => a.FechaInicio)
                .ThenByDescending(a => a.Id)
                .ToList();
        }


        /// <summary>
        /// Obtiene las asignaciones de rutinas realizadas
        /// por un entrenador específico, ordenadas desde
        /// la fecha de inicio más reciente hasta la más antigua.
        /// En caso de fechas iguales, ordena por identificador descendente.
        /// </summary>
        /// <param name="idEntrenador">
        /// Identificador del entrenador cuyas asignaciones
        /// se desean consultar.
        /// </param>
        /// <returns>
        /// Lista de asignaciones correspondientes al entrenador,
        /// o una lista vacía si no existen coincidencias.
        /// </returns>
        public List<AsignacionRutina> ObtenerAsignacionesPorEntrenador(int idEntrenador)
        {
            return asignaciones
                .Where(a => a.IdEntrenador == idEntrenador)
                .OrderByDescending(a => a.FechaInicio)
                .ThenByDescending(a => a.Id)
                .ToList();
        }

        /// <summary>
        /// Obtiene las asignaciones de una rutina específica, en cualquier
        /// estado, ordenadas desde la fecha de inicio más reciente
        /// hasta la más antigua. En caso de fechas iguales,
        /// ordena por identificador descendente.
        /// </summary>
        /// <param name="idRutina">
        /// Identificador de la rutina cuyas asignaciones se desean consultar.
        /// </param>
        /// <returns>
        /// Lista de asignaciones de la rutina, o una lista vacía
        /// si no existen coincidencias.
        /// </returns>
        public List<AsignacionRutina> ObtenerAsignacionesPorRutina(int idRutina)
        {
            return asignaciones
                .Where(a => a.IdRutina == idRutina)
                .OrderByDescending(a => a.FechaInicio)
                .ThenByDescending(a => a.Id)
                .ToList();
        }
    }
}
