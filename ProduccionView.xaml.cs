using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace login
{
    public partial class ProduccionView : UserControl
    {
        // ✅ Colecciones que mantienen el binding con el DataGrid
        private readonly ObservableCollection<ProduccionModel> listaCompleta = new();
        private readonly ObservableCollection<ProduccionModel> listaFiltrada = new();

        private enum ModoFiltro { Dia, Mes, Ano }
        private ModoFiltro modoActual = ModoFiltro.Dia;

        private int mesSeleccionado = DateTime.Now.Month;
        private int anoSeleccionado = DateTime.Now.Year;

        public ProduccionView()
        {
            InitializeComponent();

            // ✅ Vincular ANTES de cargar datos
            miDataGrid.ItemsSource = listaFiltrada;

            // ✅ Cargar cuando el control esté listo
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
                ProduccionService.CargarProduccion();

                // ✅ Actualizar colección manteniendo referencia
                ActualizarColeccion(listaCompleta, ProduccionService.Produccion);

                AplicarFiltroActual();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"❌ Error al cargar producción: {ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void BtnRegistrarProduccion_Click(object sender, RoutedEventArgs e)
        {
            var w = new RegistrarProduccionWindow();
            w.Owner = Window.GetWindow(this);
            bool? ok = w.ShowDialog();

            if (ok == true && w.NuevaProduccion != null)
            {
                try
                {
                    // ✅ Guardar en PostgreSQL (el Id se asigna automáticamente)
                    ProduccionService.GuardarProduccion(w.NuevaProduccion);

                    // ✅ Recargar desde PostgreSQL
                    ProduccionService.CargarProduccion();
                    ActualizarColeccion(listaCompleta, ProduccionService.Produccion);

                    AplicarFiltroActual();

                    MessageBox.Show("✅ Producción registrada correctamente", "Éxito",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnDia_Click(object sender, RoutedEventArgs e)
        {
            modoActual = ModoFiltro.Dia;
            ActualizarEstilosFiltro(BtnDiaSegment, BtnMesSegment, BtnAnoSegment);
            txtTituloTabla.Text = "📊 Producción del Día";
            PanelFiltros.Children.Clear();
            AplicarFiltroDia();
        }

        private void BtnMes_Click(object sender, RoutedEventArgs e)
        {
            modoActual = ModoFiltro.Mes;
            ActualizarEstilosFiltro(BtnMesSegment, BtnDiaSegment, BtnAnoSegment);
            txtTituloTabla.Text = "📊 Producción del Mes";
            PanelFiltros.Children.Clear();
            CrearComboBoxMeses();
            AplicarFiltroMes(mesSeleccionado);
        }

        private void BtnAno_Click(object sender, RoutedEventArgs e)
        {
            modoActual = ModoFiltro.Ano;
            ActualizarEstilosFiltro(BtnAnoSegment, BtnDiaSegment, BtnMesSegment);
            txtTituloTabla.Text = "📊 Producción del Año";
            PanelFiltros.Children.Clear();
            CrearComboBoxAnios();
            AplicarFiltroAno(anoSeleccionado);
        }

        private void ActualizarEstilosFiltro(Button activo, Button inactivo1, Button inactivo2)
        {
            if (FindResource("SegmentButtonActiveStyle") is Style activeStyle &&
                FindResource("SegmentButtonStyle") is Style inactiveStyle)
            {
                activo.Style = activeStyle;
                inactivo1.Style = inactiveStyle;
                inactivo2.Style = inactiveStyle;
            }
        }

        private void CrearComboBoxMeses()
        {
            PanelFiltros.Children.Add(new TextBlock
            {
                Text = "Mes:",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 5, 0),
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(85, 85, 85))
            });

            var cb = new ComboBox
            {
                Width = 180,
                Margin = new Thickness(10, 0, 10, 0),
                FontSize = 14,
                Padding = new Thickness(12, 8, 12, 8),
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(204, 204, 204)),
                BorderThickness = new Thickness(1)
            };

            string[] nombresMeses = {
                "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio",
                "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"
            };

            for (int m = 0; m < 12; m++)
            {
                var item = new ComboBoxItem { Content = nombresMeses[m], Tag = m + 1 };
                cb.Items.Add(item);
                if (m + 1 == mesSeleccionado) cb.SelectedItem = item;
            }

            cb.SelectionChanged += (s, ev) =>
            {
                if (cb.SelectedItem is ComboBoxItem item && item.Tag is int mes)
                {
                    mesSeleccionado = mes;
                    AplicarFiltroMes(mes);
                }
            };

            PanelFiltros.Children.Add(cb);
        }

        private void CrearComboBoxAnios()
        {
            PanelFiltros.Children.Add(new TextBlock
            {
                Text = "Año:",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 5, 0),
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(85, 85, 85))
            });

            var cb = new ComboBox
            {
                Width = 180,
                Margin = new Thickness(10, 0, 10, 0),
                FontSize = 14,
                Padding = new Thickness(12, 8, 12, 8),
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(204, 204, 204)),
                BorderThickness = new Thickness(1)
            };

            var years = listaCompleta.Select(x => x.Fecha.Year).Distinct().OrderBy(y => y).ToList();
            if (!years.Any()) years.Add(DateTime.Now.Year);

            foreach (var y in years)
            {
                var item = new ComboBoxItem { Content = y.ToString(), Tag = y };
                cb.Items.Add(item);
                if (y == anoSeleccionado) cb.SelectedItem = item;
            }

            cb.SelectionChanged += (s, ev) =>
            {
                if (cb.SelectedItem is ComboBoxItem item && item.Tag is int year)
                {
                    anoSeleccionado = year;
                    AplicarFiltroAno(year);
                }
            };

            PanelFiltros.Children.Add(cb);
        }

        private void AplicarFiltroDia()
        {
            var hoy = DateTime.Today;
            var items = listaCompleta.Where(x => x.Fecha.Date == hoy).OrderByDescending(x => x.Fecha).ToList();
            ActualizarFiltrada(items);
        }

        private void AplicarFiltroMes(int mes)
        {
            var items = listaCompleta
                .Where(x => x.Fecha.Month == mes && x.Fecha.Year == DateTime.Now.Year)
                .OrderByDescending(x => x.Fecha)
                .ToList();
            ActualizarFiltrada(items);
        }

        private void AplicarFiltroAno(int ano)
        {
            var items = listaCompleta
                .Where(x => x.Fecha.Year == ano)
                .OrderByDescending(x => x.Fecha)
                .ToList();
            ActualizarFiltrada(items);
        }

        private void AplicarFiltroActual()
        {
            if (modoActual == ModoFiltro.Dia)
                AplicarFiltroDia();
            else if (modoActual == ModoFiltro.Mes)
                AplicarFiltroMes(mesSeleccionado);
            else if (modoActual == ModoFiltro.Ano)
                AplicarFiltroAno(anoSeleccionado);
        }

        private void ActualizarFiltrada(List<ProduccionModel> items)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ActualizarColeccion(listaFiltrada, items);

                miDataGrid.ItemsSource = null;
                miDataGrid.ItemsSource = listaFiltrada;

                txtNoRecords.Visibility = listaFiltrada.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                ActualizarTarjetas();
            });
        }

        private void ActualizarTarjetas()
        {
            var datos = listaFiltrada.ToList();
            txtTJumbo.Text = datos.Sum(x => x.Jumbo).ToString();
            txtTAAA.Text = datos.Sum(x => x.AAA).ToString();
            txtTAA.Text = datos.Sum(x => x.AA).ToString();
            txtTA.Text = datos.Sum(x => x.A).ToString();
            txtTB.Text = datos.Sum(x => x.B).ToString();
            txtTC.Text = datos.Sum(x => x.C).ToString();
        }

        private void BtnEditar_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is ProduccionModel model)
            {
                var w = new RegistrarProduccionWindow(model);
                w.Owner = Window.GetWindow(this);
                bool? res = w.ShowDialog();

                if (res == true && w.NuevaProduccion != null)
                {
                    try
                    {
                        // ✅ Actualizar en PostgreSQL
                        ProduccionService.GuardarProduccion(w.NuevaProduccion);

                        // ✅ Recargar
                        ProduccionService.CargarProduccion();
                        ActualizarColeccion(listaCompleta, ProduccionService.Produccion);

                        AplicarFiltroActual();

                        MessageBox.Show("✅ Producción actualizada correctamente", "Éxito",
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

        private void BtnClasificarIA_Click(object sender, RoutedEventArgs e)
        {
            var w = new ClasificarIAWindow();
            w.Owner = Window.GetWindow(this);
            w.ShowDialog();

            // ✅ Recargar desde PostgreSQL después de IA
            ProduccionService.CargarProduccion();
            ActualizarColeccion(listaCompleta, ProduccionService.Produccion);
            AplicarFiltroActual();
        }

        private void BtnEliminar_Click(object sender, RoutedEventArgs e)
        {
            if (!Session.PuedeEliminar)
            {
                MessageBox.Show("⚠️ Los usuarios con rol Aprendiz no tienen permisos para eliminar registros. Esta función es exclusiva del Administrador.",
                                "Acceso Denegado", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if ((sender as Button)?.DataContext is ProduccionModel model)
            {
                var r = MessageBox.Show("¿Eliminar este registro?", "Confirmar",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (r == MessageBoxResult.Yes)
                {
                    try
                    {
                        // ✅ Eliminar de MySql
                        ProduccionService.EliminarProduccion(model.Id);

                        // ✅ Recargar
                        ProduccionService.CargarProduccion();
                        ActualizarColeccion(listaCompleta, ProduccionService.Produccion);

                        AplicarFiltroActual();

                        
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
            if (BtnAgregar != null)
                BtnAgregar.Visibility = Visibility.Collapsed;

            if (BtnAgregarP != null)
                BtnAgregarP.Visibility = Visibility.Collapsed;

            var btnEditar = FindName("BtnEditar") as System.Windows.Controls.Button;
            if (btnEditar != null)
                btnEditar.Visibility = Visibility.Collapsed;

            var btnEliminar = FindName("BtnEliminar") as System.Windows.Controls.Button;
            if (btnEliminar != null)
                btnEliminar.Visibility = Visibility.Collapsed;
        }
    }
}