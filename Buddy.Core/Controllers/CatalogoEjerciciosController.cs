using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Buddy.Data;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Gestiona el catálogo de ejercicios, que se guarda mediante <see cref="EjercicioCatalogoRepository"/>:
    /// el administrador registra, edita, desactiva y reactiva ejercicios, y los entrenadores los seleccionan
    /// en sus rutinas.
    /// </summary>
    /// <remarks>
    /// Los ejercicios no se eliminan. Las rutinas guardan una copia del nombre y no un vínculo, por lo que editar o
    /// desactivar un ejercicio solo afecta a las selecciones futuras. <see cref="PrepararSeleccion"/> debe llamarse antes
    /// de crear o modificar una rutina, dentro de la misma operación.
    /// </remarks>
    public class CatalogoEjerciciosController
    {
        // Catálogo de una instalación nueva. Se guarda junto con el primer cambio del administrador.
        private static readonly (string Nombre, string Descripcion)[] ejerciciosIniciales =
        {
            ("Sentadillas", "Pies al ancho de los hombros; baje la cadera con la espalda recta hasta que los muslos queden paralelos al suelo."),
            ("Press de banca", "Acostado en el banco, baje la barra de forma controlada hasta el pecho y empújela hasta extender los brazos."),
            ("Peso muerto", "Con la espalda recta y la barra cerca del cuerpo, levántela extendiendo las piernas y la cadera al mismo tiempo."),
            ("Zancadas", "Dé un paso largo al frente y baje hasta formar un ángulo de 90 grados en ambas rodillas; alterne las piernas."),
            ("Flexiones", "Con el cuerpo alineado y las manos al ancho de los hombros, baje el pecho hacia el suelo y empuje."),
            ("Dominadas", "Colgado de la barra con las palmas al frente, suba hasta pasar la barbilla y baje de forma controlada."),
            ("Remo con barra", "Con el torso inclinado y la espalda recta, lleve la barra hacia el abdomen juntando los omóplatos."),
            ("Press militar", "De pie y con el abdomen firme, empuje la barra desde los hombros hasta extender los brazos sobre la cabeza."),
            ("Curl de bíceps", "Con los codos pegados al cuerpo, flexione los brazos para subir el peso y bájelo lentamente."),
            ("Extensión de tríceps", "En la polea y con los codos fijos a los lados, empuje hacia abajo hasta extender los brazos."),
            ("Abdominales", "Boca arriba y con las rodillas flexionadas, eleve el torso contrayendo el abdomen, sin tirar del cuello."),
            ("Caminata rápida", "Camine en la banda a un ritmo constante que eleve la respiración, con la espalda erguida.")
        };

        private readonly List<EjercicioCatalogo> ejercicios;
        private readonly EjercicioCatalogoRepository repositorio;
        private int siguienteId;

        /// <summary>
        /// Inicializa el controlador y carga el catálogo. Si el catálogo todavía no existe, comienza con los
        /// ejercicios iniciales sin escribir ningún archivo. Un archivo dañado nunca se sustituye por ellos.
        /// </summary>
        /// <param name="repositorio">Repositorio utilizado para cargar y guardar el catálogo.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando el repositorio es null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Se produce cuando no es posible recuperar el catálogo o contiene identificadores o nombres repetidos.
        /// </exception>
        public CatalogoEjerciciosController(EjercicioCatalogoRepository repositorio)
        {
            this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
            ejercicios = repositorio.ExisteCatalogo ? repositorio.CargarEjercicios() : CrearCatalogoInicial();
            ValidarConsistencia(ejercicios);
            siguienteId = ejercicios.Count > 0 ? ejercicios.Max(e => e.Id) + 1 : 1;
        }

        /// <summary>
        /// Indica si el catálogo se recuperó desde la copia de respaldo.
        /// En ese caso el repositorio no permite guardar cambios.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo => repositorio.DatosRecuperadosDelRespaldo;

        /// <summary>
        /// Registra un ejercicio activo en el catálogo.
        /// </summary>
        /// <param name="sesion">Sesión de quien realiza el cambio; debe ser un administrador.</param>
        /// <param name="nombre">Nombre, que no puede repetirse.</param>
        /// <param name="descripcion">Descripción o indicación básica de ejecución.</param>
        /// <returns>El ejercicio registrado.</returns>
        /// <exception cref="UnauthorizedAccessException">La sesión no es de un administrador.</exception>
        /// <exception cref="ArgumentException">Los datos no son válidos o el nombre ya existe.</exception>
        /// <exception cref="InvalidOperationException">El catálogo se recuperó desde el respaldo.</exception>
        public EjercicioCatalogo Registrar(SesionIniciada sesion, string nombre, string descripcion)
        {
            VerificarAdministrador(sesion);
            EjercicioCatalogo nuevo = new EjercicioCatalogo(siguienteId, nombre, descripcion, EstadoEjercicio.Activo);
            ValidarNombreDisponible(nuevo);
            Guardar(new List<EjercicioCatalogo>(ejercicios) { nuevo });
            siguienteId++;
            return nuevo;
        }

        /// <summary>
        /// Cambia el nombre y la descripción de un ejercicio, y conserva su identificador y su estado.
        /// Las rutinas ya creadas no cambian.
        /// </summary>
        /// <param name="sesion">Sesión de quien realiza el cambio; debe ser un administrador.</param>
        /// <param name="id">Identificador del ejercicio.</param>
        /// <param name="nombre">Nuevo nombre, que no puede pertenecer a otro ejercicio.</param>
        /// <param name="descripcion">Nueva descripción.</param>
        /// <returns>El ejercicio modificado.</returns>
        /// <exception cref="UnauthorizedAccessException">La sesión no es de un administrador.</exception>
        /// <exception cref="ArgumentException">El ejercicio no existe, los datos no son válidos o el nombre ya existe.</exception>
        /// <exception cref="InvalidOperationException">El catálogo se recuperó desde el respaldo.</exception>
        public EjercicioCatalogo Editar(SesionIniciada sesion, int id, string nombre, string descripcion)
        {
            VerificarAdministrador(sesion);
            EjercicioCatalogo actual = Obtener(id);
            EjercicioCatalogo editado = new EjercicioCatalogo(actual.Id, nombre, descripcion, actual.Estado);
            ValidarNombreDisponible(editado);
            Reemplazar(editado);
            return editado;
        }

        /// <summary>
        /// Desactiva un ejercicio: deja de ofrecerse en las rutinas, pero se conserva en las que ya lo tenían.
        /// </summary>
        /// <param name="sesion">Sesión de quien realiza el cambio; debe ser un administrador.</param>
        /// <param name="id">Identificador del ejercicio.</param>
        /// <returns>El ejercicio desactivado.</returns>
        /// <exception cref="UnauthorizedAccessException">La sesión no es de un administrador.</exception>
        /// <exception cref="ArgumentException">El ejercicio no existe o ya estaba inactivo.</exception>
        /// <exception cref="InvalidOperationException">El catálogo se recuperó desde el respaldo.</exception>
        public EjercicioCatalogo Desactivar(SesionIniciada sesion, int id) =>
            CambiarEstado(sesion, id, EstadoEjercicio.Inactivo, "El ejercicio ya está inactivo.");

        /// <summary>
        /// Reactiva un ejercicio para que vuelva a ofrecerse en las rutinas.
        /// </summary>
        /// <param name="sesion">Sesión de quien realiza el cambio; debe ser un administrador.</param>
        /// <param name="id">Identificador del ejercicio.</param>
        /// <returns>El ejercicio reactivado.</returns>
        /// <exception cref="UnauthorizedAccessException">La sesión no es de un administrador.</exception>
        /// <exception cref="ArgumentException">El ejercicio no existe o ya estaba activo.</exception>
        /// <exception cref="InvalidOperationException">El catálogo se recuperó desde el respaldo.</exception>
        public EjercicioCatalogo Reactivar(SesionIniciada sesion, int id) =>
            CambiarEstado(sesion, id, EstadoEjercicio.Activo, "El ejercicio ya está activo.");

        /// <summary>
        /// Obtiene los ejercicios ordenados por nombre.
        /// </summary>
        /// <param name="estado">Estado por el que se filtra, o null para obtener todos.</param>
        /// <returns>Nueva lista con los ejercicios, o una lista vacía si no hay coincidencias.</returns>
        public List<EjercicioCatalogo> ObtenerEjercicios(EstadoEjercicio? estado = null) =>
            ejercicios
                .Where(e => estado == null || e.Estado == estado)
                .OrderBy(e => e.Nombre, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

        /// <summary>
        /// Comprueba los ejercicios elegidos para una rutina y los prepara para guardarla. Un ejercicio que la rutina
        /// ya tenía se conserva con su identificador, aunque esté inactivo o no exista en el catálogo. Los nuevos y
        /// los que sustituyen a otro deben estar activos, y se envían sin identificador para que la rutina les
        /// asigne uno que nunca se haya usado: así no se mezclan sus registros de cargas.
        /// </summary>
        /// <param name="seleccion">Ejercicios enviados por el formulario.</param>
        /// <param name="rutinaGuardada">
        /// Rutina almacenada que se modifica, o null si se crea una nueva. Con ella se comprueba qué ejercicios
        /// ya existían, sin confiar en los datos del formulario.
        /// </param>
        /// <returns>Nueva lista con los ejercicios, en el mismo orden, lista para <see cref="RutinaController"/>.</returns>
        /// <exception cref="ArgumentNullException">Se produce cuando la selección es null.</exception>
        /// <exception cref="ValidacionEjercicioException">
        /// Se produce cuando un ejercicio nuevo o sustituto no está activo en el catálogo, o cuando se indica un
        /// identificador que no pertenece a la rutina almacenada.
        /// </exception>
        public List<DatosEjercicio> PrepararSeleccion(IReadOnlyList<DatosEjercicio> seleccion, Rutina? rutinaGuardada)
        {
            ArgumentNullException.ThrowIfNull(seleccion);
            return seleccion.Select((e, indice) => PrepararEjercicio(e, indice, rutinaGuardada)).ToList();
        }

        /// <summary>
        /// Indica si dos nombres corresponden al mismo ejercicio, sin distinguir mayúsculas, tildes ni espacios sobrantes.
        /// </summary>
        public static bool SonEquivalentes(string? nombre, string? otro) =>
            string.Compare(nombre?.Trim(), otro?.Trim(), CultureInfo.InvariantCulture,
                CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0;

        private DatosEjercicio PrepararEjercicio(DatosEjercicio elegido, int indice, Rutina? rutinaGuardada)
        {
            if (string.IsNullOrWhiteSpace(elegido.Nombre))
                throw new ValidacionEjercicioException(indice, $"Ejercicio {indice + 1}: debe seleccionar un ejercicio del catálogo.");
            if (elegido.Id != null)
            {
                EjercicioRutina guardado = rutinaGuardada?.Ejercicios.FirstOrDefault(e => e.Id == elegido.Id)
                    ?? throw new ValidacionEjercicioException(
                        indice, $"Ejercicio {indice + 1}: el ejercicio con identificador {elegido.Id} no pertenece a esta rutina.");
                if (SonEquivalentes(guardado.Nombre, elegido.Nombre))
                    return elegido with { Nombre = guardado.Nombre };
            }
            EjercicioCatalogo disponible = ejercicios.FirstOrDefault(
                    e => e.Estado == EstadoEjercicio.Activo && SonEquivalentes(e.Nombre, elegido.Nombre))
                ?? throw new ValidacionEjercicioException(
                    indice, $"Ejercicio {indice + 1}: \"{elegido.Nombre.Trim()}\" no está disponible en el catálogo. Seleccione otro ejercicio.");
            return elegido with { Nombre = disponible.Nombre, Id = null };
        }

        private EjercicioCatalogo CambiarEstado(SesionIniciada sesion, int id, EstadoEjercicio estado, string mensajeSinCambio)
        {
            VerificarAdministrador(sesion);
            EjercicioCatalogo actual = Obtener(id);
            if (actual.Estado == estado)
                throw new ArgumentException(mensajeSinCambio);
            EjercicioCatalogo cambiado = new EjercicioCatalogo(actual.Id, actual.Nombre, actual.Descripcion, estado);
            Reemplazar(cambiado);
            return cambiado;
        }

        private EjercicioCatalogo Obtener(int id) =>
            ejercicios.FirstOrDefault(e => e.Id == id) ?? throw new ArgumentException("El ejercicio seleccionado no existe.");

        // Los inactivos también cuentan: se reactivan en lugar de registrarse otra vez.
        private void ValidarNombreDisponible(EjercicioCatalogo ejercicio)
        {
            EjercicioCatalogo? repetido = ejercicios.FirstOrDefault(
                e => e.Id != ejercicio.Id && SonEquivalentes(e.Nombre, ejercicio.Nombre));
            if (repetido != null)
                throw new ArgumentException(repetido.Estado == EstadoEjercicio.Activo
                    ? $"Ya existe el ejercicio \"{repetido.Nombre}\" en el catálogo."
                    : $"Ya existe el ejercicio \"{repetido.Nombre}\" en el catálogo, pero está inactivo. Puede reactivarlo.");
        }

        private void Reemplazar(EjercicioCatalogo actualizado) =>
            Guardar(ejercicios.Select(e => e.Id == actualizado.Id ? actualizado : e).ToList());

        // Guarda primero la copia; la memoria solo cambia si el guardado tuvo éxito.
        private void Guardar(List<EjercicioCatalogo> copia)
        {
            repositorio.GuardarEjercicios(copia);
            ejercicios.Clear();
            ejercicios.AddRange(copia);
        }

        // Quien llama comprueba además que la cuenta siga activa, como en los demás módulos.
        private static void VerificarAdministrador(SesionIniciada sesion)
        {
            ArgumentNullException.ThrowIfNull(sesion);
            if (sesion.Rol != RolAcceso.Administrador)
                throw new UnauthorizedAccessException(CuentaController.MensajeSinPermiso);
        }

        private static List<EjercicioCatalogo> CrearCatalogoInicial() =>
            ejerciciosIniciales
                .Select((e, indice) => new EjercicioCatalogo(indice + 1, e.Nombre, e.Descripcion, EstadoEjercicio.Activo))
                .ToList();

        // Aplica al cargar las mismas reglas de unicidad que el registro.
        private static void ValidarConsistencia(List<EjercicioCatalogo> cargados)
        {
            if (cargados.Select(e => e.Id).Distinct().Count() != cargados.Count)
                throw new InvalidOperationException("El catálogo de ejercicios contiene identificadores repetidos.");
            EjercicioCatalogo? repetido = cargados.FirstOrDefault(e => cargados.Any(o => o.Id != e.Id && SonEquivalentes(o.Nombre, e.Nombre)));
            if (repetido != null)
                throw new InvalidOperationException($"El catálogo de ejercicios contiene repetido el nombre \"{repetido.Nombre}\".");
        }
    }
}
