using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace login
{
    public partial class RegistrarProduccionWindow : Window
    {
        public ProduccionModel? NuevaProduccion { get; private set; }

        public RegistrarProduccionWindow()
        {
            InitializeComponent();
            dpFecha.SelectedDate = DateTime.Today;

            // ✅ Cargar lotes antes de llenar el combo
            LoteService.CargarTodosLosLotes();
            CargarLotes();
        }

        public RegistrarProduccionWindow(ProduccionModel modelo) : this()
        {
            if (modelo == null) return;

            NuevaProduccion = modelo;

            dpFecha.SelectedDate = modelo.Fecha;
            txtJumbo.Text = modelo.Jumbo > 0 ? modelo.Jumbo.ToString() : "";
            txtAAA.Text = modelo.AAA > 0 ? modelo.AAA.ToString() : "";
            txtAA.Text = modelo.AA > 0 ? modelo.AA.ToString() : "";
            txtA.Text = modelo.A > 0 ? modelo.A.ToString() : "";
            txtB.Text = modelo.B > 0 ? modelo.B.ToString() : "";
            txtC.Text = modelo.C > 0 ? modelo.C.ToString() : "";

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

            var lotesActivos = LoteService.Lotes.Where(l => l.Activo).ToList();
            if (!lotesActivos.Any())
            {
                cbLote.Items.Add(new ComboBoxItem { Content = "⚠️ No hay lotes activos", IsEnabled = false });
            }
            else
            {
                cbLote.Items.Add(new ComboBoxItem { Content = "Selecciona un lote", IsEnabled = false });
                foreach (var l in lotesActivos)
                {
                    cbLote.Items.Add(new ComboBoxItem
                    {
                        Content = $"{l.Id} - {l.Galpon}",
                        Tag = l.Id
                    });
                }
            }

            cbLote.SelectedIndex = 0;
        }

        private void BtnRegistrar_Click(object sender, RoutedEventArgs e)
        {
            // ✅ Validar lote
            if (cbLote.SelectedItem == null || cbLote.SelectedIndex <= 0)
            {
                MessageBox.Show("⚠️ Selecciona un lote válido", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // ✅ Parsear cantidades
            int jumbo = string.IsNullOrWhiteSpace(txtJumbo.Text) ? 0 : int.Parse(txtJumbo.Text);
            int aaa = string.IsNullOrWhiteSpace(txtAAA.Text) ? 0 : int.Parse(txtAAA.Text);
            int aa = string.IsNullOrWhiteSpace(txtAA.Text) ? 0 : int.Parse(txtAA.Text);
            int a = string.IsNullOrWhiteSpace(txtA.Text) ? 0 : int.Parse(txtA.Text);
            int b = string.IsNullOrWhiteSpace(txtB.Text) ? 0 : int.Parse(txtB.Text);
            int c = string.IsNullOrWhiteSpace(txtC.Text) ? 0 : int.Parse(txtC.Text);

            // ✅ CALCULAR TOTAL
            int total = jumbo + aaa + aa + a + b + c;

            if (total == 0)
            {
                MessageBox.Show("⚠️ Ingresa al menos un huevo en alguna categoría", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // ✅ Crear/Actualizar objeto
                if (NuevaProduccion == null)
                {
                    NuevaProduccion = new ProduccionModel();
                }

                NuevaProduccion.Fecha = dpFecha.SelectedDate ?? DateTime.Today;
                NuevaProduccion.Lote = (cbLote.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "";
                NuevaProduccion.Jumbo = jumbo;
                NuevaProduccion.AAA = aaa;
                NuevaProduccion.AA = aa;
                NuevaProduccion.A = a;
                NuevaProduccion.B = b;
                NuevaProduccion.C = c;

                // ✅ ESTO ES LO QUE FALTABA - Asignar el total calculado
                NuevaProduccion.TotalHuevos = total;

                

                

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