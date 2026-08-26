using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace login
{
    public partial class MainWindow : Window
    {
        private bool mostrando = false;

        public MainWindow()
        {
            InitializeComponent();
            txtUsuario.Focus();

            lblMensaje.Visibility = Visibility.Visible;
            lblMensaje.Opacity = 1;

            this.Loaded += (s, e) =>
            {
                var workingArea = SystemParameters.WorkArea;
                this.Left = workingArea.Left;
                this.Top = workingArea.Top;
                this.Width = workingArea.Width;
                this.Height = workingArea.Height;
            };

            // ✅ Vincular eventos para controlar la visibilidad del watermark de la contraseña
            txtPassword.PasswordChanged += (s, e) => ActualizarWatermarkPassword();
            txtPasswordVisible.TextChanged += (s, e) => ActualizarWatermarkPassword();
        }

        private void ActualizarWatermarkPassword()
        {
            if (watermarkPassword != null)
            {
                watermarkPassword.Visibility = (txtPassword.Password.Length > 0 || txtPasswordVisible.Text.Length > 0)
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }
        }

        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                lblMensaje.Text = "";
                lblMensaje.Visibility = Visibility.Visible;

                string usuario = txtUsuario.Text.Trim();

                string password = "";
                if (mostrando)
                {
                    password = txtPasswordVisible.Text;
                }
                else
                {
                    password = txtPassword.Password;
                }

                if (string.IsNullOrWhiteSpace(usuario))
                {
                    lblMensaje.Text = "⚠️ Ingresa tu usuario";
                    lblMensaje.Visibility = Visibility.Visible;
                    lblMensaje.Foreground = Brushes.Red;
                    txtUsuario.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(password))
                {
                    lblMensaje.Text = "⚠️ Ingresa tu contraseña";
                    lblMensaje.Visibility = Visibility.Visible;
                    lblMensaje.Foreground = Brushes.Red;
                    if (mostrando)
                        txtPasswordVisible.Focus();
                    else
                        txtPassword.Focus();
                    return;
                }

                // ✅ Autenticar usuario
                var user = UsuarioService.ValidarLogin(usuario, password);

                if (user == null)
                {
                    lblMensaje.Text = "❌ Usuario o contraseña incorrectos";
                    lblMensaje.Visibility = Visibility.Visible;
                    lblMensaje.Foreground = Brushes.Red;
                    lblMensaje.Opacity = 1;

                    txtPassword.Password = "";
                    if (mostrando)
                        txtPasswordVisible.Text = "";

                    if (mostrando)
                    {
                        txtPasswordVisible.Focus();
                        txtPasswordVisible.SelectAll();
                    }
                    else
                    {
                        txtPassword.Focus();
                        txtPassword.SelectAll();
                    }

                    return;
                }

                // ✅ Guardar usuario y rol en sesión
                Session.UsuarioActual = user;

                // ✅ Pasar el rol al MenuPrincipalWindow
                var menu = new MenuPrincipalWindow(user); // ✅ Enviar usuario completo
                menu.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                lblMensaje.Text = $"❌ Error: {ex.Message}";
                lblMensaje.Visibility = Visibility.Visible;
                lblMensaje.Foreground = Brushes.Red;
            }
        }

        private void btnMostrar_Click(object sender, RoutedEventArgs e)
        {
            mostrando = !mostrando;

            if (mostrando)
            {
                string password = txtPassword.Password;
                txtPasswordVisible.Text = password;
                txtPasswordVisible.Visibility = Visibility.Visible;
                txtPassword.Visibility = Visibility.Collapsed;
                txtPasswordVisible.Focus();
                txtPasswordVisible.SelectAll();
            }
            else
            {
                string password = txtPasswordVisible.Text;
                txtPassword.Password = password;
                txtPassword.Visibility = Visibility.Visible;
                txtPasswordVisible.Visibility = Visibility.Collapsed;
                txtPassword.Focus();
            }
        }

        protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                btnLogin_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        // ✅ Ventana sin bordes arrastrable
        private void Window_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                this.DragMove();
            }
        }

        // ✅ Control de ventana: Minimizar
        private void btnMinimizar_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        // ✅ Control de ventana: Cerrar
        private void btnCerrar_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        // ✅ Ingreso como Visitante (Modo de lectura)
        private void btnVisitante_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var visitorUser = new Usuario
                {
                    Id = 0,
                    Nombre = "Visitante",
                    NombreUsuario = "visitante",
                    Rol = "Visitante",
                    Email = "visitante@layinghens.com",
                    Fecha = DateTime.Now
                };

                Session.UsuarioActual = visitorUser;

                var menu = new MenuPrincipalWindow(visitorUser);
                menu.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                lblMensaje.Text = $"❌ Error: {ex.Message}";
                lblMensaje.Visibility = Visibility.Visible;
                lblMensaje.Foreground = Brushes.Red;
            }
        }
    }
}