using System;
using System.Windows;

namespace login
{
    public partial class AgregarAlimentoDialog : Window
    {
        private Alimento? alimentoEditando;
        public Alimento? AlimentoCreado { get; private set; }

        public AgregarAlimentoDialog()
        {
            InitializeComponent();
            txtCantidad.Text = string.Empty;
            txtPrecio.Text = string.Empty;
        }

        // EDITAR - Carga los datos del alimento existente
        public AgregarAlimentoDialog(Alimento model) : this()
        {
            alimentoEditando = model;

            txtNombre.Text = model.Nombre;
            txtCantidad.Text = model.CantidadKg.ToString();

            // Calcular precio total = precio por kg × cantidad
            double precioTotal = model.PrecioKg * model.CantidadKg;
            txtPrecio.Text = precioTotal.ToString("0.00");
        }

        private void BtnGuardar_Click(object sender, RoutedEventArgs e)
        {
            // Validación: Nombre obligatorio
            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                MessageBox.Show("El nombre es obligatorio.", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtNombre.Focus();
                return;
            }

            // Validación: Cantidad numérica > 0
            if (!double.TryParse(txtCantidad.Text, out double cantidad) || cantidad <= 0)
            {
                MessageBox.Show("Ingrese una cantidad válida mayor a 0.", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtCantidad.Focus();
                return;
            }

            // Validación: Precio Total numérico >= 0
            if (!double.TryParse(txtPrecio.Text, out double precioTotal) || precioTotal < 0)
            {
                MessageBox.Show("Ingrese un precio total válido.", "Validación",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtPrecio.Focus();
                return;
            }

            // ✅ Calcular precio por kg automáticamente
            double precioPorKg = cantidad > 0 ? precioTotal / cantidad : 0;

            try
            {
                if (alimentoEditando == null)
                {
                    // ✅ NUEVO - Guardar en PostgreSQL
                    var nuevoAlimento = new Alimento
                    {
                        Nombre = txtNombre.Text.Trim(),
                        CantidadKg = cantidad,
                        PrecioKg = Math.Round(precioPorKg, 2),
                        Fecha = DateTime.Today
                    };

                    // ✅ Guardar en PostgreSQL
                    AlimentoService.GuardarAlimento(nuevoAlimento);

                    AlimentoCreado = nuevoAlimento;
                }
                else
                {
                    // ✅ EDITAR - Actualizar en PostgreSQL
                    alimentoEditando.Nombre = txtNombre.Text.Trim();
                    alimentoEditando.CantidadKg = cantidad;
                    alimentoEditando.PrecioKg = Math.Round(precioPorKg, 2);

                    // ✅ Guardar cambios en PostgreSQL
                    AlimentoService.GuardarAlimento(alimentoEditando);

                    AlimentoCreado = alimentoEditando;
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"❌ Error al guardar: {ex.Message}",
                    "Error de Base de Datos",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}