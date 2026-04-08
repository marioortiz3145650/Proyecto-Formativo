using System;
using System.Windows;
using System.Windows.Controls;

namespace login
{
    public partial class EditarUsuarioDialog : Window
    {
        private readonly string? _nombreUsuarioExistente;
        public string? NuevaContrasena { get; private set; }
        public Usuario? UsuarioGuardado { get; private set; }

        public EditarUsuarioDialog(string? nombreUsuarioExistente = null)
        {
            InitializeComponent();
            _nombreUsuarioExistente = nombreUsuarioExistente;

            if (!string.IsNullOrEmpty(_nombreUsuarioExistente))
            {
                Title = "Editar Usuario";
                txtUsuarioTitulo.Text = $"Usuario: {_nombreUsuarioExistente}";
            }
            else
            {
                Title = "Agregar Usuario";
                txtUsuarioTitulo.Text = "Nuevo Usuario";
            }
        }

        private void BtnGuardar_Click(object sender, RoutedEventArgs e)
        {
            // ✅ Validar contraseña
            if (string.IsNullOrWhiteSpace(txtPassword.Password))
            {
                MessageBox.Show("Ingresa una contraseña", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtPassword.Focus();
                return;
            }

            // ✅ Validar confirmación de contraseña
            if (txtPassword.Password != txtConfirmPassword.Password)
            {
                MessageBox.Show("Las contraseñas no coinciden", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtConfirmPassword.Focus();
                return;
            }

            // ✅ Validar longitud mínima
            if (txtPassword.Password.Length < 4)
            {
                MessageBox.Show("La contraseña debe tener al menos 4 caracteres", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtPassword.Focus();
                return;
            }

            try
            {
                if (!string.IsNullOrEmpty(_nombreUsuarioExistente))
                {
                    // ✅ MODO EDICIÓN: Solo actualizar contraseña
                    NuevaContrasena = txtPassword.Password;
                    UsuarioGuardado = null;

                    
                }
                else
                {
                    // ✅ MODO CREACIÓN: Este diálogo no soporta creación completa
                    // Para crear usuarios necesitas un diálogo diferente con todos los campos
                    MessageBox.Show(
                        "⚠️ Este diálogo es solo para cambiar contraseñas.\n\n" +
                        "Para crear un nuevo usuario, necesitas un formulario con:\n" +
                        "• Nombre completo\n" +
                        "• Nombre de usuario\n" +
                        "• Email\n" +
                        "• Rol",
                        "Información",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    DialogResult = false;
                    Close();
                    return;
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}