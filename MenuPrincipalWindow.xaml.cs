using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace login
{
    public partial class MenuPrincipalWindow : Window
    {
        private readonly SolidColorBrush _activeBackground = new SolidColorBrush(Color.FromRgb(30, 132, 73));
        private readonly SolidColorBrush _inactiveBackground = new SolidColorBrush(Colors.Transparent);

        private Usuario _usuarioActual; // ✅ Almacenar usuario

        // ✅ Constructor que recibe el usuario
        public MenuPrincipalWindow(Usuario usuario)
        {
            InitializeComponent();
            _usuarioActual = usuario;

            // ✅ Configurar permisos según el rol
            ConfigurarPermisosSegunRol();

            this.Loaded += (s, e) =>
            {
                var workingArea = SystemParameters.WorkArea;
                this.Left = workingArea.Left;
                this.Top = workingArea.Top;
                this.Width = workingArea.Width;
                this.Height = workingArea.Height;
            };

            if (Session.EsSoloLectura)
            {
                BannerSoloLectura.Visibility = Visibility.Visible;
            }

            CargarDashboard();

            Dispatcher.InvokeAsync(() =>
            {
                ResaltarBotonActivo("Dashboard");
            }, DispatcherPriority.Loaded);
        }

        // ✅ Constructor vacío (por compatibilidad)
        public MenuPrincipalWindow() : this(null)
        {
        }

        
        private void ConfigurarPermisosSegunRol()
        {
            // ✅ Si es Visitante O Aprendiz, restringir acceso
            if (_usuarioActual != null && (_usuarioActual.Rol == "Visitante" || _usuarioActual.Rol == "Aprendiz"))
            {
                // Ocultar botón de Usuarios
                var btnUsuarios = FindName("BtnUsuarios") as Button;
                if (btnUsuarios != null)
                {
                    btnUsuarios.Visibility = Visibility.Collapsed;
                }

                // Ocultar botones de acción en todas las vistas
                OcultarBotonesEnVistas();
            }
        }

        // ✅ Ocultar botones de acción en todas las vistas
        private void OcultarBotonesEnVistas()
        {
            // InventarioView
            var inventarioView = FindVisualChildren<InventarioView>(this).FirstOrDefault();
            if (inventarioView != null)
            {
                inventarioView.OcultarBotonesAccion();
            }

            // ProduccionView
            var produccionView = FindVisualChildren<ProduccionView>(this).FirstOrDefault();
            if (produccionView != null)
            {
                produccionView.OcultarBotonesAccion();
            }

            // LotesView
            var lotesView = FindVisualChildren<LotesView>(this).FirstOrDefault();
            if (lotesView != null)
            {
                lotesView.OcultarBotonesAccion();
            }

            // MuertesView
            var muertesView = FindVisualChildren<MuertesView>(this).FirstOrDefault();
            if (muertesView != null)
            {
                muertesView.OcultarBotonesAccion();
            }
        }

        private void BtnDashboard_Click(object sender, RoutedEventArgs e)
        {
            CerrarSubmenus();
            TitleHeader.Text = "🏠 Dashboard";
            CargarDashboard();
            ResaltarBotonActivo("Dashboard");
        }

        private void BtnProduccion_Click(object sender, RoutedEventArgs e)
        {
            CerrarSubmenus();
            TitleHeader.Text = "📊 Producción";
            CargarProduccion();
            ResaltarBotonActivo("Produccion");
        }

        private void BtnLotes_Click(object sender, RoutedEventArgs e)
        {
            CerrarSubmenus();

            if (PanelLotesSubmenu.Visibility == Visibility.Collapsed)
            {
                PanelLotesSubmenu.Visibility = Visibility.Visible;
                RotateLotes.BeginAnimation(RotateTransform.AngleProperty,
                    new DoubleAnimation(180, TimeSpan.FromMilliseconds(200)));
            }
            else
            {
                PanelLotesSubmenu.Visibility = Visibility.Collapsed;
                RotateLotes.BeginAnimation(RotateTransform.AngleProperty,
                    new DoubleAnimation(0, TimeSpan.FromMilliseconds(200)));
            }
        }

        private void BtnLotesLista_Click(object sender, RoutedEventArgs e)
        {
            TitleHeader.Text = "🐣 Lista de Lotes";
            CargarLotes();
            ResaltarBotonActivo("LotesLista");
        }

        private void BtnMuertes_Click(object sender, RoutedEventArgs e)
        {
            TitleHeader.Text = "💀 Muertes";
            CargarMuertes();
            ResaltarBotonActivo("Muertes");
        }

        private void BtnSalud_Click(object sender, RoutedEventArgs e)
        {
            TitleHeader.Text = "💊 Tratamientos";
            CargarSalud();
            ResaltarBotonActivo("Salud");
        }

        private void BtnAlimento_Click(object sender, RoutedEventArgs e)
        {
            CerrarSubmenus();

            if (PanelAlimentoSubmenu.Visibility == Visibility.Collapsed)
            {
                PanelAlimentoSubmenu.Visibility = Visibility.Visible;
                RotateAlimento.BeginAnimation(RotateTransform.AngleProperty,
                    new DoubleAnimation(180, TimeSpan.FromMilliseconds(200)));
            }
            else
            {
                PanelAlimentoSubmenu.Visibility = Visibility.Collapsed;
                RotateAlimento.BeginAnimation(RotateTransform.AngleProperty,
                    new DoubleAnimation(0, TimeSpan.FromMilliseconds(200)));
            }
        }

        private void BtnAlimentosLista_Click(object sender, RoutedEventArgs e)
        {
            TitleHeader.Text = "🍎 Alimentos";
            CargarAlimento();
            ResaltarBotonActivo("AlimentosLista");
        }

        private void BtnInventario_Click(object sender, RoutedEventArgs e)
        {
            TitleHeader.Text = "📦 Inventario";
            CargarInventario();
            ResaltarBotonActivo("Inventario");
        }

        private void BtnUsuarios_Click(object sender, RoutedEventArgs e)
        {
            CerrarSubmenus();
            TitleHeader.Text = "👤 Usuarios";
            CargarUsuarios();
            ResaltarBotonActivo("Usuarios");
        }

        private void BtnCerrarSesion_Click(object sender, RoutedEventArgs e)
        {
            Session.UsuarioActual = null;
            var login = new MainWindow();
            login.Show();
            Close();
        }

        private void CerrarSubmenus()
        {
            PanelLotesSubmenu.Visibility = Visibility.Collapsed;
            PanelAlimentoSubmenu.Visibility = Visibility.Collapsed;

            RotateLotes.BeginAnimation(RotateTransform.AngleProperty,
                new DoubleAnimation(0, TimeSpan.FromMilliseconds(200)));
            RotateAlimento.BeginAnimation(RotateTransform.AngleProperty,
                new DoubleAnimation(0, TimeSpan.FromMilliseconds(200)));
        }

        private void ResaltarBotonActivo(string moduloActivo)
        {
            ResetearTodosLosBotones();

            foreach (var btn in FindVisualChildren<Button>(this))
            {
                if (btn.Tag?.ToString() == moduloActivo)
                {
                    btn.Background = _activeBackground;
                    btn.FontWeight = FontWeights.Bold;
                }
            }
        }

        private void ResetearTodosLosBotones()
        {
            foreach (var btn in FindVisualChildren<Button>(this))
            {
                if (btn.Tag != null)
                {
                    btn.Background = _inactiveBackground;
                    btn.FontWeight = FontWeights.SemiBold;
                }
            }
        }

        private System.Collections.Generic.IEnumerable<T> FindVisualChildren<T>(DependencyObject depObj) where T : DependencyObject
        {
            if (depObj == null) yield break;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(depObj); i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(depObj, i);

                if (child is T t)
                {
                    yield return t;
                }

                foreach (T childOfChild in FindVisualChildren<T>(child))
                {
                    yield return childOfChild;
                }
            }
        }

        private void CargarDashboard()
        {
            ContentArea.Children.Clear();
            ContentArea.Children.Add(new DashboardView());
        }

        private void CargarProduccion()
        {
            ContentArea.Children.Clear();
            ContentArea.Children.Add(new ProduccionView());
        }

        private void CargarLotes()
        {
            ContentArea.Children.Clear();
            ContentArea.Children.Add(new LotesView());
        }

        private void CargarMuertes()
        {
            ContentArea.Children.Clear();
            ContentArea.Children.Add(new MuertesView());
        }

        private void CargarSalud()
        {
            ContentArea.Children.Clear();
            ContentArea.Children.Add(new SaludView());
        }

        private void CargarAlimento()
        {
            ContentArea.Children.Clear();
            ContentArea.Children.Add(new AlimentoView());
        }

        private void CargarInventario()
        {
            ContentArea.Children.Clear();
            ContentArea.Children.Add(new InventarioView());
        }

        private void CargarUsuarios()
        {
            ContentArea.Children.Clear();
            ContentArea.Children.Add(new UsuariosView());
        }

        private void BtnMinimizar_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void BtnMaximizar_Click(object sender, RoutedEventArgs e)
        {
            var workingArea = SystemParameters.WorkArea;

            if (this.Width == workingArea.Width && this.Height == workingArea.Height)
            {
                this.Width = 1200;
                this.Height = 800;
                this.Left = (SystemParameters.PrimaryScreenWidth - this.Width) / 2;
                this.Top = (SystemParameters.PrimaryScreenHeight - this.Height) / 2;
                BtnMaximizar.Content = "❐";
            }
            else
            {
                this.Left = workingArea.Left;
                this.Top = workingArea.Top;
                this.Width = workingArea.Width;
                this.Height = workingArea.Height;
                BtnMaximizar.Content = "❏";
            }
        }

        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void TitleBar_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                this.DragMove();
            }
        }
    }
}