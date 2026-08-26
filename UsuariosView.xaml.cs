using System;
using System.Windows;
using System.Windows.Controls;

namespace login
{
    public partial class UsuariosView : UserControl
    {
        public UsuariosView()
        {
            InitializeComponent();
            Loaded += (s, e) => CargarVista();
        }

        private void CargarVista()
        {
            try
            {
                

                // ✅ Cargar desde PostgreSQL
                UsuarioService.CargarUsuarios();

                // ✅ Vincular DataGrid
                dgUsuarios.ItemsSource = UsuarioService.Usuarios;

                
            }
            catch (Exception ex)
            {
                
                MessageBox.Show(
                    $"❌ Error al cargar usuarios:\n{ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void BtnAgregarUsuario_Click(object sender, RoutedEventArgs e)
        {
            if (!Session.EsAdministrador)
            {
                MessageBox.Show("⚠️ El módulo de gestión de usuarios es exclusivo para el Administrador.",
                                "Acceso Denegado", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new EditarUsuarioDialog(); // ✅ Modo creación (sin nombre de usuario)
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true && dialog.UsuarioGuardado != null)
            {
                try
                {
                    // ✅ Verificar si el nombre de usuario ya existe
                    if (UsuarioService.ExisteNombreUsuario(dialog.UsuarioGuardado.NombreUsuario))
                    {
                        MessageBox.Show(
                            $"❌ El nombre de usuario '{dialog.UsuarioGuardado.NombreUsuario}' ya existe.\n\n" +
                            "Por favor elige otro nombre de usuario.",
                            "Usuario Duplicado",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    // ✅ Guardar en PostgreSQL
                    UsuarioService.GuardarUsuario(dialog.UsuarioGuardado);

                    // ✅ Recargar vista
                    CargarVista();

                    MessageBox.Show("✅ Usuario registrado correctamente", "Éxito",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void EditarUsuario_Click(object sender, RoutedEventArgs e)
        {
            if (!Session.EsAdministrador)
            {
                MessageBox.Show("⚠️ El módulo de gestión de usuarios es exclusivo para el Administrador.",
                                "Acceso Denegado", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var usuario = (sender as Button)?.DataContext as Usuario;
            if (usuario == null) return;

            // ✅ Usar diálogo personalizado con el nombre de usuario existente
            var dialog = new EditarUsuarioDialog(usuario.NombreUsuario);
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.NuevaContrasena))
            {
                try
                {
                    // ✅ Actualizar contraseña en PostgreSQL
                    UsuarioService.ActualizarPassword(usuario.NombreUsuario, dialog.NuevaContrasena);

                    // ✅ Actualizar en la colección local
                    usuario.Password = dialog.NuevaContrasena;

                    // ✅ Refresh de la vista
                    dgUsuarios.Items.Refresh();

                    MessageBox.Show("✅ Contraseña actualizada correctamente", "Éxito",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEliminarUsuario_Click(object sender, RoutedEventArgs e)
        {
            if (!Session.EsAdministrador)
            {
                MessageBox.Show("⚠️ El módulo de gestión de usuarios es exclusivo para el Administrador.",
                                "Acceso Denegado", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var usuario = (sender as Button)?.DataContext as Usuario;
            if (usuario == null) return;

            var r = MessageBox.Show(
                $"¿Eliminar al usuario \"{usuario.NombreUsuario}\"?\n\n" +
                "⚠️ Esta acción NO se puede deshacer.",
                "Confirmar Eliminación",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (r == MessageBoxResult.Yes)
            {
                try
                {
                    // ✅ Eliminar de PostgreSQL
                    UsuarioService.EliminarUsuario(usuario.NombreUsuario);

                    // ✅ Recargar vista
                    CargarVista();

                    MessageBox.Show("✅ Usuario eliminado correctamente", "Éxito",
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
}