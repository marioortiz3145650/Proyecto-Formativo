using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace login
{
    public partial class RegistrarTratamientoDialog : Window
    {
        private Tratamiento? _tratamientoEditando;
        public Tratamiento? NuevoTratamiento { get; private set; }

        public RegistrarTratamientoDialog()
        {
            InitializeComponent();
            FechaPicker.SelectedDate = DateTime.Now;

            // ✅ Cargar lotes ANTES de llenar el ComboBox
            LoteService.CargarTodosLosLotes();
            CargarLotes();

            
        }

        // ✅ Constructor para editar
        public RegistrarTratamientoDialog(Tratamiento tratamiento) : this()
        {
            if (tratamiento == null) return;

            // ✅ Guardar referencia al tratamiento que se está editando
            _tratamientoEditando = tratamiento;

            FechaPicker.SelectedDate = tratamiento.Fecha;
            TratamientoText.Text = tratamiento.Nombre;

            // Seleccionar lote
            foreach (ComboBoxItem item in cbLote.Items)
            {
                if (item.Tag?.ToString() == tratamiento.Lote ||
                    item.Content?.ToString()?.Contains(tratamiento.Lote) == true)
                {
                    cbLote.SelectedItem = item;
                    break;
                }
            }

            // Seleccionar estado
            foreach (ComboBoxItem item in EstadoCombo.Items)
            {
                if (item.Content?.ToString() == tratamiento.Estado)
                {
                    EstadoCombo.SelectedItem = item;
                    break;
                }
            }
        }

        private void CargarLotes()
        {
            cbLote.Items.Clear();
            cbLote.Items.Add(new ComboBoxItem
            {
                Content = "Selecciona un lote",
                IsEnabled = false
            });

            

            // ✅ Cargar SOLO lotes ACTIVOS
            var lotesActivos = LoteService.Lotes.Where(x => x.Activo).ToList();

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
                    Content = $"{l.Id} - {l.Galpon}",  // ✅ Mostrar ID primero
                    Tag = l.Galpon  // ✅ Usar Galpon como identificador
                });

                
            }

            cbLote.SelectedIndex = 0;
        }

        private void Registrar_Click(object sender, RoutedEventArgs e)
        {
            // Validar lote
            if (!(cbLote.SelectedItem is ComboBoxItem sel) || sel.Tag == null)
            {
                MessageBox.Show("Selecciona un lote válido.", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Validar tratamiento
            if (string.IsNullOrEmpty(TratamientoText.Text.Trim()))
            {
                MessageBox.Show("Ingresa el nombre del tratamiento.", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Validar fecha
            if (FechaPicker.SelectedDate == null)
            {
                MessageBox.Show("Selecciona una fecha.", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (_tratamientoEditando != null)
                {
                    // ✅ MODO EDICIÓN: Actualizar el objeto existente
                    _tratamientoEditando.Fecha = FechaPicker.SelectedDate.Value;
                    _tratamientoEditando.Lote = sel.Tag.ToString() ?? "";
                    _tratamientoEditando.Galpon = sel.Tag.ToString() ?? "";
                    _tratamientoEditando.Nombre = TratamientoText.Text.Trim();
                    _tratamientoEditando.Estado = (EstadoCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Pendiente";

                    NuevoTratamiento = _tratamientoEditando;

                    
                }
                else
                {
                    // ✅ MODO CREACIÓN
                    NuevoTratamiento = new Tratamiento
                    {
                        Id = 0,
                        Fecha = FechaPicker.SelectedDate.Value,
                        Lote = sel.Tag.ToString() ?? "",
                        Galpon = sel.Tag.ToString() ?? "",
                        Nombre = TratamientoText.Text.Trim(),
                        Estado = (EstadoCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Pendiente"
                    };

                }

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