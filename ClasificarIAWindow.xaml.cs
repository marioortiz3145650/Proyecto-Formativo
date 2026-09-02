using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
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
        public double confidence_pct { get; set; }
        public string category { get; set; } = "N/A";
        public string stability_status { get; set; } = "ESPERANDO HUEVO...";
        public bool is_stable { get; set; }
        public string image_quality { get; set; } = "N/A";
        public double largo_cm { get; set; }
        public double ancho_cm { get; set; }
        public double length_mm { get; set; }
        public double width_mm { get; set; }
        public double volume_cm3 { get; set; }
        public double vol_ellipsoid { get; set; }
        public double vol_revolution { get; set; }
        public double vol_density { get; set; }
        public double px_per_cm { get; set; }
        public double px_per_mm { get; set; }
        public string calibration_status { get; set; } = "NO_CALIBRADO";
        public bool model_available { get; set; } = false;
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
        private bool _isInitialCameraLoading = false;

        private readonly Stopwatch _benchTimer = Stopwatch.StartNew();
        private bool _firstFrameLogged = false;

        private void LogBenchmark(string step)
        {
            double seconds = _benchTimer.Elapsed.TotalSeconds;
            string logMsg = $"[{seconds:F2}s] [WPF] {step}";
            Debug.WriteLine(logMsg);
            Console.WriteLine(logMsg);
        }

        // Contadores por categoría
        private int _countJumbo = 0, _countAAA = 0, _countAA = 0, _countA = 0, _countB = 0, _countC = 0;
        private double _ultimoPeso = 0.0;
        private double _ultimoVolumen = 0.0;
        private string _ultimaCategoria = "N/A";

        public ClasificarIAWindow()
        {
            LogBenchmark("Iniciando clasificación");
            InitializeComponent();
            LogBenchmark("Interfaz creada");
            Loaded += ClasificarIAWindow_Loaded;
            PreviewKeyDown += ClasificarIAWindow_PreviewKeyDown;
        }

        private void ClasificarIAWindow_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Space)
            {
                // Solo registramos si no estamos escribiendo en un TextBox
                if (e.OriginalSource is System.Windows.Controls.TextBox) return;

                if (BtnRegistrar != null && BtnRegistrar.IsEnabled)
                {
                    e.Handled = true;
                    BtnRegistrar_Click(sender, new RoutedEventArgs());
                }
            }
        }

        private async void ClasificarIAWindow_Loaded(object sender, RoutedEventArgs e)
        {
            LogBenchmark("Ventana visible");
            if (loadingOverlay != null) loadingOverlay.Visibility = Visibility.Visible;

            try
            {
                CargarLotesActivosEnComboBox();
                txtEstadoRegistro.Text = "⏳ Iniciando vision artificial...";

                // 1. Arrancar Python si no está corriendo
                await ArrancarPythonSiNecesarioAsync();

                // 2. Esperar a que el servidor HTTP responda (máx ~5s)
                bool listo = await EsperarServidorListoAsync(25, 200);
                if (!listo)
                {
                    txtEstadoRegistro.Text = "❌ Servidor Python no respondió";
                    if (loadingOverlay != null) loadingOverlay.Visibility = Visibility.Collapsed;
                    // Poner cámara por defecto de todas formas
                    _isInitialCameraLoading = true;
                    cmbCameras.Items.Clear();
                    cmbCameras.Items.Add(new CameraItem { Index = 0, Name = "Cámara 0 (Predeterminada)" });
                    cmbCameras.SelectedIndex = 0;
                    _isInitialCameraLoading = false;
                    return;
                }

                LogBenchmark("Servidor Python respondiendo HTTP");

                // 3. Cargar lista de cámaras
                _isInitialCameraLoading = true;
                cmbCameras.Items.Clear();
                try
                {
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
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error listando cámaras: {ex.Message}");
                }

                if (cmbCameras.Items.Count == 0)
                {
                    cmbCameras.Items.Add(new CameraItem { Index = 0, Name = "Cámara 0 (Predeterminada)" });
                }
                
                // Por requerimiento: siempre seleccionar la segunda cámara si está disponible
                cmbCameras.SelectedIndex = cmbCameras.Items.Count > 1 ? 1 : 0;
                
                _isInitialCameraLoading = false;

                LogBenchmark($"Cámaras cargadas: {cmbCameras.Items.Count}");

                // 4. Iniciar stream inmediatamente (la cámara ya se abrió en Python al arrancar)
                IniciarStreamLoop();

                txtEstadoRegistro.Text = "✅ Sistema listo";
                LogBenchmark("Inicialización completa");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Error al inicializar: {ex.Message}");
                txtEstadoRegistro.Text = "❌ Error de inicialización";
                if (loadingOverlay != null) loadingOverlay.Visibility = Visibility.Collapsed;
            }
        }

        /// <summary>
        /// Hace GET a /status con timeout corto. Retorna true si el servidor responde 200.
        /// Aborta inmediatamente si el proceso Python muere.
        /// </summary>
        private async Task<bool> EsperarServidorListoAsync(int maxIntentos, int delayMs)
        {
            for (int i = 0; i < maxIntentos; i++)
            {
                // Si el proceso de Python murió, no tiene sentido seguir esperando
                if (_pythonProcess != null && _pythonProcess.HasExited)
                {
                    Debug.WriteLine($"[WPF] Python terminó inesperadamente. Código de salida: {_pythonProcess.ExitCode}");
                    return false;
                }

                try
                {
                    using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(1) };
                    var resp = await client.GetAsync("http://127.0.0.1:5000/status");
                    if (resp.IsSuccessStatusCode) return true;
                }
                catch { }
                await Task.Delay(delayMs);
            }
            return false;
        }

        private async Task ArrancarPythonSiNecesarioAsync()
        {
            // Verificar si ya está corriendo
            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(1) };
                var resp = await client.GetAsync("http://127.0.0.1:5000/status");
                if (resp.IsSuccessStatusCode) return; // Ya está corriendo
            }
            catch { }

            // No está corriendo - arrancar
            if (_pythonProcess == null || _pythonProcess.HasExited)
            {
                KillExistingPythonProcesses();
                await Task.Delay(100);

                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string scriptPath = "";
                string workingDir = baseDir;

                // Buscar el directorio raíz del proyecto (donde están 'weight_detector.py' Y la carpeta 'config')
                string[] possiblePaths = {
                    baseDir,
                    Path.Combine(baseDir, "..", "..", ".."),
                    Path.Combine(baseDir, "..", "..", "..", "login"),
                    Directory.GetCurrentDirectory()
                };

                foreach (var p in possiblePaths)
                {
                    string testScript = Path.GetFullPath(Path.Combine(p, "weight_detector.py"));
                    string testConfig = Path.GetFullPath(Path.Combine(p, "config"));
                    if (File.Exists(testScript) && Directory.Exists(testConfig))
                    {
                        scriptPath = testScript;
                        workingDir = Path.GetFullPath(p);
                        break;
                    }
                }

                if (string.IsNullOrEmpty(scriptPath))
                {
                    // Fallback de emergencia
                    scriptPath = Path.Combine(baseDir, "weight_detector.py");
                    workingDir = baseDir;
                }

                Debug.WriteLine($"[WPF] Arrancando Python: {scriptPath} en {workingDir}");

                var psi = new ProcessStartInfo
                {
                    FileName = "python",
                    Arguments = $"\"{scriptPath}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    WorkingDirectory = workingDir
                };

                try { _pythonProcess = Process.Start(psi); }
                catch { try { psi.FileName = "py"; _pythonProcess = Process.Start(psi); } catch { psi.FileName = "python3"; _pythonProcess = Process.Start(psi); } }

                if (_pythonProcess != null)
                {
                    string logFile = Path.Combine(workingDir, "python_log.txt");
                    File.WriteAllText(logFile, $"--- Starting Python at {DateTime.Now} ---\nScript path: {scriptPath}\nWorking Dir: {workingDir}\n");
                    
                    _pythonProcess.OutputDataReceived += (s, ev) => { 
                        if (!string.IsNullOrEmpty(ev.Data)) {
                            Debug.WriteLine($"[Py] {ev.Data}"); 
                            try { File.AppendAllText(logFile, $"[OUT] {ev.Data}\n"); } catch {}
                        }
                    };
                    _pythonProcess.ErrorDataReceived += (s, ev) => { 
                        if (!string.IsNullOrEmpty(ev.Data)) {
                            Debug.WriteLine($"[PyErr] {ev.Data}"); 
                            try { File.AppendAllText(logFile, $"[ERR] {ev.Data}\n"); } catch {}
                        }
                    };
                    _pythonProcess.BeginOutputReadLine();
                    _pythonProcess.BeginErrorReadLine();
                }
            }
        }

        private void KillExistingPythonProcesses()
        {
            try
            {
                var psi = new ProcessStartInfo { FileName = "powershell.exe", Arguments = "-Command \"Stop-Process -Name python -Force -ErrorAction SilentlyContinue\"", CreateNoWindow = true, UseShellExecute = false };
                using var proc = Process.Start(psi);
                proc?.WaitForExit(1500);
            }
            catch { }
        }

        /// <summary>
        /// Detiene el stream anterior y arranca uno nuevo.
        /// </summary>
        private void IniciarStreamLoop()
        {
            // Detener anterior
            _isRunning = false;
            if (_cts != null)
            {
                try { _cts.Cancel(); } catch { }
                try { _cts.Dispose(); } catch { }
            }

            // Arrancar nuevo
            _isRunning = true;
            _firstFrameLogged = false;
            _cts = new CancellationTokenSource();
            _streamTask = Task.Run(() => StreamLoopAsync(_cts.Token));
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
                if (cmbLotes.Items.Count > 0)
                {
                    cmbLotes.SelectedIndex = 0;
                    if (cmbLotes.SelectedItem is ComboBoxItem item)
                    {
                        txtLoteInfo.Text = $"Lote seleccionado: {item.Content}";
                    }
                }
                else
                {
                    cmbLotes.Items.Add(new ComboBoxItem { Content = "⚠️ Sin lotes activos", Tag = -1 });
                    cmbLotes.SelectedIndex = 0;
                    txtLoteInfo.Text = "Lote: Sin lotes activos";
                }
            }
            catch
            {
                cmbLotes.Items.Add(new ComboBoxItem { Content = "❌ Error BD", Tag = -1 });
                cmbLotes.SelectedIndex = 0;
                txtLoteInfo.Text = "Lote: Error lectura BD";
            }
        }

        private void CmbLotes_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbLotes.SelectedItem is ComboBoxItem item)
            {
                txtLoteInfo.Text = $"Lote seleccionado: {item.Content}";
            }
        }

        private async void CmbCameras_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitialCameraLoading) return;
            if (cmbCameras.SelectedItem is CameraItem camItem)
            {
                txtEstadoRegistro.Text = "⏳ Cambiando cámara...";
                try
                {
                    var content = new StringContent(JsonSerializer.Serialize(new { index = camItem.Index }), Encoding.UTF8, "application/json");
                    await _httpClient.PostAsync("http://127.0.0.1:5000/switch_camera", content);
                    await Task.Delay(300); // Dar tiempo a OpenCV
                    IniciarStreamLoop();
                    txtEstadoRegistro.Text = "✅ Cámara cambiada";
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error cambio cámara: {ex.Message}");
                    txtEstadoRegistro.Text = "❌ Error al cambiar cámara";
                }
            }
        }

        private async void BtnIniciarCamara_Click(object sender, RoutedEventArgs e)
        {
            BtnIniciar.IsEnabled = false;
            txtEstadoRegistro.Text = "⏳ Reiniciando cámara...";

            try
            {
                // Asegurar que Python esté corriendo
                await ArrancarPythonSiNecesarioAsync();
                bool listo = await EsperarServidorListoAsync(25, 200);

                if (!listo)
                {
                    txtEstadoRegistro.Text = "❌ Servidor no responde";
                    BtnIniciar.IsEnabled = true;
                    return;
                }

                // Recargar lista de cámaras
                _isInitialCameraLoading = true;
                cmbCameras.Items.Clear();
                try
                {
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
                }
                catch { }
                if (cmbCameras.Items.Count == 0)
                {
                    cmbCameras.Items.Add(new CameraItem { Index = 0, Name = "Cámara 0 (Predeterminada)" });
                }
                cmbCameras.SelectedIndex = 0;
                _isInitialCameraLoading = false;

                // Cambiar a la cámara seleccionada
                int camIndex = 0;
                if (cmbCameras.SelectedItem is CameraItem camItem) camIndex = camItem.Index;
                var content = new StringContent(JsonSerializer.Serialize(new { index = camIndex }), Encoding.UTF8, "application/json");
                await _httpClient.PostAsync("http://127.0.0.1:5000/switch_camera", content);
                await Task.Delay(300);

                IniciarStreamLoop();
                txtEstadoRegistro.Text = "✅ Cámara reiniciada";
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error reiniciar cámara: {ex.Message}");
                txtEstadoRegistro.Text = "❌ Error al reiniciar";
            }
            finally
            {
                BtnIniciar.IsEnabled = true;
            }
        }

        private async Task StreamLoopAsync(CancellationToken token)
        {
            // Usar HttpClient SIN timeout global — controlamos con CTS por petición
            using var loopClient = new HttpClient { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
            int consecutiveErrors = 0;

            while (!token.IsCancellationRequested && _isRunning)
            {
                try
                {
                    // Crear un timeout por petición individual (5s) para no contaminar el token principal
                    using var requestCts = CancellationTokenSource.CreateLinkedTokenSource(token);
                    requestCts.CancelAfter(TimeSpan.FromSeconds(5));

                    var request = new HttpRequestMessage(HttpMethod.Get, "http://127.0.0.1:5000/feed");
                    var response = await loopClient.SendAsync(request, requestCts.Token).ConfigureAwait(false);

                    if (!response.IsSuccessStatusCode)
                    {
                        consecutiveErrors++;
                        await Task.Delay(Math.Min(consecutiveErrors * 500, 3000)).ConfigureAwait(false);
                        continue;
                    }

                    string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (token.IsCancellationRequested) break;

                    var feed = JsonSerializer.Deserialize<FeedResponse>(json);
                    consecutiveErrors = 0; // Reset en éxito

                    if (feed != null && !token.IsCancellationRequested)
                    {
                        byte[]? imageBytes = null;
                        if (!string.IsNullOrEmpty(feed.image_base64))
                        {
                            try { imageBytes = Convert.FromBase64String(feed.image_base64); } catch { }
                        }

                        Dispatcher.Invoke(() =>
                        {
                            if (token.IsCancellationRequested) return;

                            if (imageBytes != null && imageBytes.Length > 0)
                            {
                                try
                                {
                                    if (!_firstFrameLogged)
                                    {
                                        _firstFrameLogged = true;
                                        LogBenchmark("Primer frame recibido y mostrado en pantalla");
                                        txtEstadoRegistro.Text = "✅ Transmitiendo en vivo";
                                        if (loadingOverlay != null) loadingOverlay.Visibility = Visibility.Collapsed;
                                    }

                                    var bmp = new BitmapImage();
                                    bmp.BeginInit();
                                    bmp.StreamSource = new MemoryStream(imageBytes);
                                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                                    bmp.EndInit();
                                    bmp.Freeze();
                                    
                                    // Pausar el video visualmente si estamos calibrando
                                    if (chkModoCalibracion.IsChecked != true)
                                    {
                                        imgCamara.Source = bmp;
                                    }
                                }
                                catch { }
                            }

                            _ultimoPeso = feed.weight;
                            _ultimoVolumen = feed.volume_cm3;
                            _ultimaCategoria = feed.category;

                            // Actualización de Lecturas en la UI
                            // Actualización de Lecturas en la UI
                            txtLargoCm.Text = $"{feed.largo_cm:F1} cm";
                            txtAnchoCm.Text = $"{feed.ancho_cm:F1} cm";
                            txtVolumen.Text = $"{feed.volume_cm3:F1} cm³";
                            txtPesoBascula.Text = feed.weight <= 30 ? "⚖️ Peso: 0 g" : $"⚖️ Peso: {feed.weight:F0} g";
                            txtConfianzaPeso.Text = $"Estado: {feed.stability_status}"; 
                            txtCategoria.Text = (feed.volume_cm3 > 0 && feed.largo_cm > 0) ? "🥚 Huevo detectado ✓" : "🥚 Huevo: no detectado";

                            txtStatusBadge.Text = $"⏳ {feed.stability_status}";
                            txtCalibStatusBadge.Text = $"Calibración: {feed.calibration_status}";
                            _currentScalePxCm = feed.px_per_cm;
                            
                            if (chkModoCalibracion.IsChecked != true)
                            {
                                txtEstadoCalibInfo.Text = $"Estado: {feed.calibration_status}";
                                txtEstadoCalibInfo.Foreground = feed.calibration_status == "CALIBRADO" ? System.Windows.Media.Brushes.Green : System.Windows.Media.Brushes.Red;
                                txtEscalaPxCmInfo.Text = $"Escala: {feed.px_per_cm:F2} px/cm";
                            }

                            if (feed.model_available)
                            {
                                txtModelStatusBadge.Text = "🤖 Lectura Inteligente: Activa";
                                txtModelStatusBadge.Foreground = System.Windows.Media.Brushes.LightGreen;
                            }
                            else
                            {
                                txtModelStatusBadge.Text = "⚠️ Detector no disponible";
                                txtModelStatusBadge.Foreground = System.Windows.Media.Brushes.Orange;
                            }

                            BtnRegistrar.IsEnabled = feed.is_stable && feed.weight > 30;
                        });
                    }

                    await Task.Delay(30).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    break;
                }
                catch (OperationCanceledException)
                {
                    // Timeout de petición individual — no romper, solo reintentar
                    consecutiveErrors++;
                    if (token.IsCancellationRequested || !_isRunning) break;
                    await Task.Delay(Math.Min(consecutiveErrors * 500, 3000)).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    if (token.IsCancellationRequested || !_isRunning) break;
                    consecutiveErrors++;
                    Debug.WriteLine($"Error en stream loop (intento {consecutiveErrors}): {ex.Message}");
                    await Task.Delay(Math.Min(consecutiveErrors * 500, 3000)).ConfigureAwait(false);
                }
            }
        }

        private bool _isDrawingRoi = false;
        private Point _roiStartPoint;
        private double _calibPxWidth = 0.0;
        private double _calibPxHeight = 0.0;
        private double _currentScalePxCm = 1.0;

        private void CanvasCalib_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (chkModoCalibracion.IsChecked == true)
            {
                _isDrawingRoi = true;
                _roiStartPoint = e.GetPosition(canvasCalibracion);
                rectCalibracion.Visibility = Visibility.Visible;
                Canvas.SetLeft(rectCalibracion, _roiStartPoint.X);
                Canvas.SetTop(rectCalibracion, _roiStartPoint.Y);
                rectCalibracion.Width = 0;
                rectCalibracion.Height = 0;
                
                canvasCalibracion.CaptureMouse();
            }
        }

        private void CanvasCalib_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (_isDrawingRoi)
            {
                var pos = e.GetPosition(canvasCalibracion);
                double x = Math.Min(pos.X, _roiStartPoint.X);
                double y = Math.Min(pos.Y, _roiStartPoint.Y);
                double w = Math.Abs(pos.X - _roiStartPoint.X);
                double h = Math.Abs(pos.Y - _roiStartPoint.Y);

                Canvas.SetLeft(rectCalibracion, x);
                Canvas.SetTop(rectCalibracion, y);
                rectCalibracion.Width = w;
                rectCalibracion.Height = h;
            }
        }

        private void CanvasCalib_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (_isDrawingRoi)
            {
                _isDrawingRoi = false;
                canvasCalibracion.ReleaseMouseCapture();

                if (rectCalibracion.Width > 10 && rectCalibracion.Height > 10)
                {
                    double imgRatio = 640.0 / 480.0;
                    double ctrlRatio = canvasCalibracion.ActualWidth / canvasCalibracion.ActualHeight;
                    double renderW = canvasCalibracion.ActualWidth;
                    double renderH = canvasCalibracion.ActualHeight;

                    if (ctrlRatio > imgRatio)
                        renderW = canvasCalibracion.ActualHeight * imgRatio;
                    else
                        renderH = canvasCalibracion.ActualWidth / imgRatio;

                    _calibPxWidth = (rectCalibracion.Width / renderW) * 640.0;
                    _calibPxHeight = (rectCalibracion.Height / renderH) * 480.0;

                    if (chkModoCalibracion.IsChecked == true)
                    {
                        if (!double.TryParse(txtRefRealCm.Text.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double refCm) || refCm <= 0)
                            refCm = 5.0;

                        double calcPxCm = _calibPxWidth / refCm;
                        txtEstadoCalibInfo.Text = "Referencia seleccionada ✓";
                        txtEstadoCalibInfo.Foreground = System.Windows.Media.Brushes.Green;
                        txtEscalaPxCmInfo.Text = $"Dim: {_calibPxWidth:F0}x{_calibPxHeight:F0}px | Escala: {calcPxCm:F1} px/cm";
                        BtnGuardarCalib.IsEnabled = true;
                    }
                }
            }
        }

        private async void ChkModoCalibracion_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                bool isChecked = chkModoCalibracion.IsChecked == true;
                canvasCalibracion.Visibility = isChecked ? Visibility.Visible : Visibility.Collapsed;
                
                if (isChecked)
                {
                    rectCalibracion.Visibility = Visibility.Collapsed;
                    txtEstadoCalibInfo.Text = "Dibuja un recuadro sobre la referencia...";
                    txtEstadoCalibInfo.Foreground = System.Windows.Media.Brushes.Orange;
                    BtnGuardarCalib.IsEnabled = false;
                }
                else
                {
                    txtEstadoCalibInfo.Text = "Modo calibración desactivado.";
                    txtEstadoCalibInfo.Foreground = System.Windows.Media.Brushes.Gray;
                    BtnGuardarCalib.IsEnabled = false;
                }

                await _httpClient.PostAsync("http://127.0.0.1:5000/set_calibration_mode", new StringContent("{\"active\":false}", Encoding.UTF8, "application/json"));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al cambiar modo de calibración: {ex.Message}");
            }
        }

        private void BtnProbarBascula_Click(object sender, RoutedEventArgs e)
        {
            var diagWindow = new DiagnosticoBasculaWindow();
            diagWindow.Owner = this;
            diagWindow.ShowDialog();
        }

        private async void BtnCalibrar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_calibPxWidth <= 0)
                {
                    MessageBox.Show("Primero dibuja un recuadro sobre la referencia física.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!double.TryParse(txtRefRealCm.Text.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double refCm) || refCm <= 0)
                {
                    MessageBox.Show("Ingrese un tamaño real válido en centímetros.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var payload = new { active = false, detected_pixels = _calibPxWidth, real_size_cm = refCm };
                string json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync("http://127.0.0.1:5000/calibrate", content);

                if (response.IsSuccessStatusCode)
                {
                    string resJson = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(resJson);
                    bool success = doc.RootElement.GetProperty("success").GetBoolean();
                    string msg = doc.RootElement.GetProperty("message").GetString() ?? "";
                    
                    if (success)
                    {
                        MessageBox.Show(msg, "Calibración Guardada", MessageBoxButton.OK, MessageBoxImage.Information);
                        chkModoCalibracion.IsChecked = false;
                        ChkModoCalibracion_Click(null, null); // Desactivar modo
                    }
                    else
                    {
                        MessageBox.Show(msg, "Error de Calibración", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al calibrar: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnRecalibrar_Click(object sender, RoutedEventArgs e)
        {
            BtnCalibrar_Click(sender, e);
        }

        private async void BtnRestablecerCalibracion_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("¿Desea restablecer la calibración a los valores predeterminados?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                try
                {
                    await _httpClient.PostAsync("http://127.0.0.1:5000/reset_config", new StringContent("{}", Encoding.UTF8, "application/json"));
                    MessageBox.Show("Calibración restablecida por defecto.", "Información", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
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

                    // AUTO-GUARDAR EN BASE DE DATOS EN TIEMPO REAL (FUSIÓN MISMO DÍA Y LOTE):
                    string textoLote = "Desconocido";
                    if (cmbLotes.SelectedItem is ComboBoxItem item)
                    {
                        textoLote = item.Content?.ToString() ?? "Desconocido";
                    }

                    ProduccionService.RegistrarOActualizarProduccionDelDia(textoLote, _ultimaCategoria);

                    txtEstadoRegistro.Text = $"✅ Registrado en BD: {_ultimoPeso:F1}g ({_ultimaCategoria})";
                    MostrarToastNotification(_ultimaCategoria);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al registrar: {ex.Message}");
            }
        }


        private void IncrementarContadoresPorCategoria(string cat)
        {
            switch (cat.ToUpper())
            {
                case "JUMBO": _countJumbo++; txtJumbo.Text = $"🥚 Jumbo (>78g): {_countJumbo}"; break;
                case "AAA": _countAAA++; txtAAA.Text = $"🥚 AAA (67-77g): {_countAAA}"; break;
                case "AA": _countAA++; txtAA.Text = $"🥚 AA (60-66g): {_countAA}"; break;
                case "A": _countA++; txtA.Text = $"🥚 A (53-59g): {_countA}"; break;
                case "B": _countB++; txtB.Text = $"🥚 B (46-52g): {_countB}"; break;
                case "C": _countC++; txtC.Text = $"🥚 C (<46g): {_countC}"; break;
            }

            int total = _countJumbo + _countAAA + _countAA + _countA + _countB + _countC;
            txtTotal.Text = $"📦 Total Huevos: {total}";
        }

        private async void MostrarToastNotification(string tipoHuevo)
        {
            try
            {
                txtToastMessage.Text = $"Registro exitoso de huevo {tipoHuevo}";
                toastNotification.Visibility = Visibility.Visible;
                toastNotification.Opacity = 1.0;
                await Task.Delay(2000);
                toastNotification.Visibility = Visibility.Collapsed;
            }
            catch { }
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
                    MessageBox.Show("⚠️ Seleccione un lote válido", "Advertencia", MessageBoxButton.OK, MessageBoxImage.Warning);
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
                MessageBox.Show($"✅ GUARDADO EN BASE DE DATOS\nLote: {textoLote}\nTotal huevos: {prod.TotalHuevos}", "Éxito BD", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error al guardar en BD: {ex.Message}", "Error BD", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnDetenerCamara_Click(object sender, RoutedEventArgs e)
        {
            _isRunning = false;
            _cts?.Cancel();
            if (_streamTask != null) await Task.WhenAny(_streamTask, Task.Delay(1500));
            _cts?.Dispose();
            _cts = null;

            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
                await client.PostAsync("http://127.0.0.1:5000/release_camera", new StringContent("{}", Encoding.UTF8, "application/json"));
            }
            catch { }

            BtnIniciar.IsEnabled = true;
            BtnDetener.IsEnabled = false;
            BtnRegistrar.IsEnabled = false;
            txtEstadoRegistro.Text = "⏹ Cámara liberada";
            imgCamara.Source = null;
        }

        // --- MOVIMIENTO Y TAMANO ROI BÁSCULA & ZONA HUEVO ---
        private async void BtnMoveRoiUp_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_roi", new { direction = "up" }); }
        private async void BtnMoveRoiDown_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_roi", new { direction = "down" }); }
        private async void BtnMoveRoiLeft_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_roi", new { direction = "left" }); }
        private async void BtnMoveRoiRight_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_roi", new { direction = "right" }); }
        private async void BtnRoiExpandW_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_roi", new { direction = "expand_w" }); }
        private async void BtnRoiShrinkW_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_roi", new { direction = "shrink_w" }); }
        private async void BtnRoiExpandH_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_roi", new { direction = "expand_h" }); }
        private async void BtnRoiShrinkH_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_roi", new { direction = "shrink_h" }); }

        private async void BtnMoveEggUp_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_egg_zone", new { direction = "up" }); }
        private async void BtnMoveEggDown_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_egg_zone", new { direction = "down" }); }
        private async void BtnMoveEggLeft_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_egg_zone", new { direction = "left" }); }
        private async void BtnMoveEggRight_Click(object sender, RoutedEventArgs e) { await PostJsonAsync("http://127.0.0.1:5000/move_egg_zone", new { direction = "right" }); }

        private async Task PostJsonAsync(string url, object body)
        {
            try
            {
                string json = JsonSerializer.Serialize(body);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                await _httpClient.PostAsync(url, content);
            }
            catch { }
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
                if (_pythonProcess != null && !_pythonProcess.HasExited) _pythonProcess.Kill();
            }
            catch { }

            KillExistingPythonProcesses();
            base.OnClosed(e);
        }
    }
}