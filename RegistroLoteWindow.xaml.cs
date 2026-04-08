using System;
using System.Windows;

namespace login
{
    public partial class RegistroLoteWindow : Window
    {
        public LoteModel? LoteGuardado { get; private set; }
        private LoteModel? _loteEditando;
        private int _proximoId = 0;

        public RegistroLoteWindow()
        {
            InitializeComponent();

            // ✅ Modo CREAR - Limpiar campos
            txtGalpon.Text = string.Empty;
            txtTotalGallinas.Text = string.Empty;
            txtEdad.Text = string.Empty;
            txtRaza.Text = string.Empty;
            dpFechaInicio.SelectedDate = DateTime.Today;
            dpFechaFin.SelectedDate = null;
            chkActivo.IsChecked = true;

            // ✅ Mostrar y habilitar campo ID (solo lectura)
            txtId.Visibility = Visibility.Visible;
            lblId.Visibility = Visibility.Visible;
            txtId.IsEnabled = false;  // ✅ Deshabilitado (no editable)
            txtId.Background = System.Windows.Media.Brushes.LightGray;

            // ✅ Obtener y mostrar el PRÓXIMO ID (vista previa)
            _proximoId = LoteService.ObtenerProximoId();
            txtId.Text = $"#{_proximoId}";

            Title = "Agregar Lote";
        }

        // ✅ Modo EDITAR - Cargar datos del lote existente
        public RegistroLoteWindow(LoteModel modelo) : this()
        {
            if (modelo == null) return;

            // ✅ Guardar referencia al lote que se está editando
            _loteEditando = modelo;

            // ✅ Mostrar ID existente (no el próximo)
            txtId.Text = $"#{modelo.Id} (Existente)";
            _proximoId = modelo.Id;  // ✅ Usar ID existente

            // ✅ Cargar TODOS los campos en la UI
            txtGalpon.Text = modelo.Galpon;
            txtTotalGallinas.Text = modelo.TotalGallinas.ToString();
            txtEdad.Text = modelo.EdadInicial.ToString();
            txtRaza.Text = modelo.Raza;
            dpFechaInicio.SelectedDate = modelo.FechaInicio;
            dpFechaFin.SelectedDate = modelo.FechaFin;
            chkActivo.IsChecked = modelo.Activo;

            Title = $"Editar Lote #{modelo.Id}";
        }

        private void BtnAgregar_Click(object sender, RoutedEventArgs e)
        {
            // ✅ Validaciones
            if (string.IsNullOrWhiteSpace(txtGalpon.Text))
            {
                MessageBox.Show("El galpón es obligatorio", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtGalpon.Focus();
                return;
            }

            if (!int.TryParse(txtTotalGallinas.Text, out int totalGallinas) || totalGallinas <= 0)
            {
                MessageBox.Show("Ingrese un total de gallinas válido mayor a 0", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtTotalGallinas.Focus();
                return;
            }

            if (!int.TryParse(txtEdad.Text, out int edadInicial) || edadInicial < 0)
            {
                MessageBox.Show("Ingrese una edad inicial válida", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtEdad.Focus();
                return;
            }

            try
            {
                bool estaActivo = chkActivo.IsChecked == true;

                if (_loteEditando != null)
                {
                    // ✅ MODO EDICIÓN - Actualizar todos los campos
                    _loteEditando.Galpon = txtGalpon.Text.Trim();
                    _loteEditando.TotalGallinas = totalGallinas;
                    _loteEditando.EdadInicial = edadInicial;
                    _loteEditando.Raza = txtRaza.Text.Trim();
                    _loteEditando.FechaInicio = dpFechaInicio.SelectedDate ?? DateTime.Today;
                    _loteEditando.FechaFin = dpFechaFin.SelectedDate;
                    _loteEditando.Activo = estaActivo;

                    LoteGuardado = _loteEditando;

                    
                }
                else
                {
                    // ✅ MODO CREACIÓN - El ID se asigna en la BD
                    LoteGuardado = new LoteModel
                    {
                        Id = 0,  // ✅ La BD asignará el ID real al INSERT
                        Galpon = txtGalpon.Text.Trim(),
                        TotalGallinas = totalGallinas,
                        EdadInicial = edadInicial,
                        Raza = txtRaza.Text.Trim(),
                        FechaInicio = dpFechaInicio.SelectedDate ?? DateTime.Today,
                        FechaFin = dpFechaFin.SelectedDate,
                        Activo = estaActivo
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
            // ✅ Si cancela, NO se guarda nada en la BD
            // ✅ El ID mostrado era solo vista previa
            DialogResult = false;
            Close();
        }
    }
}