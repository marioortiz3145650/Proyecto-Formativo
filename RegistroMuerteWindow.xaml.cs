using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace login
{
    public partial class RegistroMuerteWindow : Window
    {
        public MuerteModel? MuerteGuardada { get; private set; }

        public RegistroMuerteWindow()
        {
            InitializeComponent();
            dpFecha.SelectedDate = DateTime.Today;

            // ✅ Cargar lotes ANTES de llenar el ComboBox
            LoteService.CargarTodosLosLotes();
            CargarLotes();

            
        }

        public RegistroMuerteWindow(MuerteModel modelo) : this()
        {
            if (modelo == null) return;

            MuerteGuardada = modelo;

            dpFecha.SelectedDate = modelo.Fecha;
            txtCantidad.Text = modelo.Cantidad > 0 ? modelo.Cantidad.ToString() : "";
            txtCausa.Text = modelo.Causa;

            // Seleccionar lote en ComboBox
            foreach (var item in cbLote.Items)
            {
                if (item is ComboBoxItem cbi && cbi.Tag?.ToString() == modelo.Lote)
                {
                    cbLote.SelectedItem = cbi;
                    break;
                }
            }
        }

        private void CargarLotes()
        {
            cbLote.Items.Clear();
            cbLote.Items.Add(new ComboBoxItem { Content = "Selecciona un lote", IsEnabled = false });

            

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
                    Tag = l.Id.ToString()  // ✅ Usar ID como string
                });

                
            }

            cbLote.SelectedIndex = 0;
        }

        private void BtnRegistrar_Click(object sender, RoutedEventArgs e)
        {
            if (cbLote.SelectedItem == null || cbLote.SelectedIndex <= 0)
            {
                MessageBox.Show("⚠️ Selecciona un lote válido", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(txtCantidad.Text, out int cantidad) || cantidad <= 0)
            {
                MessageBox.Show("Ingrese una cantidad válida mayor a 0", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtCausa.Text))
            {
                MessageBox.Show("Ingrese la causa de muerte", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // ✅ VALIDAR STOCK DE GALLINAS ANTES DE REGISTRAR
                int idLote = int.Parse((cbLote.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "0");
                int gallinasActuales = LoteService.ObtenerTotalGallinasPorLote(idLote);

                if (cantidad > gallinasActuales)
                {
                    MessageBox.Show(
                        $"⚠️ Stock insuficiente de gallinas.\n\n" +
                        $"🐔 Disponibles: {gallinasActuales}\n" +
                        $"💀 Solicitadas: {cantidad}\n\n" +
                        $"Por favor registra menos cantidad o verifica el lote.",
                        "Stock Insuficiente",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                if (MuerteGuardada == null)
                {
                    MuerteGuardada = new MuerteModel();
                }

                MuerteGuardada.Fecha = dpFecha.SelectedDate ?? DateTime.Today;
                MuerteGuardada.Lote = (cbLote.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "";
                MuerteGuardada.Cantidad = cantidad;
                MuerteGuardada.Causa = txtCausa.Text.Trim();

                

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