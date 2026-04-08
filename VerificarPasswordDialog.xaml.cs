using System;
using System.Windows;

namespace login
{
    public partial class VerificarPasswordDialog : Window
    {
        public bool PasswordVerificada { get; private set; }
        public VerificarPasswordDialog()
        {
            InitializeComponent();
            txtUsuario.Focus();
        }
        private void BtnVerificar_Click(object sender, RoutedEventArgs e)
        {
            // ✅ Limpiar mensaje anterior
            lblMensaje.Text = "";
            lblMensaje.Visibility = Visibility.Collapsed;

            // ✅ Validar campos
            if (string.IsNullOrWhiteSpace(txtUsuario.Text))
            {
                lblMensaje.Text = "⚠️ Ingresa el usuario administrador";
                lblMensaje.Visibility = Visibility.Visible;
                txtUsuario.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtPassword.Password))
            {
                lblMensaje.Text = "⚠️ Ingresa la contraseña";
                lblMensaje.Visibility = Visibility.Visible;
                txtPassword.Focus();
                return;
            }

            try
            {
                // ✅ Validar credenciales de administrador
                var admin = UsuarioService.ValidarLogin(txtUsuario.Text.Trim(), txtPassword.Password);

                if (admin == null)
                {
                    lblMensaje.Text = "❌ Usuario o contraseña incorrectos";
                    lblMensaje.Visibility = Visibility.Visible;
                    txtPassword.Password = "";
                    txtPassword.Focus();
                    return;
                }

                // ✅ Verificar que sea administrador
                if (admin.Rol != "Administrador")
                {
                    lblMensaje.Text = "❌ Este usuario no tiene permisos de administrador";
                    lblMensaje.Visibility = Visibility.Visible;
                    txtPassword.Password = "";
                    txtPassword.Focus();
                    return;
                }

                

                PasswordVerificada = true;
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                lblMensaje.Text = $"❌ Error: {ex.Message}";
                lblMensaje.Visibility = Visibility.Visible;
            }
        }
        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            PasswordVerificada = false;
            DialogResult = false;
            Close();
        }
        protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                BtnVerificar_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }
    }
}