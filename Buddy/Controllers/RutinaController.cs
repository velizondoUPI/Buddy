using System;
using System.Collections.Generic;
using System.Linq;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Controllers
{

    /// <summary>
    /// Administra la creación y consulta de rutinas de entrenamiento
    /// dentro del sistema Buddy.
    /// Valida los datos de las rutinas y sus ejercicios,
    /// verifica los requisitos del entrenador creador
    /// y coordina el almacenamiento de la información.
    /// </summary>
    public class RutinaController
    {

        /// <summary>
        /// Establece la cantidad máxima de caracteres
        /// permitidos para el nombre de una rutina.
        /// </summary>
        public const int LongitudMaximaNombre = 100;
        public const int LongitudMaximaDescripcion = 1000;
        public const int LongitudMaximaNombreEjercicio = 100;
        public const int LongitudMaximaDescripcionEjercicio = 500;
        public const int LongitudMaximaIndicaciones = 500;

        private readonly List<Rutina> rutinas;
        private readonly RutinaRepository repositorio;

        
        private readonly EntrenadorController entrenadorController;

        private int siguienteId;


        /// <summary>
        /// Inicializa el controlador de rutinas utilizando
        /// un repositorio predeterminado y el controlador
        /// de entrenadores proporcionado.
        /// </summary>
        /// <param name="entrenadorController">
        /// Controlador utilizado para consultar y validar
        /// los entrenadores que crean rutinas.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Se produce cuando el controlador de entrenadores es null.
        /// </exception>
        public RutinaController(EntrenadorController entrenadorController)
            : this(new RutinaRepository(), entrenadorController)
        {
        }


        /// <summary>
        /// Inicializa el controlador de rutinas con las dependencias
        /// proporcionadas, carga las rutinas almacenadas
        /// y determina el siguiente identificador disponible.
        /// </summary>
        /// <param name="repositorio">
        /// Repositorio utilizado para cargar y guardar las rutinas.
        /// </param>
        /// <param name="entrenadorController">
        /// Controlador utilizado para consultar y validar entrenadores.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Se produce cuando el repositorio o el controlador
        /// de entrenadores es null.
        /// </exception>
        public RutinaController(
            RutinaRepository repositorio,
            EntrenadorController entrenadorController)
        {
            this.repositorio = repositorio
                ?? throw new ArgumentNullException(nameof(repositorio));
            this.entrenadorController = entrenadorController
                ?? throw new ArgumentNullException(nameof(entrenadorController));

            
            rutinas = repositorio.CargarRutinas();

            
            siguienteId = rutinas.Count > 0
                ? rutinas.Max(r => r.Id) + 1
                : 1;
        }


        /// <summary>
        /// Crea una nueva rutina de entrenamiento y valida
        /// la información general, los días programados
        /// y los ejercicios asociados.
        /// Verifica que el entrenador creador sea personal
        /// y tenga su cuenta activa.
        /// Si los datos son válidos, guarda la rutina
        /// mediante el repositorio correspondiente.
        /// </summary>
        /// <param name="idEntrenadorCreador">
        /// Identificador del entrenador que creará la rutina.
        /// </param>
        /// <param name="nombre">
        /// Nombre obligatorio de la rutina, sujeto
        /// a la longitud máxima permitida.
        /// </param>
        /// <param name="objetivo">
        /// Objetivo principal de entrenamiento de la rutina.
        /// </param>
        /// <param name="dificultad">
        /// Nivel de dificultad de la rutina.
        /// </param>
        /// <param name="descripcion">
        /// Descripción obligatoria de la rutina, sujeta
        /// a la longitud máxima permitida.
        /// </param>
        /// <param name="duracionMinutos">
        /// Duración estimada de la rutina en minutos.
        /// Debe ser mayor que cero.
        /// </param>
        /// <param name="diasEntrenamiento">
        /// Días de la semana programados para realizar
        /// la rutina. Debe incluir al menos un día válido.
        /// Los días repetidos se eliminan automáticamente.
        /// </param>
        /// <param name="ejercicios">
        /// Colección de ejercicios que formarán parte
        /// de la rutina. Cada ejercicio debe cumplir
        /// con las reglas de validación establecidas.
        /// </param>
        /// <returns>
        /// La nueva rutina de entrenamiento creada
        /// y guardada correctamente.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el entrenador no cumple
        /// los requisitos, los datos generales son inválidos,
        /// no se seleccionan días válidos, no existen ejercicios
        /// o algún día programado no contiene ejercicios.
        /// </exception>
        /// <exception cref="ValidacionEjercicioException">
        /// Se produce cuando algún ejercicio contiene datos
        /// inválidos o existen ejercicios con el mismo orden
        /// dentro de un mismo día de entrenamiento.
        /// </exception>
        public Rutina CrearRutina(
            int? idEntrenadorCreador,
            string nombre,
            ObjetivoRutina? objetivo,
            NivelDificultad? dificultad,
            string descripcion,
            int duracionMinutos,
            IEnumerable<DiaSemana> diasEntrenamiento,
            IReadOnlyList<DatosEjercicio> ejercicios)
        {
            
            if (idEntrenadorCreador == null)
                throw new ArgumentException("Debe seleccionar el entrenador creador.");

            Entrenador creador = entrenadorController.ObtenerEntrenadorPorId(idEntrenadorCreador.Value)
                ?? throw new ArgumentException("El entrenador creador seleccionado no existe.");

            if (creador.Tipo != TipoEntrenador.EntrenadorPersonal)
                throw new ArgumentException(
                    "Solo un entrenador personal puede crear rutinas de ejercicio.");

            if (creador.Estado != EstadoCuenta.Activo)
                throw new ArgumentException("El entrenador creador no tiene la cuenta activa.");

            
            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException("Debe ingresar el nombre de la rutina.");

            if (nombre.Trim().Length > LongitudMaximaNombre)
                throw new ArgumentException(
                    $"El nombre de la rutina no puede superar {LongitudMaximaNombre} caracteres.");

            if (objetivo == null || !Enum.IsDefined(objetivo.Value))
                throw new ArgumentException("Debe seleccionar el objetivo de la rutina.");

            if (dificultad == null || !Enum.IsDefined(dificultad.Value))
                throw new ArgumentException("Debe seleccionar el nivel de dificultad.");

            if (string.IsNullOrWhiteSpace(descripcion))
                throw new ArgumentException("Debe ingresar la descripción de la rutina.");

            if (descripcion.Trim().Length > LongitudMaximaDescripcion)
                throw new ArgumentException(
                    $"La descripción de la rutina no puede superar {LongitudMaximaDescripcion} caracteres.");

            if (duracionMinutos <= 0)
                throw new ArgumentException(
                    "La duración estimada debe ser un número entero de minutos mayor que cero.");

            
            List<DiaSemana> dias = (diasEntrenamiento ?? Enumerable.Empty<DiaSemana>())
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            if (dias.Count == 0)
                throw new ArgumentException("Debe seleccionar al menos un día de entrenamiento.");

            if (dias.Any(d => !Enum.IsDefined(d)))
                throw new ArgumentException("Los días de entrenamiento seleccionados no son válidos.");

            
            if (ejercicios == null || ejercicios.Count == 0)
                throw new ArgumentException("La rutina debe contener al menos un ejercicio.");

            for (int i = 0; i < ejercicios.Count; i++)
                ValidarEjercicio(i, ejercicios[i], dias);

            
            var ordenRepetido = ejercicios
                .Select((e, indice) => new { e, indice })
                .GroupBy(x => new { x.e.Dia, x.e.Orden })
                .FirstOrDefault(g => g.Count() > 1);

            if (ordenRepetido != null)
            {
                var segundo = ordenRepetido.Skip(1).First();
                throw new ValidacionEjercicioException(
                    segundo.indice,
                    $"{DescribirEjercicio(segundo.indice, segundo.e)}: ya existe otro ejercicio " +
                    $"con el orden {segundo.e.Orden} en ese día.");
            }

            
            DiaSemana? diaSinEjercicios = dias
                .Cast<DiaSemana?>()
                .FirstOrDefault(d => ejercicios.All(e => e.Dia != d));

            if (diaSinEjercicios != null)
                throw new ArgumentException(
                    $"El día {NombreDia(diaSinEjercicios.Value)} no tiene ejercicios. " +
                    "Agregue al menos un ejercicio o desmárquelo.");

            
            List<EjercicioRutina> ejerciciosRutina = ejercicios
                .OrderBy(e => e.Dia)
                .ThenBy(e => e.Orden)
                .Select((e, indice) => new EjercicioRutina(
                    indice + 1,
                    e.Nombre,
                    e.Descripcion,
                    e.Dia!.Value,
                    e.Orden,
                    e.Series,
                    e.Repeticiones,
                    e.DescansoSegundos,
                    e.PesoRecomendadoKg,
                    e.Indicaciones))
                .ToList();

            Rutina nuevaRutina = new Rutina(
                siguienteId,
                nombre,
                objetivo.Value,
                dificultad.Value,
                descripcion,
                duracionMinutos,
                dias,
                ejerciciosRutina,
                creador.Id,
                DateTime.Now,
                EstadoRutina.Activa);

            rutinas.Add(nuevaRutina);

            try
            {
                
                repositorio.GuardarRutinas(rutinas);
            }
            catch
            {
                
                rutinas.Remove(nuevaRutina);
                throw;
            }

            siguienteId++;

            return nuevaRutina;
        }


        /// <summary>
        /// Obtiene todas las rutinas registradas
        /// en el controlador, independientemente de su estado.
        /// </summary>
        /// <returns>
        /// Nueva lista que contiene las rutinas registradas.
        /// </returns>
        public List<Rutina> ObtenerRutinas()
        {
            return new List<Rutina>(rutinas);
        }


        /// <summary>
        /// Obtiene únicamente las rutinas que se encuentran
        /// registradas con estado activo.
        /// </summary>
        /// <returns>
        /// Lista de rutinas cuyo estado es EstadoRutina.Activa,
        /// o una lista vacía si no existen coincidencias.
        /// </returns>
        public List<Rutina> ObtenerRutinasDisponibles()
        {
            return rutinas.Where(r => r.Estado == EstadoRutina.Activa).ToList();
        }


        /// <summary>
        /// Busca una rutina de entrenamiento mediante
        /// su identificador único.
        /// </summary>
        /// <param name="id">
        /// Identificador de la rutina que se desea buscar.
        /// </param>
        /// <returns>
        /// La rutina encontrada, o null si no existe
        /// una rutina con el identificador indicado.
        /// </returns>
        public Rutina? ObtenerRutinaPorId(int id)
        {
            return rutinas.FirstOrDefault(r => r.Id == id);
        }


        /// <summary>
        /// Indica si existen rutinas registradas en el sistema.
        /// Permite diferenciar entre la ausencia total de rutinas
        /// y una búsqueda que no produjo coincidencias.
        /// </summary>
        /// <param name="incluirEliminadas">
        /// Si es true, también se consideran las rutinas eliminadas.
        /// Por defecto solo se consideran las rutinas activas.
        /// </param>
        /// <returns>
        /// true si existe al menos una rutina que cumpla la condición;
        /// en caso contrario, false.
        /// </returns>
        public bool HayRutinasRegistradas(bool incluirEliminadas = false)
        {
            return incluirEliminadas
                ? rutinas.Count > 0
                : ObtenerRutinasDisponibles().Count > 0;
        }


        /// <summary>
        /// Busca rutinas de entrenamiento por nombre y objetivo.
        /// La búsqueda por nombre no distingue mayúsculas de minúsculas,
        /// sí distingue los acentos y encuentra coincidencias parciales.
        /// Ambos criterios son opcionales y pueden combinarse.
        /// Los resultados se ordenan alfabéticamente por nombre.
        /// </summary>
        /// <param name="texto">
        /// Texto que debe contener el nombre de la rutina.
        /// Si es null o está vacío, no se filtra por nombre.
        /// </param>
        /// <param name="objetivo">
        /// Objetivo que deben tener las rutinas.
        /// Si es null, no se filtra por objetivo.
        /// </param>
        /// <param name="incluirEliminadas">
        /// Si es true, incluye las rutinas eliminadas.
        /// Por defecto solo se devuelven las rutinas activas.
        /// </param>
        /// <returns>
        /// Nueva lista con las rutinas que cumplen los criterios,
        /// ordenadas por nombre, o una lista vacía si no hay coincidencias.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el objetivo indicado no es válido.
        /// </exception>
        public List<Rutina> BuscarRutinas(
            string? texto = null,
            ObjetivoRutina? objetivo = null,
            bool incluirEliminadas = false)
        {
            if (objetivo != null && !Enum.IsDefined(objetivo.Value))
                throw new ArgumentException("El objetivo seleccionado no es válido.");

            string busqueda = texto?.Trim() ?? string.Empty;

            // Se reutiliza el criterio de disponibilidad ya existente.
            IEnumerable<Rutina> consulta = incluirEliminadas
                ? rutinas
                : ObtenerRutinasDisponibles();

            return consulta
                .Where(r => busqueda.Length == 0 ||
                            r.Nombre.Contains(busqueda, StringComparison.OrdinalIgnoreCase))
                .Where(r => objetivo == null || r.Objetivo == objetivo.Value)
                .OrderBy(r => r.Nombre, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(r => r.Id)
                .ToList();
        }

        private static void ValidarEjercicio(
            int indice,
            DatosEjercicio ejercicio,
            List<DiaSemana> dias)
        {
            if (ejercicio == null)
                throw new ValidacionEjercicioException(
                    indice, $"Ejercicio {indice + 1}: los datos no son válidos.");

            string descripcion = DescribirEjercicio(indice, ejercicio);

            [System.Diagnostics.CodeAnalysis.DoesNotReturn]
            void Error(string mensaje) =>
                throw new ValidacionEjercicioException(indice, $"{descripcion}: {mensaje}");

            if (string.IsNullOrWhiteSpace(ejercicio.Nombre))
                Error("debe ingresar el nombre del ejercicio.");

            if (ejercicio.Nombre.Trim().Length > LongitudMaximaNombreEjercicio)
                Error($"el nombre no puede superar {LongitudMaximaNombreEjercicio} caracteres.");

            if (string.IsNullOrWhiteSpace(ejercicio.Descripcion))
                Error("debe ingresar la descripción o indicación básica de ejecución.");

            if (ejercicio.Descripcion.Trim().Length > LongitudMaximaDescripcionEjercicio)
                Error($"la descripción no puede superar {LongitudMaximaDescripcionEjercicio} caracteres.");

            if (ejercicio.Dia == null || !Enum.IsDefined(ejercicio.Dia.Value))
                Error("debe seleccionar el día de entrenamiento del ejercicio.");

            if (!dias.Contains(ejercicio.Dia!.Value))
                Error($"el día {NombreDia(ejercicio.Dia.Value)} no está seleccionado como día de entrenamiento.");

            if (ejercicio.Orden <= 0)
                Error("el orden de ejecución debe ser un número entero mayor que cero.");

            if (ejercicio.Series <= 0)
                Error("las series deben ser un número entero mayor que cero.");

            if (ejercicio.Repeticiones <= 0)
                Error("las repeticiones deben ser un número entero mayor que cero.");

            if (ejercicio.DescansoSegundos < 0)
                Error("el tiempo de descanso no puede ser negativo.");

            if (ejercicio.PesoRecomendadoKg < 0)
                Error("el peso recomendado no puede ser negativo.");

            if (ejercicio.Indicaciones?.Trim().Length > LongitudMaximaIndicaciones)
                Error($"las indicaciones no pueden superar {LongitudMaximaIndicaciones} caracteres.");
        }

        private static string DescribirEjercicio(int indice, DatosEjercicio ejercicio)
        {
            return string.IsNullOrWhiteSpace(ejercicio.Nombre)
                ? $"Ejercicio {indice + 1}"
                : $"Ejercicio {indice + 1} ({ejercicio.Nombre.Trim()})";
        }


        /// <summary>
        /// Obtiene el nombre en español de un día
        /// de la semana representado por la enumeración DiaSemana.
        /// </summary>
        /// <param name="dia">
        /// Día de la semana cuyo nombre se desea obtener.
        /// </param>
        /// <returns>
        /// Nombre del día de la semana en español.
        /// Si el valor no coincide con un día definido,
        /// devuelve su representación como texto.
        /// </returns>
        public static string NombreDia(DiaSemana dia) => dia switch
        {
            DiaSemana.Lunes => "lunes",
            DiaSemana.Martes => "martes",
            DiaSemana.Miercoles => "miércoles",
            DiaSemana.Jueves => "jueves",
            DiaSemana.Viernes => "viernes",
            DiaSemana.Sabado => "sábado",
            DiaSemana.Domingo => "domingo",
            _ => dia.ToString()
        };
    }
}
