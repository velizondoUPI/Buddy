using System;
using System.Collections.Generic;
using System.Linq;
using Buddy.Models;

namespace Buddy.Controllers
{
    /// <summary>
    /// Calcula estadísticas de progreso físico a partir de las mediciones consultadas mediante
    /// <see cref="MedicionController"/>. Es de solo lectura: no tiene repositorio, no guarda resultados y ninguna de
    /// sus operaciones escribe datos ni modifica las mediciones.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Flujo previsto para Blazor: tomar el usuario autenticado (solo el personal autorizado puede elegir a otro);
    /// calcular el período con los límites desde y hasta; mostrar por cada indicador de <see cref="ObtenerEstadisticas"/>
    /// el valor inicial, el final, la diferencia con su <see cref="EstadisticaIndicador.UnidadDiferencia"/> y la
    /// cantidad de valores; y alimentar la gráfica con <see cref="ObtenerEvolucion"/>. La interfaz debe distinguir:
    /// usuario sin mediciones y período sin coincidencias (ambos con CantidadMediciones en cero, separados con
    /// <see cref="MedicionController.HayMediciones"/> y sus mensajes); indicador sin valores (CantidadValores en cero);
    /// indicador con un único valor (diferencia null, con <see cref="MensajeDatosInsuficientes"/>); e indicador sin
    /// variación (diferencia cero). Si un indicador tiene valores y su FechaFinal es distinta de
    /// <see cref="ResumenProgreso.FechaUltimaMedicion"/>, la última medición no lo incluye; para un mismo usuario la
    /// fecha identifica la medición, porque no puede haber dos con la misma fecha y hora.
    /// </para>
    /// <para>
    /// Las diferencias no se clasifican como mejoras o empeoramientos y no se generan diagnósticos ni recomendaciones.
    /// Validar el identificador del usuario no sustituye la autenticación ni la autorización. Los formularios, las
    /// gráficas y los selectores de períodos predefinidos quedan pendientes para Blazor.
    /// </para>
    /// </remarks>
    public class EstadisticasProgresoController
    {
        /// <summary>
        /// Mensaje para un indicador con menos de dos valores, cuya diferencia no puede calcularse.
        /// </summary>
        public const string MensajeDatosInsuficientes =
            "Se necesitan al menos dos mediciones con este indicador para calcular la diferencia.";

        /// <summary>
        /// Mensaje para advertir que las estadísticas se calcularon con mediciones recuperadas desde el respaldo.
        /// </summary>
        public const string MensajeDatosDeRespaldo =
            "Las mediciones se recuperaron desde una copia de respaldo; las estadísticas podrían no incluir las mediciones más recientes.";

        private const string MensajeIndicadorInvalido = "El indicador seleccionado no es válido.";
        private const string UnidadPuntosPorcentuales = "puntos porcentuales";

        private readonly MedicionController medicionController;

        /// <summary>
        /// Inicializa el controlador de estadísticas con el controlador que ya cargó las mediciones.
        /// </summary>
        /// <param name="medicionController">Controlador utilizado para consultar las mediciones.</param>
        /// <exception cref="ArgumentNullException">Se produce cuando el controlador de mediciones es null.</exception>
        public EstadisticasProgresoController(MedicionController medicionController)
        {
            this.medicionController = medicionController ?? throw new ArgumentNullException(nameof(medicionController));
        }

        /// <summary>
        /// Indica si las mediciones se recuperaron desde la copia de respaldo. Las estadísticas se calculan igualmente,
        /// pero la interfaz debe mostrar <see cref="MensajeDatosDeRespaldo"/>: la última medición disponible no es
        /// necesariamente la última que se registró.
        /// </summary>
        public bool DatosRecuperadosDelRespaldo => medicionController.DatosRecuperadosDelRespaldo;

        /// <summary>
        /// Obtiene el nombre visible de un indicador.
        /// </summary>
        /// <param name="tipo">Indicador cuyo nombre se desea obtener.</param>
        /// <returns>Nombre del indicador, por ejemplo "Peso" o "Grasa corporal".</returns>
        /// <exception cref="ArgumentException">Se produce cuando el indicador no es válido.</exception>
        public static string NombreIndicador(TipoIndicadorFisico tipo) => Describir(tipo).Nombre;

        /// <summary>
        /// Calcula las estadísticas de los nueve indicadores de un usuario en un período, a partir de una única consulta
        /// de sus mediciones. Cada indicador usa solo las mediciones en las que tiene valor: los null no se convierten en
        /// cero ni se interpolan, y nunca se toma una medición anterior al período como referencia. No exige que el
        /// usuario siga registrado. No modifica datos ni escribe archivos.
        /// </summary>
        /// <param name="idUsuario">Usuario cuyo progreso se consulta, mayor que cero.</param>
        /// <param name="desde">Primer día incluido, según la fecha de medición; se ignora la hora. Null para no limitar.</param>
        /// <param name="hasta">Último día incluido, según la fecha de medición; se ignora la hora. Null para no limitar.</param>
        /// <returns>
        /// Resumen con la cantidad de mediciones, sus fechas extremas y los nueve indicadores en el orden de
        /// <see cref="TipoIndicadorFisico"/>; sin mediciones, las fechas son null y cada indicador tiene cero valores.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando no se selecciona un usuario, su identificador es menor o igual a cero
        /// o la fecha inicial es posterior a la final.
        /// </exception>
        public ResumenProgreso ObtenerEstadisticas(int? idUsuario, DateTime? desde = null, DateTime? hasta = null)
        {
            List<MedicionFisica> mediciones = ObtenerMedicionesAscendentes(idUsuario, desde, hasta);
            List<EstadisticaIndicador> indicadores = Enum.GetValues<TipoIndicadorFisico>()
                .Select(tipo => CalcularIndicador(mediciones, tipo)).ToList();
            return new ResumenProgreso(mediciones.Count, mediciones.FirstOrDefault()?.FechaMedicion,
                mediciones.LastOrDefault()?.FechaMedicion, indicadores.AsReadOnly());
        }

        /// <summary>
        /// Obtiene la evolución de un indicador de un usuario en un período: un punto por cada medición, en orden
        /// cronológico ascendente y, a igual fecha y hora, por identificador ascendente. Ese desempate no llega a
        /// usarse con un solo usuario, porque no puede tener dos mediciones con la misma fecha y hora. Conserva los
        /// puntos sin valor, no agrupa por día ni interpola. No modifica datos ni escribe archivos.
        /// </summary>
        /// <param name="idUsuario">Usuario cuyo progreso se consulta, mayor que cero.</param>
        /// <param name="tipo">Indicador cuya evolución se consulta.</param>
        /// <param name="desde">Primer día incluido, según la fecha de medición; se ignora la hora. Null para no limitar.</param>
        /// <param name="hasta">Último día incluido, según la fecha de medición; se ignora la hora. Null para no limitar.</param>
        /// <returns>Nueva lista con los puntos de la evolución, o una lista vacía si no hay mediciones.</returns>
        /// <exception cref="ArgumentException">
        /// Se produce cuando el indicador no es válido, no se selecciona un usuario, su identificador es menor o igual
        /// a cero o la fecha inicial es posterior a la final.
        /// </exception>
        public List<PuntoEvolucion> ObtenerEvolucion(
            int? idUsuario, TipoIndicadorFisico tipo, DateTime? desde = null, DateTime? hasta = null)
        {
            if (!Enum.IsDefined(tipo))
                throw new ArgumentException(MensajeIndicadorInvalido);
            return ObtenerMedicionesAscendentes(idUsuario, desde, hasta)
                .Select(m => new PuntoEvolucion(m.Id, m.FechaMedicion, ObtenerValor(m, tipo))).ToList();
        }

        // Reutiliza las validaciones, los filtros y el orden del historial, y lo invierte para obtener el orden
        // ascendente por fecha e identificador. La lista es nueva, por lo que invertirla no afecta al historial.
        private List<MedicionFisica> ObtenerMedicionesAscendentes(int? idUsuario, DateTime? desde, DateTime? hasta)
        {
            if (idUsuario == null)
                throw new ArgumentException("Debe seleccionar un usuario.");
            List<MedicionFisica> mediciones = medicionController.ObtenerMediciones(idUsuario, desde, hasta);
            mediciones.Reverse();
            return mediciones;
        }

        private static EstadisticaIndicador CalcularIndicador(List<MedicionFisica> mediciones, TipoIndicadorFisico tipo)
        {
            string unidad = Describir(tipo).Unidad;
            string unidadDiferencia = tipo == TipoIndicadorFisico.PorcentajeGrasa ? UnidadPuntosPorcentuales : unidad;
            var valores = mediciones
                .Select(m => (m.FechaMedicion, Valor: ObtenerValor(m, tipo)))
                .Where(v => v.Valor != null).ToList();
            if (valores.Count == 0)
                return new EstadisticaIndicador(tipo, unidad, unidadDiferencia, 0, null, null, null, null, null);
            var inicial = valores[0];
            var final = valores[^1];
            // Con un solo valor no hay diferencia: la falta de datos no se presenta como ausencia de cambios.
            return new EstadisticaIndicador(tipo, unidad, unidadDiferencia, valores.Count, inicial.Valor, inicial.FechaMedicion,
                final.Valor, final.FechaMedicion, valores.Count >= 2 ? final.Valor - inicial.Valor : null);
        }

        // El IMC se toma de la medición, que ya lo calcula y redondea; no se repite su fórmula.
        private static decimal? ObtenerValor(MedicionFisica medicion, TipoIndicadorFisico tipo) => tipo switch
        {
            TipoIndicadorFisico.Peso => medicion.PesoKg,
            TipoIndicadorFisico.Estatura => medicion.EstaturaCm,
            TipoIndicadorFisico.Imc => medicion.Imc,
            TipoIndicadorFisico.Cintura => medicion.CinturaCm,
            TipoIndicadorFisico.Pecho => medicion.PechoCm,
            TipoIndicadorFisico.Cadera => medicion.CaderaCm,
            TipoIndicadorFisico.Brazo => medicion.BrazoCm,
            TipoIndicadorFisico.Muslo => medicion.MusloCm,
            TipoIndicadorFisico.PorcentajeGrasa => medicion.PorcentajeGrasa,
            _ => throw new ArgumentException(MensajeIndicadorInvalido)
        };

        // Único lugar donde se definen el nombre y la unidad de cada indicador.
        private static (string Nombre, string Unidad) Describir(TipoIndicadorFisico tipo) => tipo switch
        {
            TipoIndicadorFisico.Peso => ("Peso", "kg"),
            TipoIndicadorFisico.Estatura => ("Estatura", "cm"),
            TipoIndicadorFisico.Imc => ("IMC", "kg/m²"),
            TipoIndicadorFisico.Cintura => ("Cintura", "cm"),
            TipoIndicadorFisico.Pecho => ("Pecho", "cm"),
            TipoIndicadorFisico.Cadera => ("Cadera", "cm"),
            TipoIndicadorFisico.Brazo => ("Brazo", "cm"),
            TipoIndicadorFisico.Muslo => ("Muslo", "cm"),
            TipoIndicadorFisico.PorcentajeGrasa => ("Grasa corporal", "%"),
            _ => throw new ArgumentException(MensajeIndicadorInvalido)
        };
    }
}
