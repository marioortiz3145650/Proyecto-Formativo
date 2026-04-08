using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace login
{
    public partial class RegistrarConsumoDialog : Window
    {
        private ObservableCollection<Alimento> alimentos;
        public ConsumoModel? ConsumoCreado { get; private set; }

        // ✅ Constructor para CREAR nuevo consumo
        public RegistrarConsumoDialog()
        {
            InitializeComponent();
            dpFecha.SelectedDate = DateTime.Now;

            // ✅ Cargar lotes ANTES de llenar el combo
            LoteService.CargarTodosLosLotes();

            LoadLotesIntoCombo();
            LoadAlimentosIntoCombo();

            
        }

        // ✅ Constructor para EDITAR consumo existente
        public RegistrarConsumoDialog(ConsumoModel consumoEditar) : this()
        {
            dpFecha.SelectedDate = consumoEditar.Fecha;
            txtCantidad.Text = consumoEditar.CantidadKg.ToString();

            // Seleccionar alimento
            foreach (ComboBoxItem item in cbAlimento.Items)
            {
                if (item.Tag?.ToString() == consumoEditar.Alimento)
                {
                    cbAlimento.SelectedItem = item;
                    break;
                }
            }

            // Seleccionar lote
            foreach (ComboBoxItem item in cbLote.Items)
            {
                if (item.Content?.ToString() == consumoEditar.Lote)
                {
                    cbLote.SelectedItem = item;
                    break;
                }
            }
        }

        private void LoadLotesIntoCombo()
        {
            cbLote.Items.Clear();
            cbLote.Items.Add(new ComboBoxItem
            {
                Content = "Selecciona un lote",
                IsEnabled = false
            });

            // ✅ Cargar SOLO lotes ACTIVOS
            var lotesActivos = LoteService.Lotes.Where(l => l.Activo).ToList();

            

            if (!lotesActivos.Any())
            {
                cbLote.Items.Add(new ComboBoxItem
                {
                    Content = "⚠️ No hay lotes activos",
                    IsEnabled = false
                });
                cbLote.SelectedIndex = 0;
                return;
            }

            foreach (var l in lotesActivos)
            {
                cbLote.Items.Add(new ComboBoxItem
                {
                    Content = $"{l.Id} - {l.Galpon}",
                    Tag = l.Id
                });

                
            }

            cbLote.SelectedIndex = 0;
        }

        private void LoadAlimentosIntoCombo()
        {
            cbAlimento.Items.Clear();

            // ✅ Cargar alimentos desde AlimentoService
            var alimentosConStock = AlimentoService.Alimentos.Where(a => a.CantidadKg > 0).ToList();

            

            if (!alimentosConStock.Any())
            {
                cbAlimento.Items.Add(new ComboBoxItem
                {
                    Content = "⚠️ No hay alimentos disponibles",
                    IsEnabled = false
                });
                cbAlimento.SelectedIndex = 0;
                return;
            }

            cbAlimento.Items.Add(new ComboBoxItem
            {
                Content = "Selecciona un alimento",
                IsEnabled = false
            });

            foreach (var a in alimentosConStock)
            {
                cbAlimento.Items.Add(new ComboBoxItem
                {
                    Content = $"{a.Nombre} (Stock: {a.CantidadKg:N1} Kg)",
                    Tag = a.Nombre
                });
            }

            cbAlimento.SelectedIndex = 0;
        }

        private void BtnRegistrar_Click(object sender, RoutedEventArgs e)
        {
            // ✅ Validar cantidad
            if (!double.TryParse(txtCantidad.Text, out double cantidad) || cantidad <= 0)
            {
                MessageBox.Show("Ingrese una cantidad válida mayor a 0.", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // ✅ Validar lote
            if (cbLote.SelectedItem == null ||
                (cbLote.SelectedItem is ComboBoxItem loteItem && !loteItem.IsEnabled))
            {
                MessageBox.Show("Selecciona un lote", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // ✅ Validar alimento
            if (cbAlimento.SelectedItem == null)
            {
                MessageBox.Show("⚠️ No hay alimentos disponibles en el inventario.",
                    "Sin Stock", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (cbAlimento.SelectedItem is ComboBoxItem alimentoItem && !alimentoItem.IsEnabled)
            {
                MessageBox.Show("Selecciona un tipo de alimento", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // ✅ Obtener nombre del alimento
            string nombreAlimento = "";
            if (cbAlimento.SelectedItem is ComboBoxItem selectedItem && selectedItem.Tag != null)
            {
                nombreAlimento = selectedItem.Tag.ToString();
            }

            // ✅ Buscar alimento para validar stock
            var alimentoSeleccionado = AlimentoService.Alimentos.FirstOrDefault(a => a.Nombre == nombreAlimento);

            if (alimentoSeleccionado == null)
            {
                MessageBox.Show("⚠️ El alimento seleccionado no existe en el inventario.",
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // ✅ VALIDAR STOCK SUFICIENTE
            if (cantidad > alimentoSeleccionado.CantidadKg)
            {
                MessageBox.Show(
                    $"⚠️ Stock insuficiente.\n\n" +
                    $"📦 Disponible: {alimentoSeleccionado.CantidadKg:N1} kg\n" +
                    $"📋 Solicitado: {cantidad:N1} kg\n\n" +
                    $"Por favor registra menos cantidad o agrega más alimento al inventario.",
                    "Stock Insuficiente", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // ✅ Crear registro de consumo
                ConsumoCreado = new ConsumoModel
                {
                    Fecha = dpFecha.SelectedDate ?? DateTime.Now,
                    Lote = (cbLote.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "",
                    Alimento = nombreAlimento,
                    CantidadKg = cantidad
                };

                

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error al preparar consumo:\n{ex.Message}",
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}