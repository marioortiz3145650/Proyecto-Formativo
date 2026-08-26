using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace login
{
    public partial class AlimentoView : UserControl
    {
        private readonly ObservableCollection<Alimento> listaAlimentos = new();
        private readonly ObservableCollection<ConsumoModel> listaConsumos = new();
        private readonly ObservableCollection<ConsumoModel> listaConsumosFiltrada = new(); // ✅ NUEVA: Para filtros

        private enum ModoFiltro { Dia, Mes, Ano }
        private ModoFiltro modoActual = ModoFiltro.Dia;
        private int mesSeleccionado = DateTime.Now.Month;
        private int anoSeleccionado = DateTime.Now.Year;

        public AlimentoView()
        {
            InitializeComponent();

            // ✅ Vincular DataGrids
            dgAlimentos.ItemsSource = listaAlimentos;
            dgConsumos.ItemsSource = listaConsumosFiltrada; // ✅ Usar lista filtrada

            // ✅ Cargar cuando el control esté listo
            Loaded += (s, e) => CargarVista();

            // ✅ Ocultar botones si es visitante
            if (Session.EsSoloLectura)
            {
                BtnAgregarAlimento.Visibility = Visibility.Collapsed;
                BtnRegistrarConsumo.Visibility = Visibility.Collapsed;
            }
        }

        private void CargarVista()
        {
            try
            {
                

                // ✅ Cargar alimentos desde SQLite
                AlimentoService.CargarAlimentos();
                ActualizarColeccion(listaAlimentos, AlimentoService.Alimentos);

                // ✅ Cargar consumos desde SQLite
                ConsumoService.CargarConsumos();
                ActualizarColeccion(listaConsumos, ConsumoService.Consumos);

                

                // ✅ Mostrar panel de alimentos por defecto
                MostrarPanelAlimentos();

                // ✅ Actualizar tarjetas
                ActualizarTarjetas();

                // ✅ Aplicar filtro actual
                AplicarFiltroActual();

                
            }
            catch (Exception ex)
            {
                
                MessageBox.Show($"❌ Error al cargar: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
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

        // ✅ Mostrar panel de alimentos
        private void MostrarPanelAlimentos()
        {
            PanelAlimentos.Visibility = Visibility.Visible;
            PanelConsumos.Visibility = Visibility.Collapsed;

            btnAlimentos.Style = (Style)FindResource("ActiveNavButtonStyle");
            btnConsumos.Style = (Style)FindResource("NavButtonStyle");

            txtNoAlimentos.Visibility = listaAlimentos.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        // ✅ Mostrar panel de consumos
        private void MostrarPanelConsumos()
        {
            PanelAlimentos.Visibility = Visibility.Collapsed;
            PanelConsumos.Visibility = Visibility.Visible;

            btnAlimentos.Style = (Style)FindResource("NavButtonStyle");
            btnConsumos.Style = (Style)FindResource("ActiveNavButtonStyle");

            txtNoConsumos.Visibility = listaConsumosFiltrada.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        // ✅ Actualizar tarjetas informativas
        private void ActualizarTarjetas()
        {
            txtTotalAlimentos.Text = listaAlimentos.Count.ToString();
            txtTotalConsumos.Text = listaConsumos.Count.ToString();

            var totalKg = listaConsumos.Sum(c => c.CantidadKg);
            txtTotalKg.Text = $"{totalKg:0.00} Kg";
        }

        // ========== BOTONES DE NAVEGACIÓN ==========
        private void BtnVerAlimentos_Click(object sender, RoutedEventArgs e) { MostrarPanelAlimentos(); AplicarFiltroActual(); }
        private void BtnVerConsumos_Click(object sender, RoutedEventArgs e) { MostrarPanelConsumos(); AplicarFiltroActual(); }

        // ========== BOTONES DE FILTRO ==========

        private void BtnDia_Click(object sender, RoutedEventArgs e)
        {
            modoActual = ModoFiltro.Dia;
            ActualizarEstilosFiltro(btnDia, btnMes, btnAno);
            PanelFiltrosContainer.Visibility = Visibility.Collapsed;
            AplicarFiltroDia();
        }

        private void BtnMes_Click(object sender, RoutedEventArgs e)
        {
            modoActual = ModoFiltro.Mes;
            ActualizarEstilosFiltro(btnMes, btnDia, btnAno);
            PanelFiltrosContainer.Visibility = Visibility.Visible;
            CrearComboBoxMeses();
            AplicarFiltroMes(mesSeleccionado);
        }

        private void BtnAno_Click(object sender, RoutedEventArgs e)
        {
            modoActual = ModoFiltro.Ano;
            ActualizarEstilosFiltro(btnAno, btnDia, btnMes);
            PanelFiltrosContainer.Visibility = Visibility.Visible;
            CrearComboBoxAnios();
            AplicarFiltroAno(anoSeleccionado);
        }

        private void ActualizarEstilosFiltro(Button activo, Button inactivo1, Button inactivo2)
        {
            if (FindResource("ActiveFilterButtonStyle") is Style activeStyle &&
                FindResource("FilterButtonStyle") is Style inactiveStyle)
            {
                activo.Style = activeStyle;
                inactivo1.Style = inactiveStyle;
                inactivo2.Style = inactiveStyle;
            }
        }

        private void CrearComboBoxMeses()
        {
            PanelFiltros.Children.Clear();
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
            PanelFiltros.Children.Clear();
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
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(204, 204, 204)),
                BorderThickness = new Thickness(1)
            };

            // ✅ Obtener años únicos de los consumos cargados
            var years = listaConsumos.Select(x => x.Fecha.Year).Distinct().OrderBy(y => y).ToList();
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

        // ✅ FILTRO DÍA - CORREGIDO
        private void AplicarFiltroDia()
        {
            var hoy = DateTime.Today;
            var items = listaConsumos.Where(x => x.Fecha.Date == hoy).OrderByDescending(x => x.Fecha).ToList();

            

            ActualizarFiltrada(items);
        }

        // ✅ FILTRO MES - CORREGIDO
        private void AplicarFiltroMes(int mes)
        {
            // ✅ Filtrar por mes Y año seleccionado (no siempre DateTime.Now.Year)
            var items = listaConsumos
                .Where(x => x.Fecha.Month == mes && x.Fecha.Year == anoSeleccionado)
                .OrderByDescending(x => x.Fecha)
                .ToList();

            

            ActualizarFiltrada(items);
        }

        // ✅ FILTRO AÑO - CORREGIDO
        private void AplicarFiltroAno(int ano)
        {
            var items = listaConsumos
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

        // ✅ ACTUALIZAR FILTRADA - CORREGIDO (sin flicker)
        private void ActualizarFiltrada(List<ConsumoModel> items)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                // ✅ NO establecer ItemsSource a null (causa flicker)
                // ✅ Solo actualizar la colección filtrada
                listaConsumosFiltrada.Clear();

                foreach (var item in items)
                {
                    listaConsumosFiltrada.Add(item);
                }

                // ✅ Actualizar mensaje de "sin registros"
                txtNoConsumos.Visibility = listaConsumosFiltrada.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

                // ✅ Actualizar tarjetas
                ActualizarTarjetas();

                
            });
        }

        // ========== BOTONES PRINCIPALES ==========

        private void BtnAgregarAlimento_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new AgregarAlimentoDialog();
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true && dialog.AlimentoCreado != null)
            {
                try
                {
                    CargarVista();
                    MessageBox.Show("✅ Alimento registrado correctamente", "Éxito",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnRegistrarConsumo_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new RegistrarConsumoDialog();
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true && dialog.ConsumoCreado != null)
            {
                try
                {
                    

                    // ✅ 1. Guardar el registro de consumo
                    ConsumoService.GuardarConsumo(dialog.ConsumoCreado);

                    // ✅ 2. ACTUALIZAR STOCK en alimentos
                    AlimentoService.ActualizarStock(dialog.ConsumoCreado.Alimento, dialog.ConsumoCreado.CantidadKg);

                    // ✅ 3. Recargar lista COMPLETA de consumos
                    ConsumoService.CargarConsumos();
                    ActualizarColeccion(listaConsumos, ConsumoService.Consumos);

                    // ✅ 4. Recargar alimentos
                    AlimentoService.CargarAlimentos();
                    ActualizarColeccion(listaAlimentos, AlimentoService.Alimentos);

                    // ✅ 5. Aplicar filtro actual (actualiza lista filtrada)
                    AplicarFiltroActual();

                    // ✅ 6. Actualizar tarjetas
                    ActualizarTarjetas();

                    // ✅ 7. Mostrar mensaje con stock restante
                    var stockRestante = AlimentoService.ObtenerStockActual(dialog.ConsumoCreado.Alimento);
                    MessageBox.Show(
                        $"✅ Consumo registrado correctamente\n\n" +
                        $"📦 Stock restante de {dialog.ConsumoCreado.Alimento}: {stockRestante:N1} kg",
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

        // ========== BOTONES DE ALIMENTOS ==========

        private void BtnEditarAlimento_Click(object sender, RoutedEventArgs e)
        {
            var alimento = (sender as Button)?.DataContext as Alimento;
            if (alimento == null) return;

            var dialog = new AgregarAlimentoDialog(alimento);
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true && dialog.AlimentoCreado != null)
            {
                try
                {
                    CargarVista();
                    MessageBox.Show("✅ Alimento actualizado correctamente", "Éxito",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEliminarAlimento_Click(object sender, RoutedEventArgs e)
        {
            if (!Session.PuedeEliminar)
            {
                MessageBox.Show("⚠️ Los usuarios con rol Aprendiz no tienen permisos para eliminar registros. Esta función es exclusiva del Administrador.",
                                "Acceso Denegado", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var alimento = (sender as Button)?.DataContext as Alimento;
            if (alimento == null) return;

            var r = MessageBox.Show($"¿Eliminar el alimento \"{alimento.Nombre}\"?", "Confirmar",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (r == MessageBoxResult.Yes)
            {
                try
                {
                    AlimentoService.EliminarAlimento(alimento.Id);
                    CargarVista();
                    MessageBox.Show("✅ Alimento eliminado correctamente", "Éxito",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // ========== BOTONES DE CONSUMOS ==========

        private void BtnEditarConsumo_Click(object sender, RoutedEventArgs e)
        {
            var consumo = (sender as Button)?.DataContext as ConsumoModel;
            if (consumo == null) return;

            var dialog = new RegistrarConsumoDialog(consumo);
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true && dialog.ConsumoCreado != null)
            {
                try
                {
                    double diferencia = dialog.ConsumoCreado.CantidadKg - consumo.CantidadKg;

                    

                    // ✅ 1. Actualizar el consumo
                    ConsumoService.GuardarConsumo(dialog.ConsumoCreado);

                    // ✅ 2. Ajustar stock si cambió la cantidad
                    if (diferencia != 0)
                    {
                        if (diferencia > 0)
                        {
                            AlimentoService.ActualizarStock(dialog.ConsumoCreado.Alimento, diferencia);
                            
                        }
                        else
                        {
                            AlimentoService.ActualizarStock(dialog.ConsumoCreado.Alimento, diferencia);
                            
                        }
                    }

                    // ✅ 3. Recargar lista COMPLETA de consumos
                    ConsumoService.CargarConsumos();
                    ActualizarColeccion(listaConsumos, ConsumoService.Consumos);

                    // ✅ 4. Recargar alimentos
                    AlimentoService.CargarAlimentos();
                    ActualizarColeccion(listaAlimentos, AlimentoService.Alimentos);

                    // ✅ 5. Aplicar filtro actual
                    AplicarFiltroActual();

                    // ✅ 6. Actualizar tarjetas
                    ActualizarTarjetas();

                    // ✅ 7. Mostrar stock actual
                    var stockActual = AlimentoService.ObtenerStockActual(dialog.ConsumoCreado.Alimento);
                    MessageBox.Show(
                        $"✅ Consumo actualizado correctamente\n\n" +
                        $"📦 Stock actual de {dialog.ConsumoCreado.Alimento}: {stockActual:N1} kg",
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

        private void BtnEliminarConsumo_Click(object sender, RoutedEventArgs e)
        {
            if (!Session.PuedeEliminar)
            {
                MessageBox.Show("⚠️ Los usuarios con rol Aprendiz no tienen permisos para eliminar registros. Esta función es exclusiva del Administrador.",
                                "Acceso Denegado", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var consumo = (sender as Button)?.DataContext as ConsumoModel;
            if (consumo == null) return;

            var r = MessageBox.Show(
                $"¿Eliminar este consumo de {consumo.CantidadKg} kg de {consumo.Alimento}?\n\n" +
                "📦 El stock será devuelto al inventario.",
                "Confirmar",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (r == MessageBoxResult.Yes)
            {
                try
                {
                    // ✅ 1. Devolver stock
                    AlimentoService.ActualizarStock(consumo.Alimento, -consumo.CantidadKg);
                    

                    // ✅ 2. Eliminar consumo
                    ConsumoService.EliminarConsumo(consumo.Id);

                    // ✅ 3. Recargar lista COMPLETA de consumos
                    ConsumoService.CargarConsumos();
                    ActualizarColeccion(listaConsumos, ConsumoService.Consumos);

                    // ✅ 4. Recargar alimentos
                    AlimentoService.CargarAlimentos();
                    ActualizarColeccion(listaAlimentos, AlimentoService.Alimentos);

                    // ✅ 5. Aplicar filtro actual
                    AplicarFiltroActual();

                    // ✅ 6. Actualizar tarjetas
                    ActualizarTarjetas();

                    // ✅ 7. Mostrar stock actual
                    var stockActual = AlimentoService.ObtenerStockActual(consumo.Alimento);
                    MessageBox.Show(
                        $"✅ Consumo eliminado y stock devuelto\n\n" +
                        $"📦 Stock actual de {consumo.Alimento}: {stockActual:N1} kg",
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

        public void OcultarBotonesAccion()
        {
            if (BtnAgregarAlimento != null) BtnAgregarAlimento.Visibility = Visibility.Collapsed;
            if (BtnRegistrarConsumo != null) BtnRegistrarConsumo.Visibility = Visibility.Collapsed;
        }
    }
}