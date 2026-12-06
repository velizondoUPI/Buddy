namespace Buddy.Models
{
    /// <summary>
    /// Identifica los indicadores de una medición física sobre los que se calculan estadísticas de progreso.
    /// Los valores son explícitos para que su orden y su número no cambien si se agregan indicadores.
    /// </summary>
    public enum TipoIndicadorFisico
    {
        /// <summary>
        /// Peso corporal, en kilogramos (<see cref="MedicionFisica.PesoKg"/>).
        /// </summary>
        Peso = 0,

        /// <summary>
        /// Estatura, en centímetros (<see cref="MedicionFisica.EstaturaCm"/>).
        /// </summary>
        Estatura = 1,

        /// <summary>
        /// Índice de masa corporal calculado por la medición, en kg/m² (<see cref="MedicionFisica.Imc"/>).
        /// </summary>
        Imc = 2,

        /// <summary>
        /// Perímetro de la cintura, en centímetros (<see cref="MedicionFisica.CinturaCm"/>).
        /// </summary>
        Cintura = 3,

        /// <summary>
        /// Perímetro del pecho, en centímetros (<see cref="MedicionFisica.PechoCm"/>).
        /// </summary>
        Pecho = 4,

        /// <summary>
        /// Perímetro de la cadera, en centímetros (<see cref="MedicionFisica.CaderaCm"/>).
        /// </summary>
        Cadera = 5,

        /// <summary>
        /// Perímetro del brazo, en centímetros (<see cref="MedicionFisica.BrazoCm"/>).
        /// </summary>
        Brazo = 6,

        /// <summary>
        /// Perímetro del muslo, en centímetros (<see cref="MedicionFisica.MusloCm"/>).
        /// </summary>
        Muslo = 7,

        /// <summary>
        /// Porcentaje de grasa corporal (<see cref="MedicionFisica.PorcentajeGrasa"/>).
        /// </summary>
        PorcentajeGrasa = 8
    }
}
