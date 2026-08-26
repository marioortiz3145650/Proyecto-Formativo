using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace login
{
    public partial class MuertesView : UserControl
    {
        private readonly DashboardService service = new();

        // ✅ Colecciones que mantienen el binding con el DataGrid
        private readonly ObservableCollection<MuerteModel> listaCompleta = new();
        private readonly ObservableCollection<MuerteModel> listaFiltrada = new();

        private enum ModoFiltro { Dia, Mes, Ano }
        private ModoFiltro modoActual = ModoFiltro.Dia;

        public MuertesView()
        {
            InitializeComponent();

            // ✅ Vincular ANTES de cargar datos
            dgMuertes.ItemsSource = listaFiltrada;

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
                

                // ✅ Cargar desde SQLite
                MuerteService.CargarMuertes();

                // ✅ Actualizar colección manteniendo referencia
                ActualizarColeccion(listaCompleta, MuerteService.Muertes);

                AplicarFiltroActual();

               
            }
            catch (Exception ex)
            {
                
                MessageBox.Show(
                    $"❌ Error al cargar muertes: {ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ---------- Botones ----------

        private void BtnRegistrarMuerte_Click(object sender, RoutedEventArgs e)
        {
            var w = new RegistroMuerteWindow();
            w.Owner = Window.GetWindow(this);

            if (w.ShowDialog() == true && w.MuerteGuardada != null)
            {
                try
                {
                    

                    // ✅ 1. Guardar el registro de muerte
                    MuerteService.GuardarMuerte(w.MuerteGuardada);

                    // ✅ 2. DESCONTAR gallinas del lote seleccionado
                    int idLote = string.IsNullOrEmpty(w.MuerteGuardada.Lote) ? 0 : int.Parse(w.MuerteGuardada.Lote);
                    LoteService.DescontarGallinas(idLote, w.MuerteGuardada.Cantidad);

                    // ✅ 3. Recargar muertes (NO hay colección de lotes aquí)
                    MuerteService.CargarMuertes();
                    ActualizarColeccion(listaCompleta, MuerteService.Muertes);

                    // ✅ 4. Actualizar tarjetas
                    AplicarFiltroActual();
                    ActualizarTarjetas();

                    // ✅ 5. Mostrar total actualizado
                    int gallinasRestantes = LoteService.ObtenerTotalGallinasPorLote(idLote);
                    MessageBox.Show(
                        $"✅ Muerte registrada correctamente\n\n" +
                        $"💀 Cantidad: {w.MuerteGuardada.Cantidad}\n" +
                        $"🐔 Gallinas restantes en el lote: {gallinasRestantes}",
                        "Éxito",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    
                    MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEditarMuerte_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is not MuerteModel modelo) return;

            var w = new RegistroMuerteWindow(modelo);
            w.Owner = Window.GetWindow(this);

            if (w.ShowDialog() == true && w.MuerteGuardada != null)
            {
                try
                {
                    // ✅ Calcular diferencia
                    int diferencia = w.MuerteGuardada.Cantidad - modelo.Cantidad;

                    

                    // ✅ 1. Actualizar muerte
                    MuerteService.GuardarMuerte(w.MuerteGuardada);

                    // ✅ 2. Ajustar gallinas si cambió la cantidad
                    if (diferencia != 0)
                    {
                        int idLote = string.IsNullOrEmpty(w.MuerteGuardada.Lote) ? 0 : int.Parse(w.MuerteGuardada.Lote);

                        if (diferencia > 0)
                        {
                            // ✅ Se aumentó → Descontar más gallinas
                            LoteService.DescontarGallinas(idLote, diferencia);
                            ;
                        }
                        else
                        {
                            // ✅ Se disminuyó → Devolver gallinas
                            LoteService.AgregarGallinas(idLote, Math.Abs(diferencia));
                            
                        }
                    }

                    // ✅ 3. Recargar muertes
                    MuerteService.CargarMuertes();
                    ActualizarColeccion(listaCompleta, MuerteService.Muertes);

                    // ✅ 4. Actualizar tarjetas
                    AplicarFiltroActual();
                    ActualizarTarjetas();

                    MessageBox.Show("✅ Muerte actualizada correctamente", "Éxito",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    
                    MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEliminarMuerte_Click(object sender, RoutedEventArgs e)
        {
            if (!Session.PuedeEliminar)
            {
                MessageBox.Show("⚠️ Los usuarios con rol Aprendiz no tienen permisos para eliminar registros. Esta función es exclusiva del Administrador.",
                                "Acceso Denegado", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if ((sender as Button)?.DataContext is not MuerteModel modelo) return;

            var r = MessageBox.Show(
                $"¿Eliminar esta muerte de {modelo.Cantidad} gallinas?\n\n" +
                "🐔 El total de gallinas del lote será restaurado.",
                "Confirmar Eliminación",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (r == MessageBoxResult.Yes)
            {
                try
                {
                    // ✅ 1. DEVOLVER gallinas ANTES de eliminar
                    int idLote = string.IsNullOrEmpty(modelo.Lote) ? 0 : int.Parse(modelo.Lote);
                    LoteService.AgregarGallinas(idLote, modelo.Cantidad);
                    

                    // ✅ 2. Eliminar muerte
                    MuerteService.EliminarMuerte(modelo.Id);

                    // ✅ 3. Recargar muertes
                    MuerteService.CargarMuertes();
                    ActualizarColeccion(listaCompleta, MuerteService.Muertes);

                    // ✅ 4. Actualizar tarjetas
                    AplicarFiltroActual();
                    ActualizarTarjetas();

                    MessageBox.Show("✅ Muerte eliminada y gallinas restauradas", "Éxito",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    
                    MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // ---------- Filtros ----------

        private void BtnDia_Click(object sender, RoutedEventArgs e)
        {
            modoActual = ModoFiltro.Dia;

            Application.Current.Dispatcher.Invoke(() =>
            {
                btnDia.Style = (Style)FindResource("ActiveFilterButtonStyle");
                btnMes.Style = (Style)FindResource("FilterButtonStyle");
                btnAno.Style = (Style)FindResource("FilterButtonStyle");
            });

            PanelFiltrosContainer.Visibility = Visibility.Collapsed;
            PanelFiltros.Children.Clear();

            txtTituloTabla.Text = "📋 Muertes del Día";
            AplicarFiltroDia();
        }

        private void BtnMes_Click(object sender, RoutedEventArgs e)
        {
            modoActual = ModoFiltro.Mes;

            Application.Current.Dispatcher.Invoke(() =>
            {
                btnDia.Style = (Style)FindResource("FilterButtonStyle");
                btnMes.Style = (Style)FindResource("ActiveFilterButtonStyle");
                btnAno.Style = (Style)FindResource("FilterButtonStyle");
            });

            PanelFiltrosContainer.Visibility = Visibility.Visible;
            PanelFiltros.Children.Clear();

            var cb = new ComboBox
            {
                Width = 200,
                Height = 38,
                FontSize = 14,
                FontWeight = System.Windows.FontWeights.Medium,
                Background = System.Windows.Media.Brushes.White,
                BorderBrush = System.Windows.Media.Brushes.Green,
                BorderThickness = new Thickness(2)
            };

            for (int m = 1; m <= 12; m++)
            {
                var mesName = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(m);
                var mesNameCapitalizado = char.ToUpper(mesName[0]) + mesName.Substring(1).ToLower();

                cb.Items.Add(new ComboBoxItem
                {
                    Content = mesNameCapitalizado,
                    Tag = m,
                    FontSize = 14
                });
            }

            cb.SelectionChanged += (s, ev) =>
            {
                if (cb.SelectedItem is ComboBoxItem it && it.Tag is int mes)
                {
                    var selectedMesName = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(mes);
                    AplicarFiltroMes(mes);
                    txtTituloTabla.Text = $"📋 Muertes de {selectedMesName}";
                }
            };

            PanelFiltros.Children.Add(new TextBlock
            {
                Text = "📅 Seleccionar mes:",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0),
                FontWeight = System.Windows.FontWeights.SemiBold,
                Foreground = System.Windows.Media.Brushes.Gray
            });
            PanelFiltros.Children.Add(cb);

            txtTituloTabla.Text = "📋 Muertes del Mes";
        }

        private void BtnAno_Click(object sender, RoutedEventArgs e)
        {
            modoActual = ModoFiltro.Ano;

            Application.Current.Dispatcher.Invoke(() =>
            {
                btnDia.Style = (Style)FindResource("FilterButtonStyle");
                btnMes.Style = (Style)FindResource("FilterButtonStyle");
                btnAno.Style = (Style)FindResource("ActiveFilterButtonStyle");
            });

            PanelFiltrosContainer.Visibility = Visibility.Visible;
            PanelFiltros.Children.Clear();

            var years = listaCompleta.Select(x => x.Fecha.Year).Distinct().OrderBy(y => y).ToList();
            if (!years.Any()) years = new List<int> { DateTime.Now.Year };

            var cb = new ComboBox
            {
                Width = 200,
                Height = 38,
                FontSize = 14,
                FontWeight = System.Windows.FontWeights.Medium,
                Background = System.Windows.Media.Brushes.White,
                BorderBrush = System.Windows.Media.Brushes.Green,
                BorderThickness = new Thickness(2)
            };

            foreach (var y in years)
            {
                cb.Items.Add(new ComboBoxItem
                {
                    Content = y.ToString(),
                    Tag = y,
                    FontSize = 14
                });
            }

            cb.SelectionChanged += (s, ev) =>
            {
                if (cb.SelectedItem is ComboBoxItem it && it.Tag is int year)
                {
                    AplicarFiltroAno(year);
                    txtTituloTabla.Text = $"📋 Muertes del Año {year}";
                }
            };

            PanelFiltros.Children.Add(new TextBlock
            {
                Text = "📅 Seleccionar año:",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0),
                FontWeight = System.Windows.FontWeights.SemiBold,
                Foreground = System.Windows.Media.Brushes.Gray
            });
            PanelFiltros.Children.Add(cb);

            txtTituloTabla.Text = "📋 Muertes del Año";
        }

        private void AplicarFiltroDia()
        {
            var hoy = DateTime.Today;
            var items = listaCompleta.Where(x => x.Fecha.Date == hoy).OrderBy(x => x.Fecha).ToList();
            ActualizarFiltrada(items);
        }

        private void AplicarFiltroMes(int mes)
        {
            var items = listaCompleta.Where(x => x.Fecha.Month == mes && x.Fecha.Year == DateTime.Now.Year)
                                     .OrderBy(x => x.Fecha).ToList();
            ActualizarFiltrada(items);
        }

        private void AplicarFiltroAno(int ano)
        {
            var items = listaCompleta.Where(x => x.Fecha.Year == ano).OrderBy(x => x.Fecha).ToList();
            ActualizarFiltrada(items);
        }

        private void AplicarFiltroActual()
        {
            if (modoActual == ModoFiltro.Dia) AplicarFiltroDia();
            else if (modoActual == ModoFiltro.Mes)
            {
                if (PanelFiltros.Children.OfType<ComboBox>().FirstOrDefault() is ComboBox cb &&
                    cb.SelectedItem is ComboBoxItem it && it.Tag is int mes)
                    AplicarFiltroMes(mes);
            }
            else if (modoActual == ModoFiltro.Ano)
            {
                if (PanelFiltros.Children.OfType<ComboBox>().FirstOrDefault() is ComboBox cb &&
                    cb.SelectedItem is ComboBoxItem it && it.Tag is int year)
                    AplicarFiltroAno(year);
            }
        }

        private void ActualizarFiltrada(List<MuerteModel> items)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ActualizarColeccion(listaFiltrada, items);

                dgMuertes.ItemsSource = null;
                dgMuertes.ItemsSource = listaFiltrada;

                txtNoRecords.Visibility = listaFiltrada.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

                ActualizarTarjetas();
            });
        }

        private void ActualizarTarjetas()
        {
            var datos = listaFiltrada.ToList();
            txtTotalMuertes.Text = datos.Sum(x => x.Cantidad).ToString();
            txtTasaMortalidad.Text = service.ObtenerTasaMortalidad().ToString("0.00") + " %";

            if (datos.Any())
            {
                var diasConRegistros = datos.Select(x => x.Fecha.Date).Distinct().Count();
                if (diasConRegistros > 0)
                {
                    var promedio = (double)datos.Sum(x => x.Cantidad) / diasConRegistros;
                    txtPromedioDiario.Text = promedio.ToString("0.0");
                }
                else
                {
                    txtPromedioDiario.Text = "0";
                }
            }
            else
            {
                txtPromedioDiario.Text = "0";
            }
        }
        public void OcultarBotonesAccion()
        {
            if (BtnRegistrarMuerte != null)
                BtnRegistrarMuerte.Visibility = Visibility.Collapsed;

        

            var btnEditar = FindName("BtnEditarMuerte") as System.Windows.Controls.Button;
            if (btnEditar != null)
                btnEditar.Visibility = Visibility.Collapsed;

            var btnEliminar = FindName("BtnEliminarMuerte") as System.Windows.Controls.Button;
            if (btnEliminar != null)
                btnEliminar.Visibility = Visibility.Collapsed;
        }
    }
}