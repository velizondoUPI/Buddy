using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using Buddy.Controllers;
using Buddy.Models;

namespace Buddy.Views
{
    /// <summary>
    /// Representa el formulario de consulta de usuarios del sistema Buddy.
    /// Permite visualizar los usuarios registrados, buscar por nombre
    /// o nombre de usuario, consultar sus datos y acceder
    /// a la actualización de su información.
    /// </summary>
    public partial class FrmConsultaUsuarios : Form
    {
        private readonly UsuarioController usuarioController;




        /// <summary>
        /// Inicializa el formulario de consulta de usuarios
        /// y establece el controlador utilizado para obtener
        /// y administrar la información de los usuarios.
        /// </summary>
        /// <param name="usuarioController">
        /// Controlador encargado de gestionar los usuarios registrados.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Se produce cuando el controlador recibido es nulo.
        /// </exception>
        public FrmConsultaUsuarios(UsuarioController usuarioController)
        {
            InitializeComponent();

            
            this.usuarioController = usuarioController
                ?? throw new ArgumentNullException(nameof(usuarioController));
        }


        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void FrmConsultaUsuarios_Load(object sender, EventArgs e)
        {
            ConfigurarColumnas();
            CargarUsuarios();
        }

        private void ConfigurarColumnas()
        {
            
            dgvUsuarios.AutoGenerateColumns = false;
            dgvUsuarios.Columns.Clear();

            dgvUsuarios.Columns.Add("Id", "ID");
            dgvUsuarios.Columns.Add("Nombre", "Nombre");
            dgvUsuarios.Columns.Add("NombreUsuario", "Usuario");
            dgvUsuarios.Columns.Add("CorreoElectronico", "Correo electrónico");
            dgvUsuarios.Columns.Add("Edad", "Edad");
            dgvUsuarios.Columns.Add("PesoKg", "Peso (kg)");
            dgvUsuarios.Columns.Add("AlturaMetros", "Altura (m)");
            dgvUsuarios.Columns.Add("IMC", "IMC");
            
            dgvUsuarios.Columns["Id"]!.FillWeight = 35;
            dgvUsuarios.Columns["Nombre"]!.FillWeight = 160;
            dgvUsuarios.Columns["NombreUsuario"]!.FillWeight = 120;
            dgvUsuarios.Columns["CorreoElectronico"]!.FillWeight = 200;
            dgvUsuarios.Columns["Edad"]!.FillWeight = 45;
            dgvUsuarios.Columns["PesoKg"]!.FillWeight = 65;
            dgvUsuarios.Columns["AlturaMetros"]!.FillWeight = 65;
            dgvUsuarios.Columns["IMC"]!.FillWeight = 55;
        }

        private void CargarUsuarios(int? idSeleccionar = null)
        {
           
            var usuarios = usuarioController.ObtenerUsuarios();

            dgvUsuarios.Rows.Clear();

            
            foreach (var usuario in usuarios)
            {
                dgvUsuarios.Rows.Add(
                    usuario.Id,
                    usuario.Nombre,
                    usuario.NombreUsuario,
                    usuario.CorreoElectronico!,
                    usuario.Edad,
                    usuario.PesoKg,
                    usuario.AlturaMetros,
                    usuario.IMC
                );
            }

            
            AplicarFiltro();

            if (idSeleccionar.HasValue)
                SeleccionarUsuario(idSeleccionar.Value);
        }

        private void SeleccionarUsuario(int id)
        {
            dgvUsuarios.ClearSelection();

            foreach (DataGridViewRow fila in dgvUsuarios.Rows)
            {
                if (fila.Visible && fila.Cells["Id"].Value is int idFila && idFila == id)
                {
                    dgvUsuarios.CurrentCell = fila.Cells["Nombre"];
                    fila.Selected = true;
                    return;
                }
            }
        }

        private int? ObtenerIdSeleccionado()
        {
            if (dgvUsuarios.SelectedRows.Count == 0)
                return null;

            return dgvUsuarios.SelectedRows[0].Cells["Id"].Value as int?;
        }

        private void btnActualizarUsuario_Click(object sender, EventArgs e)
        {
            int? idSeleccionado = ObtenerIdSeleccionado();

            using var frmActualizar = new FrmActualizarUsuario(
                usuarioController,
                idSeleccionado);

            if (frmActualizar.ShowDialog(this) == DialogResult.OK)
            {
                
                CargarUsuarios(frmActualizar.IdUsuarioActualizado ?? idSeleccionado);
            }
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            AplicarFiltro();
        }

        private void AplicarFiltro()
        {
            
            string busqueda = txtBuscarUsuario.Text.Trim();

           
            foreach (DataGridViewRow fila in dgvUsuarios.Rows)
            {
                string nombre = fila.Cells["Nombre"].Value?.ToString() ?? "";
                string nombreUsuario = fila.Cells["NombreUsuario"].Value?.ToString() ?? "";

                
                bool coincide =
                    nombre.Contains(busqueda, StringComparison.OrdinalIgnoreCase) ||
                    nombreUsuario.Contains(busqueda, StringComparison.OrdinalIgnoreCase);

                
                fila.Visible = coincide;
            }
        }

        private void dgvUsuarios_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void dgvUsuarios_SelectionChanged(object sender, EventArgs e)
        {
            
            if (dgvUsuarios.SelectedRows.Count == 0)
            {
                lblDetalleNombre.Text = "—";
                lblDetalleUsuario.Text = "—";
                lblDetalleCorreo.Text = "—";
                lblDetalleEdad.Text = "—";
                lblDetallePeso.Text = "—";
                lblDetalleAltura.Text = "—";
                lblDetalleIMC.Text = "—";
                return;
            }

            
            DataGridViewRow fila = dgvUsuarios.SelectedRows[0];

            
            lblDetalleNombre.Text = fila.Cells["Nombre"].Value?.ToString() ?? "—";
            lblDetalleUsuario.Text = fila.Cells["NombreUsuario"].Value?.ToString() ?? "—";
            lblDetalleCorreo.Text = fila.Cells["CorreoElectronico"].Value?.ToString() ?? "—";
            lblDetalleEdad.Text = fila.Cells["Edad"].Value?.ToString() ?? "—";
            lblDetallePeso.Text = $"{fila.Cells["PesoKg"].Value} kg";
            lblDetalleAltura.Text = $"{fila.Cells["AlturaMetros"].Value} m";
            lblDetalleIMC.Text = fila.Cells["IMC"].Value?.ToString() ?? "—";
        }
    }
}
