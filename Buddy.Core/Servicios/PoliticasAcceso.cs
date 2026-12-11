using System;
using System.Collections.Generic;
using System.Linq;
using Buddy.Models;

namespace Buddy.Servicios
{
    /// <summary>
    /// Tabla de permisos de Buddy.Web: qué roles pueden entrar a cada grupo de módulos.
    /// Buddy.Web registra estas políticas y las usa en las páginas y en el menú.
    /// Qué datos ve cada rol dentro de un módulo lo decide <c>ControlAccesoDatos</c>.
    /// </summary>
    public static class PoliticasAcceso
    {
        /// <summary>Usuarios, entrenadores, clases y visitas: solo el administrador.</summary>
        public const string GestionGimnasio = "GestionGimnasio";

        /// <summary>Rutinas y asignaciones: administrador y entrenadores.</summary>
        public const string Entrenamiento = "Entrenamiento";

        /// <summary>
        /// Rutinas asignadas, mediciones, metas, cargas, estadísticas, insignias y notificaciones:
        /// los tres roles. Cada socio consulta solo sus propios datos.
        /// </summary>
        public const string Seguimiento = "Seguimiento";

        /// <summary>
        /// Pagos, facturas y notificaciones de mensualidades: administrador y socios. El entrenador no los consulta.
        /// Cada socio consulta solo sus propios datos.
        /// </summary>
        public const string ConsultaPagos = "ConsultaPagos";

        private static readonly Dictionary<string, RolAcceso[]> rolesPorPolitica = new()
        {
            [GestionGimnasio] = [RolAcceso.Administrador],
            [Entrenamiento] = [RolAcceso.Administrador, RolAcceso.Entrenador],
            [Seguimiento] = [RolAcceso.Administrador, RolAcceso.Entrenador, RolAcceso.Usuario],
            [ConsultaPagos] = [RolAcceso.Administrador, RolAcceso.Usuario]
        };


        /// <summary>Nombres de todas las políticas.</summary>
        public static IReadOnlyList<string> Nombres { get; } = rolesPorPolitica.Keys.ToList().AsReadOnly();


        /// <summary>
        /// Obtiene los roles que permite una política.
        /// </summary>
        /// <exception cref="ArgumentException">La política no existe.</exception>
        public static IReadOnlyList<RolAcceso> RolesDe(string politica) =>
            rolesPorPolitica.TryGetValue(politica, out RolAcceso[]? roles)
                ? Array.AsReadOnly(roles)
                : throw new ArgumentException("La política de acceso no existe.", nameof(politica));


        /// <summary>
        /// Indica si un rol puede entrar a los módulos de una política.
        /// </summary>
        public static bool Permite(string politica, RolAcceso rol) =>
            rolesPorPolitica.TryGetValue(politica, out RolAcceso[]? roles) && roles.Contains(rol);
    }
}
