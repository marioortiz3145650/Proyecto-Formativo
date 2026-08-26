using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace login
{
    public class FeedResponse
    {
        public double weight { get; set; }
        public string category { get; set; } = "N/A";
        public bool is_simulation { get; set; }
        public int scan_count { get; set; }
        public int camera_index { get; set; }
        public double volume_cm3 { get; set; }
        public double vol_ellipsoid { get; set; }
        public double vol_revolution { get; set; }
        public double vol_density { get; set; }
        public double length_mm { get; set; }
        public double width_mm { get; set; }
        public double px_per_mm { get; set; }
        public string image_base64 { get; set; } = "";
    }

    public class CameraInfo
    {
        public int index { get; set; }
        public string name { get; set; } = "";
    }

    public class ListCamerasResponse
    {
        public List<CameraInfo> cameras { get; set; } = new();
    }

    public class CategoryRangesConfig
    {
        public double jumbo { get; set; } = 78.0;
        public double aaa { get; set; } = 67.0;
        public double aa { get; set; } = 60.0;
        public double a { get; set; } = 53.0;
        public double b { get; set; } = 46.0;
        public double c { get; set; } = 5.0;
    }

    public class PythonCalibrationConfig
    {
        public bool success { get; set; }
        public int roi_x { get; set; }
        public int roi_y { get; set; }
        public int roi_w { get; set; }
        public int roi_h { get; set; }
        public int egg_zone_x { get; set; }
        public int egg_zone_y { get; set; }
        public int egg_zone_w { get; set; }
        public int egg_zone_h { get; set; }
        public double px_per_mm { get; set; }
        public CategoryRangesConfig category_ranges { get; set; } = new();
        public bool is_simulation { get; set; }
    }

    public class CameraItem
    {
        public int Index { get; set; }
        public string Name { get; set; } = string.Empty;
        public override string ToString() => Name;
    }

    public partial class ClasificarIAWindow : System.Windows.Window
    {
        private static readonly HttpClient _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        private CancellationTokenSource? _cts;
        private Task? _streamTask;
        private bool _isRunning;
        private Process? _pythonProcess;

        // Propiedades auxiliares para resolver compatibilidad con Visual Studio Intellisense / g.cs
        private Grid? LoadingOverlay => FindName("loadingOverlay") as Grid;
        private TextBlock? TxtLoadingStatus => FindName("txtLoadingStatus") as TextBlock;

        // Contadores
        private int _countJumbo = 0, _countAAA = 0, _countAA = 0, _countA = 0, _countB = 0, _countC = 0;
        private double _ultimoPeso = 0.0;
        private double _ultimoVolumen = 0.0;
        private double _ultimoLargoMm = 0.0;
        private string _ultimaCategoria = "N/A";
        private CategoryRangesConfig _categoryRanges = new CategoryRangesConfig();

        public ClasificarIAWindow()
        {
            InitializeComponent();
            Loaded += ClasificarIAWindow_Loaded;
            KeyDown += ClasificarIAWindow_KeyDown;
        }

        private async void ClasificarIAWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await EnsurePythonServiceRunningAsync();
                await CargarConfiguracionInicialAsync();
                await CargarCalibracionPythonAsync();

                // Auto-Iniciar la transmisión de cámara al cargar la ventana
                BtnIniciarCamara_Click(sender, e);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Error al inicializar ventana IA: {ex.Message}");
            }
        }

        private async Task<bool> IsPythonServerActiveAsync()
        {
            try
            {
                using var testClient = new HttpClient { Timeout = TimeSpan.FromSeconds(1.5) };
                var resp = await testClient.GetAsync("http://127.0.0.1:5000/status");
                return resp.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        private async Task EnsurePythonServiceRunningAsync()
        {
            Dispatcher.Invoke(() =>
            {
                if (LoadingOverlay != null) LoadingOverlay.Visibility = Visibility.Visible;
                if (TxtLoadingStatus != null) TxtLoadingStatus.Text = "Conectando con el sistema de visión...";
            });

            if (await IsPythonServerActiveAsync())
            {
                Dispatcher.Invoke(() =>
                {
                    txtEstadoRegistro.Text = "✅ Sistema listo";
                    if (LoadingOverlay != null) LoadingOverlay.Visibility = Visibility.Collapsed;
                });
                return;
            }

            try
            {
                Dispatcher.Invoke(() =>
                {
                    if (TxtLoadingStatus != null) TxtLoadingStatus.Text = "Iniciando cámara y sensores...";
                    txtEstadoRegistro.Text = "⏳ Preparando cámara...";
                });

                KillExistingPythonProcesses();
                await Task.Delay(500);

                Dispatcher.Invoke(() =>
                {
                    if (TxtLoadingStatus != null) TxtLoadingStatus.Text = "Cargando componentes de clasificación...";
                    txtEstadoRegistro.Text = "⏳ Cargando sistema...";
                });

                string currentDir = AppDomain.CurrentDomain.BaseDirectory;
                string scriptPath = Path.Combine(currentDir, "weight_detector.py");

                if (!File.Exists(scriptPath))
                {
                    scriptPath = Path.Combine(Directory.GetCurrentDirectory(), "weight_detector.py");
                }

                if (!File.Exists(scriptPath))
                {
                    scriptPath = Path.Combine(Directory.GetCurrentDirectory(), "login", "weight_detector.py");
                }

                var psi = new ProcessStartInfo
                {
                    FileName = "python",
                    Arguments = $"\"{scriptPath}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    WorkingDirectory = Path.GetDirectoryName(scriptPath) ?? currentDir
                };

                try
                {
                    _pythonProcess = Process.Start(psi);
                }
                catch
                {
                    try
                    {
                        psi.FileName = "py";
                        _pythonProcess = Process.Start(psi);
                    }
                    catch
                    {
                        psi.FileName = "python3";
                        _pythonProcess = Process.Start(psi);
                    }
                }

                if (_pythonProcess != null)
                {
                    _pythonProcess.OutputDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) Debug.WriteLine($"[Python OUT] {e.Data}"); };
                    _pythonProcess.ErrorDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) Debug.WriteLine($"[Python ERR] {e.Data}"); };
                    _pythonProcess.BeginOutputReadLine();
                    _pythonProcess.BeginErrorReadLine();
                }

                for (int i = 1; i <= 60; i++)
                {
                    if (await IsPythonServerActiveAsync())
                    {
                        Dispatcher.Invoke(() =>
                        {
                            txtEstadoRegistro.Text = "✅ Sistema listo";
                            if (LoadingOverlay != null) LoadingOverlay.Visibility = Visibility.Collapsed;
                        });
                        return;
                    }
                    await Task.Delay(150);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Error servicio Python: {ex.Message}");
                Dispatcher.Invoke(() =>
                {
                    if (TxtLoadingStatus != null) TxtLoadingStatus.Text = "⚠️ No se pudo conectar la cámara automáticamente. Verifique la conexión.";
                    txtEstadoRegistro.Text = "⚠️ Verifique la conexión de la cámara";
                });
            }

            Dispatcher.Invoke(() =>
            {
                if (LoadingOverlay != null) LoadingOverlay.Visibility = Visibility.Collapsed;
            });
        }

        private void KillExistingPythonProcesses()
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-Command \"Stop-Process -Name python -Force -ErrorAction SilentlyContinue\"",
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                using (var proc = Process.Start(psi))
                {
                    proc?.WaitForExit(2000);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"⚠️ Error al matar procesos de Python: {ex.Message}");
            }
        }

        private async Task CargarConfiguracionInicialAsync()
        {
            try
            {
                cmbCameras.Items.Clear();

                if (!await IsPythonServerActiveAsync()) return;

                var response = await _httpClient.GetAsync("http://127.0.0.1:5000/list_cameras");
                if (response.IsSuccessStatusCode)
                {
                    string json = await response.Content.ReadAsStringAsync();
                    var listResp = JsonSerializer.Deserialize<ListCamerasResponse>(json);
                    if (listResp?.cameras != null && listResp.cameras.Count > 0)
                    {
                        foreach (var cam in listResp.cameras)
                        {
                            cmbCameras.Items.Add(new CameraItem { Index = cam.index, Name = $"{cam.name} (Índice {cam.index})" });
                        }
                    }
                }

                if (cmbCameras.Items.Count == 0)
                {
                    cmbCameras.Items.Add(new CameraItem { Index = 0, Name = "Cámara 0 (Predeterminada)" });
                    cmbCameras.Items.Add(new CameraItem { Index = 1, Name = "Cámara 1" });
                }

                cmbCameras.SelectedIndex = 0;
                CargarLotesActivosEnComboBox();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Error al cargar cámaras: {ex.Message}");
                cmbCameras.Items.Add(new CameraItem { Index = 0, Name = "Cámara 0" });
                cmbCameras.SelectedIndex = 0;
                CargarLotesActivosEnComboBox();
            }
        }

        private void CargarLotesActivosEnComboBox()
        {
            try
            {
                cmbLotes.Items.Clear();
                LoteService.CargarLotes();

                foreach (var lote in LoteService.Lotes)
                {
                    cmbLotes.Items.Add(new ComboBoxItem
                    {
                        Content = $"{lote.Id:D3} - {lote.Galpon}",
                        Tag = lote.Id
                    });
                }

                if (cmbLotes.Items.Count > 0) cmbLotes.SelectedIndex = 0;
                else cmbLotes.Items.Add(new ComboBoxItem { Content = "⚠️ Sin lotes", Tag = -1 });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Error lotes: {ex.Message}");
                cmbLotes.Items.Add(new ComboBoxItem { Content = "❌ Error BD", Tag = -1 });
                cmbLotes.SelectedIndex = 0;
            }
        }

        public void RefrescarLotes()
        {
            int idActual = -1;
            if (cmbLotes.SelectedItem is ComboBoxItem item) idActual = item.Tag is int id ? id : -1;
            CargarLotesActivosEnComboBox();
            if (idActual > 0)
            {
                for (int i = 0; i < cmbLotes.Items.Count; i++)
                {
                    if (cmbLotes.Items[i] is ComboBoxItem it && it.Tag is int id && id == idActual)
                    {
                        cmbLotes.SelectedIndex = i;
                        break;
                    }
                }
            }
        }

        private void CmbLotes_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbLotes.SelectedItem is ComboBoxItem item)
            {
                txtLoteInfo.Text = $"Lote: {item.Content}";
            }
        }

        private async void BtnIniciarCamara_Click(object sender, RoutedEventArgs e)
        {
            int camIndex = 0;
            if (cmbCameras.SelectedItem is CameraItem camItem)
            {
                camIndex = camItem.Index;
            }

            try
            {
                txtEstadoRegistro.Text = "⏳ Conectando con servidor de cámara...";

                if (!await IsPythonServerActiveAsync())
                {
                    txtEstadoRegistro.Text = "⏳ Servicio IA no detectado, iniciando servidor Python...";
                    await EnsurePythonServiceRunningAsync();
                }

                var content = new StringContent(JsonSerializer.Serialize(new { index = camIndex }), Encoding.UTF8, "application/json");
                await _httpClient.PostAsync("http://127.0.0.1:5000/switch_camera", content);

                _isRunning = true;
                BtnIniciar.IsEnabled = false;
                BtnDetener.IsEnabled = true;
                BtnRegistrar.IsEnabled = true;

                _cts = new CancellationTokenSource();
                _streamTask = Task.Run(() => StreamLoopAsync(_cts.Token));

                txtEstadoRegistro.Text = "✅ Modelo Python IA Transmitiendo";
            }
            catch (HttpRequestException ex)
            {
                txtEstadoRegistro.Text = "⚠️ Reintentando conexión con servidor Python...";
                await EnsurePythonServiceRunningAsync();
                _isRunning = false;
                BtnIniciar.IsEnabled = true;
                BtnDetener.IsEnabled = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al conectar cámara: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                _isRunning = false;
                BtnIniciar.IsEnabled = true;
                BtnDetener.IsEnabled = false;
            }
        }

        private async Task StreamLoopAsync(CancellationToken token)
        {
            using var loopClient = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };

            while (!token.IsCancellationRequested && _isRunning)
            {
                try
                {
                    string json = await loopClient.GetStringAsync("http://127.0.0.1:5000/feed", token);
                    var feed = JsonSerializer.Deserialize<FeedResponse>(json);

                    if (feed != null)
                    {
                        byte[]? imageBytes = null;
                        if (!string.IsNullOrEmpty(feed.image_base64))
                        {
                            try
                            {
                                imageBytes = Convert.FromBase64String(feed.image_base64);
                            }
                            catch { }
                        }

                        Dispatcher.Invoke(() =>
                        {
                            if (imageBytes != null && imageBytes.Length > 0)
                            {
                                try
                                {
                                    var bmp = new BitmapImage();
                                    bmp.BeginInit();
                                    bmp.StreamSource = new MemoryStream(imageBytes);
                                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                                    bmp.EndInit();
                                    bmp.Freeze();
                                    imgCamara.Source = bmp;
                                }
                                catch { }
                            }

                            _ultimoPeso = feed.weight;
                            _ultimoVolumen = feed.volume_cm3;
                            _ultimoLargoMm = feed.length_mm;
                            _ultimaCategoria = feed.category;

                            txtPesoBascula.Text = $"⚖️ Peso: {feed.weight:F1}g";
                            txtCategoria.Text = $"Categoría: {feed.category}";
                            txtVolElipsoide.Text = $"{feed.vol_ellipsoid:F1} cm³";
                            txtVolRevolucion.Text = $"{feed.vol_revolution:F1} cm³";
                            txtVolDensidad.Text = $"{feed.vol_density:F1} cm³";
                            txtVolumen.Text = $"{feed.volume_cm3:F1} cm³";
                            lblCalibLargoDetectado.Text = $"{feed.length_mm:F1} mm ({feed.px_per_mm:F2} px/mm)";
                        });
                    }

                    await Task.Delay(16, token);
                }
                catch (OperationCanceledException) { break; }
                catch (HttpRequestException)
                {
                    // Esperar a que el servidor de Python se reconecte en segundo plano
                    await Task.Delay(300, token);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error en stream loop principal: {ex.Message}");
                    await Task.Delay(200, token);
                }
            }
        }

        private void ClasificarIAWindow_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Space)
            {
                e.Handled = true;
                if (BtnRegistrar.IsEnabled)
                {
                    BtnRegistrar_Click(BtnRegistrar, new RoutedEventArgs());
                }
            }
        }

        private async void MostrarToastNotification(string tipoHuevo)
        {
            try
            {
                if (string.IsNullOrEmpty(tipoHuevo) || tipoHuevo == "N/A") tipoHuevo = "AA";
                txtToastMessage.Text = $"Registro exitoso de huevo {tipoHuevo}";
                toastNotification.Visibility = Visibility.Visible;

                var fadeIn = new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180));
                toastNotification.BeginAnimation(OpacityProperty, fadeIn);

                await Task.Delay(2000);

                var fadeOut = new System.Windows.Media.Animation.DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(250));
                fadeOut.Completed += (s, e) => toastNotification.Visibility = Visibility.Collapsed;
                toastNotification.BeginAnimation(OpacityProperty, fadeOut);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al mostrar toast: {ex.Message}");
            }
        }

        private async void BtnRegistrar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var response = await _httpClient.PostAsync("http://127.0.0.1:5000/register", new StringContent("{}", Encoding.UTF8, "application/json"));
                if (response.IsSuccessStatusCode)
                {
                    IncrementarContadoresPorCategoria(_ultimaCategoria);
                    txtEstadoRegistro.Text = $"✅ Huevo Registrado: {_ultimoPeso:F1}g ({_ultimaCategoria})";
                    MostrarToastNotification(_ultimaCategoria);
                }
                else
                {
                    if (_ultimoPeso > 0)
                    {
                        string cat = ClasificarPesoLocal(_ultimoPeso);
                        IncrementarContadoresPorCategoria(cat);
                        txtEstadoRegistro.Text = $"✅ Registrado: {_ultimoPeso:F1}g ({cat})";
                        MostrarToastNotification(cat);
                    }
                    else
                    {
                        MessageBox.Show("Coloque un huevo en la báscula o ajuste el peso en simulación.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al registrar: {ex.Message}");
                if (_ultimoPeso > 0)
                {
                    string cat = ClasificarPesoLocal(_ultimoPeso);
                    IncrementarContadoresPorCategoria(cat);
                    txtEstadoRegistro.Text = $"✅ Registrado: {_ultimoPeso:F1}g ({cat})";
                    MostrarToastNotification(cat);
                }
            }
        }

        private void IncrementarContadoresPorCategoria(string cat)
        {
            switch (cat.ToUpper())
            {
                case "JUMBO": _countJumbo++; txtJumbo.Text = $"🥚 Jumbo: {_countJumbo}"; break;
                case "AAA": _countAAA++; txtAAA.Text = $"🥚 AAA: {_countAAA}"; break;
                case "AA": _countAA++; txtAA.Text = $"🥚 AA: {_countAA}"; break;
                case "A": _countA++; txtA.Text = $"🥚 A: {_countA}"; break;
                case "B": _countB++; txtB.Text = $"🥚 B: {_countB}"; break;
                case "C": _countC++; txtC.Text = $"🥚 C: {_countC}"; break;
            }

            int total = _countJumbo + _countAAA + _countAA + _countA + _countB + _countC;
            txtTotal.Text = $"📦 Total: {total}";
        }

        private string ClasificarPesoLocal(double p)
        {
            if (p >= _categoryRanges.jumbo) return "Jumbo";
            if (p >= _categoryRanges.aaa) return "AAA";
            if (p >= _categoryRanges.aa) return "AA";
            if (p >= _categoryRanges.a) return "A";
            if (p >= _categoryRanges.b) return "B";
            if (p > _categoryRanges.c) return "C";
            return "---";
        }

        private void BtnGuardarTodo_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int idLote = -1;
                string textoLote = "Sin seleccionar";

                if (cmbLotes.SelectedItem is ComboBoxItem item)
                {
                    idLote = item.Tag is int id ? id : -1;
                    textoLote = item.Content?.ToString() ?? "Desconocido";
                }

                if (idLote <= 0)
                {
                    MessageBox.Show("⚠️ Seleccione un lote válido", "Advertencia",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var prod = new ProduccionModel
                {
                    Id = 0,
                    Fecha = DateTime.Today,
                    Lote = textoLote,
                    Jumbo = _countJumbo,
                    AAA = _countAAA,
                    AA = _countAA,
                    A = _countA,
                    B = _countB,
                    C = _countC
                };

                ProduccionService.GuardarProduccion(prod);

                string resumen = $"✅ GUARDADO CON ÉXITO\n━━━━━━━━━━━━━━━━━━━━\n" +
                               $"Lote: {textoLote}\n" +
                               $"Último Peso: {_ultimoPeso:F1}g | Vol: {_ultimoVolumen:F1} cm³\n" +
                               $"━━━━━━━━━━━━━━━━━━━━\n" +
                               $"Jumbo: {_countJumbo} | AAA: {_countAAA} | AA: {_countAA}\n" +
                               $"A: {_countA} | B: {_countB} | C: {_countC}\n" +
                               $"━━━━━━━━━━━━━━━━━━━━\n" +
                               $"TOTAL HUEVOS: {prod.TotalHuevos}";

                MessageBox.Show(resumen, "✅ Guardado en Base de Datos", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error guardando en Base de Datos: {ex.Message}", "Error BD",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnDetenerCamara_Click(object sender, RoutedEventArgs e)
        {
            _isRunning = false;
            _cts?.Cancel();
            if (_streamTask != null) await Task.WhenAny(_streamTask, Task.Delay(2000));
            _cts?.Dispose();
            _cts = null;

            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
                await client.PostAsync("http://127.0.0.1:5000/release_camera", new StringContent("{}", Encoding.UTF8, "application/json"));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"⚠️ Error al notificar liberación de cámara: {ex.Message}");
            }

            BtnIniciar.IsEnabled = true;
            BtnDetener.IsEnabled = false;
            BtnRegistrar.IsEnabled = false;
            txtEstadoRegistro.Text = "⏹ Detenido y Cámara Liberada";
            imgCamara.Source = null;
        }

        // ==========================================
        // 🔹 GESTIÓN COMPLETA DE CALIBRACIÓN PYTHON IA
        // ==========================================

        private async Task CargarCalibracionPythonAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("http://127.0.0.1:5000/get_config");
                if (response.IsSuccessStatusCode)
                {
                    string json = await response.Content.ReadAsStringAsync();
                    var config = JsonSerializer.Deserialize<PythonCalibrationConfig>(json);
                    if (config != null)
                    {
                        Dispatcher.Invoke(() =>
                        {
                            numRoiX.Text = config.roi_x.ToString();
                            numRoiY.Text = config.roi_y.ToString();
                            numRoiW.Text = config.roi_w.ToString();
                            numRoiH.Text = config.roi_h.ToString();

                            numEggX.Text = config.egg_zone_x.ToString();
                            numEggY.Text = config.egg_zone_y.ToString();
                            numEggW.Text = config.egg_zone_w.ToString();
                            numEggH.Text = config.egg_zone_h.ToString();

                            txtPxPerMm.Text = config.px_per_mm.ToString("F2");
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Error al cargar calibración Python: {ex.Message}");
            }
        }

        private async void BtnGuardarCalibracion_Click(object sender, RoutedEventArgs e)
        {
            await GuardarCalibracionPythonAsync();
        }

        private async Task GuardarCalibracionPythonAsync()
        {
            try
            {
                int.TryParse(numRoiX.Text, out int rx);
                int.TryParse(numRoiY.Text, out int ry);
                int.TryParse(numRoiW.Text, out int rw);
                int.TryParse(numRoiH.Text, out int rh);

                int.TryParse(numEggX.Text, out int ex);
                int.TryParse(numEggY.Text, out int ey);
                int.TryParse(numEggW.Text, out int ew);
                int.TryParse(numEggH.Text, out int eh);

                double.TryParse(txtPxPerMm.Text.Replace(',', '.'), out double pxmm);

                var payload = new
                {
                    roi_x = rx,
                    roi_y = ry,
                    roi_w = rw,
                    roi_h = rh,
                    egg_zone_x = ex,
                    egg_zone_y = ey,
                    egg_zone_w = ew,
                    egg_zone_h = eh,
                    px_per_mm = pxmm > 0 ? pxmm : 2.65
                };

                string json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync("http://127.0.0.1:5000/update_config", content);

                if (response.IsSuccessStatusCode)
                {
                    txtEstadoRegistro.Text = "✅ Calibración Python guardada";
                    MessageBox.Show("✅ Calibración de Python guardada exitosamente y sincronizada con roi_config.json", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("⚠️ No se pudo guardar la calibración en el servidor Python.", "Advertencia", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error al guardar calibración: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnCargarCalibracion_Click(object sender, RoutedEventArgs e)
        {
            await CargarCalibracionPythonAsync();
            MessageBox.Show("🔄 Calibración recargada desde el servidor Python.", "Información", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async void BtnRestablecerCalibracion_Click(object sender, RoutedEventArgs e)
        {
            var res = MessageBox.Show("¿Está seguro de restablecer todos los valores de calibración a los valores predeterminados de fábrica?", "Confirmar Restablecimiento", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (res == MessageBoxResult.Yes)
            {
                try
                {
                    var content = new StringContent("{}", Encoding.UTF8, "application/json");
                    var response = await _httpClient.PostAsync("http://127.0.0.1:5000/reset_config", content);
                    if (response.IsSuccessStatusCode)
                    {
                        await CargarCalibracionPythonAsync();
                        txtEstadoRegistro.Text = "↩️ Calibración restablecida por defecto";
                        MessageBox.Show("✅ Calibración restablecida a valores por defecto de fábrica.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Error restableciendo calibración: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // --- MOVIMIENTO Y TAMAÑO ENCUADRE LCD (OCR) ---
        private async void BtnMoveRoiUp_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_roi", new { direction = "up" }); await CargarCalibracionPythonAsync(); }
        private async void BtnMoveRoiDown_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_roi", new { direction = "down" }); await CargarCalibracionPythonAsync(); }
        private async void BtnMoveRoiLeft_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_roi", new { direction = "left" }); await CargarCalibracionPythonAsync(); }
        private async void BtnMoveRoiRight_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_roi", new { direction = "right" }); await CargarCalibracionPythonAsync(); }

        private async void BtnRoiExpandW_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_roi", new { direction = "expand_w" }); await CargarCalibracionPythonAsync(); }
        private async void BtnRoiShrinkW_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_roi", new { direction = "shrink_w" }); await CargarCalibracionPythonAsync(); }
        private async void BtnRoiExpandH_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_roi", new { direction = "expand_h" }); await CargarCalibracionPythonAsync(); }
        private async void BtnRoiShrinkH_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_roi", new { direction = "shrink_h" }); await CargarCalibracionPythonAsync(); }

        // --- MOVIMIENTO Y TAMAÑO ZONA HUEVO ---
        private async void BtnMoveEggUp_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_egg_zone", new { direction = "up" }); await CargarCalibracionPythonAsync(); }
        private async void BtnMoveEggDown_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_egg_zone", new { direction = "down" }); await CargarCalibracionPythonAsync(); }
        private async void BtnMoveEggLeft_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_egg_zone", new { direction = "left" }); await CargarCalibracionPythonAsync(); }
        private async void BtnMoveEggRight_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_egg_zone", new { direction = "right" }); await CargarCalibracionPythonAsync(); }

        private async void BtnEggExpandW_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_egg_zone", new { direction = "expand_w" }); await CargarCalibracionPythonAsync(); }
        private async void BtnEggShrinkW_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_egg_zone", new { direction = "shrink_w" }); await CargarCalibracionPythonAsync(); }
        private async void BtnEggExpandH_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_egg_zone", new { direction = "expand_h" }); await CargarCalibracionPythonAsync(); }
        private async void BtnEggShrinkH_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_egg_zone", new { direction = "shrink_h" }); await CargarCalibracionPythonAsync(); }

        // --- CALIBRACIÓN DE ESCALA (PX / MM) ---
        private void BtnCalcularPxPerMm_Click(object sender, RoutedEventArgs e)
        {
            if (double.TryParse(txtCalibRealMm.Text.Replace(',', '.'), out double realMm) && realMm > 0)
            {
                if (_ultimoLargoMm > 0)
                {
                    double.TryParse(txtPxPerMm.Text.Replace(',', '.'), out double pxPerMmActual);
                    if (pxPerMmActual <= 0) pxPerMmActual = 2.65;
                    double largoPx = _ultimoLargoMm * pxPerMmActual;
                    double nuevoPxPerMm = Math.Round(largoPx / realMm, 3);
                    txtPxPerMm.Text = nuevoPxPerMm.ToString("F2");
                    MessageBox.Show($"📐 Nuevo factor calculado: {nuevoPxPerMm:F3} px/mm (Basado en largo detectado de {largoPx:F1} px para {realMm} mm).\nHaga clic en 'Guardar' para aplicar a Python.", "Calibración de Escala", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("⚠️ Coloque un huevo en la zona de detección para leer el largo en píxeles antes de calcular la escala.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private async Task PostJsonAsync(string url, object body)
        {
            try
            {
                string json = JsonSerializer.Serialize(body);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                await _httpClient.PostAsync(url, content);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error enviando comando a {url}: {ex.Message}");
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            _isRunning = false;
            _cts?.Cancel();
            _cts?.Dispose();

            Task.Run(async () =>
            {
                try
                {
                    using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(1.5) };
                    await client.PostAsync("http://127.0.0.1:5000/shutdown", new StringContent("{}", Encoding.UTF8, "application/json"));
                }
                catch { }
            });

            try
            {
                if (_pythonProcess != null && !_pythonProcess.HasExited)
                {
                    _pythonProcess.Kill();
                }
            }
            catch { }

            KillExistingPythonProcesses();

            base.OnClosed(e);
        }
    }
}