using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace login
{
    public partial class LotesView : UserControl
    {
        private readonly ObservableCollection<LoteModel> lotes = new();
        private readonly DashboardService dashboardService = new();

        public LotesView()
        {
            InitializeComponent();
            panelLotes.ItemsSource = lotes;
            Loaded += (s, e) => CargarVista();
            
        }

        // ✅ Método auxiliar: Actualiza colección manteniendo referencia
        private void ActualizarColeccion<T>(ObservableCollection<T> destino, IEnumerable<T> origen)
        {
            if (destino == null || origen == null) return;

            Application.Current.Dispatcher.Invoke(() =>
            {
                destino.Clear();
                foreach (var item in origen)
                    destino.Add(item);
            });
        }

        private void CargarVista()
        {
            try
            {
                

                // ✅ Cargar TODOS los lotes (ya ordenados por ID en el servicio)
                LoteService.CargarTodosLosLotes();


                ActualizarColeccion(lotes, LoteService.Lotes);
                ActualizarEstadisticas();

                
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ActualizarEstadisticas()
        {
            txtGalponesActivos.Text = lotes.Count(l => l.Activo).ToString();
            txtTotalGallinas.Text = lotes.Where(l => l.Activo).Sum(l => l.TotalGallinas).ToString("N0");
            txtLotesInactivos.Text = lotes.Count(l => !l.Activo).ToString();
            txtProduccionHoy.Text = dashboardService.ObtenerProduccionHoy().ToString("N0");

            if (panelNoLotes != null)
            {
                panelNoLotes.Visibility = lotes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void BtnAgregarLote_Click(object sender, RoutedEventArgs e)
        {
            var w = new RegistroLoteWindow();
            w.Owner = Window.GetWindow(this);

            if (w.ShowDialog() == true && w.LoteGuardado != null)
            {
                try
                {
                    

                    
                    LoteService.GuardarLote(w.LoteGuardado);

                    

                    // ✅ RECARGAR TODOS (activos e inactivos)
                    LoteService.CargarTodosLosLotes();
                    ActualizarColeccion(lotes, LoteService.Lotes);

                    ActualizarEstadisticas();

                    
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEditarLote_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is not LoteModel modelo) return;

            var w = new RegistroLoteWindow(modelo);
            w.Owner = Window.GetWindow(this);

            if (w.ShowDialog() == true && w.LoteGuardado != null)
            {
                try
                {
                    LoteService.GuardarLote(w.LoteGuardado);

                    // ✅ RECARGAR TODOS
                    LoteService.CargarTodosLosLotes();
                    ActualizarColeccion(lotes, LoteService.Lotes);

                    ActualizarEstadisticas();

                    MessageBox.Show("✅ Lote actualizado correctamente", "Éxito",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEliminarLote_Click(object sender, RoutedEventArgs e)
        {
            if (!Session.PuedeEliminar)
            {
                MessageBox.Show("⚠️ Los usuarios con rol Aprendiz no tienen permisos para eliminar registros. Esta función es exclusiva del Administrador.",
                                "Acceso Denegado", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if ((sender as Button)?.DataContext is not LoteModel modelo) return;

           
            

            // ✅ Segundo paso: Verificar contraseña de administrador
            var dialog = new VerificarPasswordDialog();
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true && dialog.PasswordVerificada)
            {
                try
                {
                    

                    // ✅ Eliminar de PostgreSQL
                    LoteService.EliminarLotePermanentemente(modelo.Id);

                    // ✅ RECARGAR TODOS
                    LoteService.CargarTodosLosLotes();
                    ActualizarColeccion(lotes, LoteService.Lotes);

                    ActualizarEstadisticas();

                    MessageBox.Show("✅ Lote eliminado correctamente", "Éxito",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Error al eliminar: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            
        }

        private void ToggleActivo_Click(object sender, RoutedEventArgs e)
        {
            if (sender is ToggleButton toggle && toggle.DataContext is LoteModel lote)
            {
                try
                {
                    bool nuevoEstado = toggle.IsChecked == true;

                    

                    LoteService.ActualizarEstadoLote(lote.Id, nuevoEstado);

                    // ✅ Actualizar objeto en memoria
                    lote.Activo = nuevoEstado;

                    // ✅ Forzar refresh del item específico
                    int index = lotes.IndexOf(lote);
                    if (index >= 0)
                    {
                        lotes.RemoveAt(index);
                        lotes.Insert(index, lote);
                    }

                    ActualizarEstadisticas();

                    
                }
                catch (Exception ex)
                {
                    toggle.IsChecked = !toggle.IsChecked;
                    MessageBox.Show($"❌ Error: {ex.Message}", "Error");
                    
                }
            }
        }
        public void OcultarBotonesAccion()
        {
            // ✅ Buscar recursivamente en el árbol visual
            var btnAgregar = FindVisualChild<System.Windows.Controls.Button>(this, "BtnAgregarLote");
            if (btnAgregar != null)
                btnAgregar.Visibility = Visibility.Collapsed;

            var btnEditar = FindVisualChild<System.Windows.Controls.Button>(this, "BtnEditarLote");
            if (btnEditar != null)
                btnEditar.Visibility = Visibility.Collapsed;

            var btnEliminar = FindVisualChild<System.Windows.Controls.Button>(this, "BtnEliminarLote");
            if (btnEliminar != null)
                btnEliminar.Visibility = Visibility.Collapsed;
        }

        // ✅ Método auxiliar para encontrar controles por nombre
        private T FindVisualChild<T>(DependencyObject parent, string name) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child is T control && control.GetValue(System.Windows.FrameworkElement.NameProperty) as string == name)
                {
                    return control;
                }

                var childOfChild = FindVisualChild<T>(child, name);
                if (childOfChild != null)
                {
                    return childOfChild;
                }
            }
            return null;
        }
    }
}