using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace login
{
    public partial class DiagnosticoBasculaWindow : Window
    {
        private HttpClient _httpClient = new HttpClient();
        private bool _isRunning = false;
        private CancellationTokenSource _cancellationTokenSource;

        public DiagnosticoBasculaWindow()
        {
            InitializeComponent();
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // Activar modo diagnóstico en el servidor
                var payload = new { active = true };
                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                await _httpClient.PostAsync("http://127.0.0.1:5000/set_diagnostic_mode", content);
                
                _isRunning = true;
                _cancellationTokenSource = new CancellationTokenSource();
                _ = LoopDiagnostico(_cancellationTokenSource.Token);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error conectando con servidor: " + ex.Message);
            }
        }

        private async void Window_Closed(object sender, EventArgs e)
        {
            _isRunning = false;
            _cancellationTokenSource?.Cancel();
            try
            {
                // Desactivar modo diagnóstico en el servidor
                var payload = new { active = false };
                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                await _httpClient.PostAsync("http://127.0.0.1:5000/set_diagnostic_mode", content);
            }
            catch { }
        }

        private async Task LoopDiagnostico(CancellationToken token)
        {
            while (_isRunning && !token.IsCancellationRequested)
            {
                try
                {
                    var response = await _httpClient.GetAsync("http://127.0.0.1:5000/feed_diagnostic", token);
                    if (response.IsSuccessStatusCode)
                    {
                        string json = await response.Content.ReadAsStringAsync();
                        using var doc = JsonDocument.Parse(json);
                        var root = doc.RootElement;
                        
                        if (root.TryGetProperty("image_base64", out var imgElement))
                        {
                            string b64 = imgElement.GetString();
                            if (!string.IsNullOrEmpty(b64))
                            {
                                byte[] bytes = Convert.FromBase64String(b64);
                                using var ms = new MemoryStream(bytes);
                                var bmp = new BitmapImage();
                                bmp.BeginInit();
                                bmp.CacheOption = BitmapCacheOption.OnLoad;
                                bmp.StreamSource = ms;
                                bmp.EndInit();
                                bmp.Freeze();
                                
                                Dispatcher.Invoke(() => { imgCamara.Source = bmp; });
                            }
                        }
                    }
                }
                catch { }
                await Task.Delay(50, token);
            }
        }

        private void BtnProbarImagenLocal_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Imágenes|*.jpg;*.jpeg;*.png";
            if (ofd.ShowDialog() == true)
            {
                try
                {
                    // Call the local diagnostic tool python script
                    string basePath = AppDomain.CurrentDomain.BaseDirectory;
                    // Project base is usually a few folders up from bin/Debug/net6.0-windows
                    string scriptPath = Path.GetFullPath(Path.Combine(basePath, "..", "..", "..", "tools", "diagnostico_local.py"));
                    
                    if (File.Exists(scriptPath))
                    {
                        ProcessStartInfo psi = new ProcessStartInfo
                        {
                            FileName = "python",
                            Arguments = $"\"{scriptPath}\" \"{ofd.FileName}\"",
                            UseShellExecute = true
                        };
                        Process.Start(psi);
                    }
                    else
                    {
                        MessageBox.Show("No se encontró el script de diagnóstico local en tools/diagnostico_local.py");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error abriendo diagnóstico: " + ex.Message);
                }
            }
        }
    }
}
