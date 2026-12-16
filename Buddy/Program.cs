using System.IO;
using Buddy.Controllers;
using Buddy.Views;

namespace Buddy
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            UsuarioController usuarioController;
            EntrenadorController entrenadorController;
            RutinaController rutinaController;
            AsignacionRutinaController asignacionController;

            try
            {
                usuarioController = new UsuarioController();
                entrenadorController = new EntrenadorController(usuarioController);

                usuarioController.ConfigurarCuentasExternas(entrenadorController);

                rutinaController = new RutinaController(entrenadorController);

                asignacionController = new AsignacionRutinaController(
                    usuarioController, entrenadorController, rutinaController);

                rutinaController.ConfigurarAsignaciones(asignacionController);
            }
            catch (Exception ex) when (
                ex is InvalidOperationException ||
                ex is IOException ||
                ex is UnauthorizedAccessException)
            {
                MessageBox.Show(
                    "No se pudieron cargar los datos de Buddy.\n\n" + ex.Message,
                    "Buddy - Error al iniciar",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            Application.Run(new FrmPrincipal(
                usuarioController, entrenadorController, rutinaController, asignacionController));
        }
    }
}
