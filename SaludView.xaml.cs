using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace login
{
    public partial class SaludView : UserControl
    {
        public SaludView()
        {
            InitializeComponent();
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
                

                // ✅ Cargar desde PostgreSQL
                TratamientoService.CargarTratamientos();

                

                // ✅ Vincular DataGrid
                dgSalud.ItemsSource = TratamientoService.Tratamientos;

                // ✅ Actualizar tarjetas con estadísticas reales
                ActualizarTarjetas();

                // ✅ Cargar próximos tratamientos (solo pendientes)
                CargarProximosTratamientos();

                // ✅ Cargar estado por galpón
                CargarEstadoPorGalpon();

                // ✅ Mostrar/ocultar mensaje sin registros
                txtSinRegistros.Visibility = TratamientoService.Tratamientos.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;

                
            }
            catch (Exception ex)
            {
                

                MessageBox.Show(
                    $"❌ Error al cargar tratamientos: {ex.Message}\n\n" +
                    $"Detalles: {ex.InnerException?.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void ActualizarTarjetas()
        {
            try
            {
                var stats = TratamientoService.ObtenerEstadisticas();

                txtTotalTratamientos.Text = stats.total.ToString();
                txtAplicados.Text = stats.aplicados.ToString();
                txtPendientes.Text = stats.pendientes.ToString();

                
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"⚠️ Error en estadísticas: {ex.Message}");
            }
        }

        private void CargarProximosTratamientos()
        {
            try
            {
                lstProximosTratamientos.Children.Clear();

                // ✅ Obtener pendientes desde PostgreSQL
                var pendientes = TratamientoService.ObtenerPendientesProximos(5);

                if (!pendientes.Any())
                {
                    txtSinProximos.Visibility = Visibility.Visible;
                    return;
                }

                txtSinProximos.Visibility = Visibility.Collapsed;

                foreach (var t in pendientes)
                {
                    var border = new Border
                    {
                        BorderThickness = new Thickness(0, 0, 0, 1),
                        BorderBrush = new SolidColorBrush(Color.FromRgb(229, 231, 235)),
                        Padding = new Thickness(12),
                        Margin = new Thickness(0, 0, 0, 8)
                    };

                    var grid = new Grid();
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var stackInfo = new StackPanel();
                    stackInfo.Children.Add(new TextBlock
                    {
                        Text = t.Nombre,
                        FontWeight = FontWeights.SemiBold,
                        FontSize = 14,
                        Foreground = Brushes.DarkGray
                    });
                    stackInfo.Children.Add(new TextBlock
                    {
                        Text = $"📅 {t.Fecha:dd/MM/yyyy} - {t.Galpon}",
                        FontSize = 12,
                        Foreground = Brushes.Gray,
                        Margin = new Thickness(0, 4, 0, 0)
                    });

                    // ✅ Mostrar descripción si existe
                    if (!string.IsNullOrEmpty(t.Descripcion))
                    {
                        stackInfo.Children.Add(new TextBlock
                        {
                            Text = t.Descripcion,
                            FontSize = 11,
                            Foreground = Brushes.Gray,
                            Margin = new Thickness(0, 2, 0, 0),
                            TextWrapping = TextWrapping.Wrap
                        });
                    }

                    var stackEstado = new StackPanel();
                    stackEstado.HorizontalAlignment = HorizontalAlignment.Right;
                    stackEstado.Children.Add(new TextBlock
                    {
                        Text = "⏳ Pendiente",
                        FontWeight = FontWeights.SemiBold,
                        FontSize = 13,
                        Foreground = Brushes.Orange
                    });

                    Grid.SetColumn(stackInfo, 0);
                    Grid.SetColumn(stackEstado, 1);

                    grid.Children.Add(stackInfo);
                    grid.Children.Add(stackEstado);

                    border.Child = grid;
                    lstProximosTratamientos.Children.Add(border);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"⚠️ Error en próximos tratamientos: {ex.Message}");
            }
        }

        private void CargarEstadoPorGalpon()
        {
            try
            {
                // ✅ Agrupar por galpón desde la colección cargada
                var estadoPorGalpon = TratamientoService.Tratamientos
                    .GroupBy(t => t.Galpon)
                    .Select(g => new
                    {
                        Galpon = g.Key,
                        Total = g.Count(),
                        Aplicados = g.Count(t => t.Estado == "Aplicado"),
                        Pendientes = g.Count(t => t.Estado == "Pendiente")
                    })
                    .OrderBy(x => x.Galpon)
                    .ToList();

                
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"⚠️ Error en estado por galpón: {ex.Message}");
            }
        }

        private void BtnRegistrar_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new RegistrarTratamientoDialog();
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true && dialog.NuevoTratamiento != null)
            {
                try
                {
                    

                    // ✅ Guardar en PostgreSQL
                    TratamientoService.GuardarTratamiento(dialog.NuevoTratamiento);

                    // ✅ Recargar vista
                    CargarVista();

                    MessageBox.Show("✅ Tratamiento registrado correctamente", "Éxito",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                   
                    MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEditar_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is Tratamiento tratamiento)
            {
                var dialog = new RegistrarTratamientoDialog(tratamiento);
                dialog.Owner = Window.GetWindow(this);

                if (dialog.ShowDialog() == true && dialog.NuevoTratamiento != null)
                {
                    try
                    {
                        

                        // ✅ Actualizar en PostgreSQL
                        TratamientoService.GuardarTratamiento(dialog.NuevoTratamiento);

                        // ✅ Recargar vista
                        CargarVista();

                        MessageBox.Show("✅ Tratamiento actualizado correctamente", "Éxito",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        
                        MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private void BtnEliminar_Click(object sender, RoutedEventArgs e)
        {
            if (!Session.PuedeEliminar)
            {
                MessageBox.Show("⚠️ Los usuarios con rol Aprendiz no tienen permisos para eliminar registros. Esta función es exclusiva del Administrador.",
                                "Acceso Denegado", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if ((sender as Button)?.DataContext is Tratamiento tratamiento)
            {
                var r = MessageBox.Show(
                    $"¿Eliminar el tratamiento \"{tratamiento.Nombre}\"?",
                    "Confirmar",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (r == MessageBoxResult.Yes)
                {
                    try
                    {
                        // ✅ Eliminar de PostgreSQL
                        TratamientoService.EliminarTratamiento(tratamiento.Id);

                        // ✅ Recargar vista
                        CargarVista();

                        MessageBox.Show("✅ Tratamiento eliminado correctamente", "Éxito",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        public void OcultarBotonesAccion()
        {
            // Ocultar botones de la UI en caso de usuario solo lectura
        }
    }
}