using OpenCvSharp;
using OpenCvSharp.WpfExtensions;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Tesseract;
using System.Globalization;

// Aliases para resolver ambigüedades
using Rect = OpenCvSharp.Rect;
using Size = OpenCvSharp.Size;
using Point = OpenCvSharp.Point;

namespace login
{
    public partial class ClasificarIAWindow : System.Windows.Window
    {
        private VideoCapture _capture;
        private Task _cameraTask;
        private CancellationTokenSource _cts;
        private bool _isRunning;

        // 🔹 ROI PARA PESO (Báscula - Inferior)
        private const int ROI_PESO_WIDTH = 140;
        private const int ROI_PESO_HEIGHT = 65;
        private const int ROI_PESO_MARGEN_INFERIOR = 100;

        // 🔹 ROI PARA VOLUMEN (Huevo - Superior)
        private const int ROI_VOLUMEN_WIDTH = 300;
        private const int ROI_VOLUMEN_HEIGHT = 200;
        private const int ROI_VOLUMEN_MARGEN_SUPERIOR = 100;

        // 🔹 CALIBRACIÓN PARA CÁLCULO DE VOLUMEN
        private const int MIN_EGG_AREA = 3000;      // 🔹 REDUCIDO para detectar mejor
        private const int MAX_EGG_AREA = 150000;    // 🔹 AUMENTADO para flexibilidad
        private const double PIXELS_PER_CM = 26.5;
        private const double FACTOR_FORMA_HUEVO = 0.48;

        // 🔹 ESTADO DE BLOQUEO DEL VOLUMEN
        private bool _volumenBloqueado = false;
        private double _pesoReferenciaBloqueo = 0.0;
        private const double UMBRAL_BLOQUEO = 1.0;
        private const double UMBRAL_DESBLOQUEO = 2.0;

        // Contadores
        private int _countJumbo = 0, _countAAA = 0, _countAA = 0, _countA = 0, _countB = 0, _countC = 0;

        // Lógica de Peso
        private double _ultimoPesoConfirmadoUI = 0.0;
        private int _lecturasEstables = 0;

        // 🔹 Lógica de Volumen
        private double _volumenActual = 0.0;
        private int _framesSinDetectar = 0;  // 🔹 Contador para fallback

        public ClasificarIAWindow()
        {
            InitializeComponent();
            CargarConfiguracionInicial();
        }

        private void CargarConfiguracionInicial()
        {
            try
            {
                for (int i = 0; i < 3; i++)
                {
                    using (var test = new VideoCapture(i))
                    {
                        if (test.IsOpened())
                        {
                            cmbCameras.Items.Add(new { Index = i, Name = $"Cámara {i}" });
                            test.Release();
                        }
                    }
                }
                if (cmbCameras.Items.Count > 0) cmbCameras.SelectedIndex = 0;
                CargarLotesActivosEnComboBox();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Error: {ex.Message}");
                cmbLotes.Items.Add(new ComboBoxItem { Content = "Lote 001 - Galpón Norte", Tag = 1 });
                cmbLotes.SelectedIndex = 0;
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

        private void BtnIniciarCamara_Click(object sender, RoutedEventArgs e)
        {
            if (cmbCameras.SelectedItem == null)
            {
                MessageBox.Show("Seleccione una cámara", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int camIndex = (cmbCameras.SelectedItem as dynamic)?.Index ?? 0;

            try
            {
                LibrearRecursosCamara();
                _capture = new VideoCapture(camIndex);

                if (!_capture.IsOpened())
                {
                    MessageBox.Show($"No se pudo abrir cámara {camIndex}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                _capture.Set(VideoCaptureProperties.FrameWidth, 1280);
                _capture.Set(VideoCaptureProperties.FrameHeight, 720);

                _isRunning = true;
                BtnIniciar.IsEnabled = false;
                BtnDetener.IsEnabled = true;
                BtnRegistrar.IsEnabled = true;

                _cts = new CancellationTokenSource();
                _cameraTask = Task.Run(() => CameraLoop(_cts.Token), _cts.Token);

                txtEstadoRegistro.Text = "✅ Cámara Activa - Peso + Volumen";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                LibrearRecursosCamara();
            }
        }

        private void CameraLoop(CancellationToken token)
        {
            string tessDataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tessdata");
            if (!Directory.Exists(tessDataPath) || !File.Exists(Path.Combine(tessDataPath, "spa.traineddata")))
            {
                Dispatcher.Invoke(() =>
                {
                    txtEstadoRegistro.Text = "❌ Error Tesseract";
                    MessageBox.Show("No se encuentra spa.traineddata", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                });
                return;
            }

            TesseractEngine engine = null;
            Mat frame = null;

            try
            {
                engine = new TesseractEngine(tessDataPath, "spa", EngineMode.Default);
                engine.SetVariable("tessedit_char_whitelist", "0123456789.");
                frame = new Mat();

                while (!token.IsCancellationRequested && _isRunning)
                {
                    try
                    {
                        if (_capture == null || !_capture.IsOpened()) break;

                        bool ok = _capture.Read(frame);
                        if (!ok || frame == null || frame.Empty()) { Thread.Sleep(50); continue; }

                        // ========================================
                        // 🔹 ROI 1: PESO (Inferior - Báscula) 🟢
                        // ========================================
                        int pesoX = (frame.Width - ROI_PESO_WIDTH) / 2;
                        int pesoY = frame.Height - ROI_PESO_HEIGHT - ROI_PESO_MARGEN_INFERIOR;
                        int pesoW = Math.Min(ROI_PESO_WIDTH, frame.Width - Math.Max(0, pesoX));
                        int pesoH = Math.Min(ROI_PESO_HEIGHT, frame.Height - Math.Max(0, pesoY));
                        int pesoSafeX = Math.Max(0, pesoX);
                        int pesoSafeY = Math.Max(0, pesoY);

                        double resultadoOCR = _ultimoPesoConfirmadoUI;
                        try
                        {
                            if (pesoW > 10 && pesoH > 10)
                            {
                                Rect roiPeso = new Rect(pesoSafeX, pesoSafeY, pesoW, pesoH);
                                resultadoOCR = ProcesarOCR(frame, roiPeso, engine);
                                Cv2.Rectangle(frame, roiPeso, Scalar.Green, 2);
                                Cv2.PutText(frame, $"Peso: {resultadoOCR:F1}g",
                                    new Point(pesoSafeX, pesoSafeY - 10),
                                    HersheyFonts.HersheySimplex, 0.7, Scalar.Green, 2);
                            }
                        }
                        catch (Exception ex) { Debug.WriteLine($"Error OCR: {ex.Message}"); }

                        // ========================================
                        // 🔹 ROI 2: VOLUMEN (Superior - Huevo) 🔵
                        // SISTEMA HÍBRIDO: Visual + Fallback por peso
                        // ========================================
                        double volumenDetectado = 0.0;
                        bool deteccionVisualExitosa = false;

                        try
                        {
                            int volSearchX = (frame.Width - ROI_VOLUMEN_WIDTH) / 2;
                            int volSearchY = ROI_VOLUMEN_MARGEN_SUPERIOR;
                            int volSearchW = Math.Min(ROI_VOLUMEN_WIDTH, frame.Width - Math.Max(0, volSearchX));
                            int volSearchH = Math.Min(ROI_VOLUMEN_HEIGHT, frame.Height - Math.Max(0, volSearchY));
                            int volSafeX = Math.Max(0, volSearchX);
                            int volSafeY = Math.Max(0, volSearchY);

                            if (volSearchW > 20 && volSearchH > 20)
                            {
                                Rect searchArea = new Rect(volSafeX, volSafeY, volSearchW, volSearchH);

                                // 🔹 Intentar detección visual
                                volumenDetectado = DetectarVolumenConElipse(frame, searchArea, out deteccionVisualExitosa);

                                // 🔹 Si falla la detección visual por varios frames, usar peso como fallback
                                if (!deteccionVisualExitosa)
                                {
                                    _framesSinDetectar++;
                                    if (_framesSinDetectar >= 10) // ~0.3 segundos sin detectar
                                    {
                                        // Usar peso como volumen de respaldo (1g ≈ 1cm³)
                                        if (_ultimoPesoConfirmadoUI > 20.0 && _ultimoPesoConfirmadoUI < 150.0)
                                        {
                                            volumenDetectado = _ultimoPesoConfirmadoUI;
                                            Debug.WriteLine($"🔄 Fallback: usando peso como volumen ({volumenDetectado:F1} cm³)");
                                        }
                                    }
                                }
                                else
                                {
                                    _framesSinDetectar = 0; // Resetear contador si detectó
                                }

                                // 🔹 LÓGICA DE BLOQUEO/DESBLOQUEO
                                if (_volumenBloqueado && _ultimoPesoConfirmadoUI > 0)
                                {
                                    double cambioPeso = Math.Abs(_ultimoPesoConfirmadoUI - _pesoReferenciaBloqueo);
                                    if (cambioPeso >= UMBRAL_DESBLOQUEO)
                                    {
                                        _volumenBloqueado = false;
                                        Debug.WriteLine($"🔓 Desbloqueado (peso cambió: {cambioPeso:F1}g)");
                                    }
                                }

                                if (!_volumenBloqueado && volumenDetectado > 0 && _ultimoPesoConfirmadoUI > 20.0)
                                {
                                    double diferencia = Math.Abs(volumenDetectado - _ultimoPesoConfirmadoUI);

                                    if (diferencia <= UMBRAL_BLOQUEO)
                                    {
                                        // ✅ Coincidencia: bloquear
                                        _volumenActual = volumenDetectado;
                                        _volumenBloqueado = true;
                                        _pesoReferenciaBloqueo = _ultimoPesoConfirmadoUI;
                                    }
                                    else
                                    {
                                        // Suavizar transición
                                        _volumenActual = _volumenActual == 0 ? volumenDetectado
                                            : (_volumenActual * 0.7 + volumenDetectado * 0.3);
                                    }
                                }
                                else if (!_volumenBloqueado && volumenDetectado > 0)
                                {
                                    _volumenActual = _volumenActual == 0 ? volumenDetectado
                                        : (_volumenActual * 0.7 + volumenDetectado * 0.3);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine($"Error volumen: {ex.Message}");
                            // Fallback de emergencia
                            if (_ultimoPesoConfirmadoUI > 20.0)
                                _volumenActual = _ultimoPesoConfirmadoUI;
                        }

                        // ========================================
                        // 🔹 ACTUALIZAR UI
                        // ========================================
                        Dispatcher.Invoke(() =>
                        {
                            imgCamara.Source = frame.ToWriteableBitmap();
                            txtPesoBascula.Text = $"⚖️ Peso: {resultadoOCR:F1}g";

                            // 🔹 SIEMPRE mostrar un valor de volumen
                            if (_volumenActual > 0)
                            {
                                string indicador = _volumenBloqueado ? "🔒" : (_framesSinDetectar > 5 ? "⚡" : "📐");
                                txtVolumen.Text = $"{indicador} Volumen: {_volumenActual:F1} cm³";
                            }
                            else if (_ultimoPesoConfirmadoUI > 0)
                            {
                                // Fallback visual: mostrar peso como volumen estimado
                                txtVolumen.Text = $"⚡ Volumen: ~{_ultimoPesoConfirmadoUI:F1} cm³ (estimado)";
                            }
                            else
                            {
                                txtVolumen.Text = "📐 Volumen: Detectando...";
                            }

                            txtCategoria.Text = $"Categoría: {ClasificarPeso(resultadoOCR)}";
                        });

                        Thread.Sleep(30);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Error bucle: {ex.Message}");
                        Thread.Sleep(100);
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error grave: {ex}");
                Dispatcher.Invoke(() =>
                {
                    txtEstadoRegistro.Text = $"❌ Error: {ex.Message}";
                    MessageBox.Show($"Error:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
            finally
            {
                engine?.Dispose();
                frame?.Dispose();
                LibrearRecursosCamara();

                Dispatcher.Invoke(() =>
                {
                    BtnIniciar.IsEnabled = true;
                    BtnDetener.IsEnabled = false;
                    BtnRegistrar.IsEnabled = false;
                    _isRunning = false;
                    txtEstadoRegistro.Text = "⏹ Detenido";
                    imgCamara.Source = null;
                });
            }
        }

        /// <summary>
        /// Detecta el huevo y calcula volumen.
        /// Retorna 0.0 si no detecta, pero establece deteccionVisualExitosa = false para fallback.
        /// </summary>
        private double DetectarVolumenConElipse(Mat frame, Rect searchArea, out bool deteccionExitosa)
        {
            deteccionExitosa = false;

            if (frame == null || frame.Empty()) return 0.0;

            Mat hsv = null, mask = null, cleaned = null;

            try
            {
                using (Mat searchMat = new Mat(frame, searchArea))
                {
                    hsv = new Mat(); mask = new Mat(); cleaned = new Mat();

                    // 1. Segmentación de color - RANGO MÁS FLEXIBLE
                    Cv2.CvtColor(searchMat, hsv, ColorConversionCodes.BGR2HSV);
                    Scalar lower = new Scalar(0, 0, 140);    // 🔹 Más bajo para detectar huevos oscuros
                    Scalar upper = new Scalar(180, 100, 255); // 🔹 Más alto para tolerar brillos
                    Cv2.InRange(hsv, lower, upper, mask);

                    // 2. Limpieza morfológica más agresiva
                    var kernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, new Size(7, 7)); // 🔹 Kernel más grande
                    Cv2.MorphologyEx(mask, cleaned, MorphTypes.Open, kernel);
                    Cv2.MorphologyEx(cleaned, cleaned, MorphTypes.Close, kernel);

                    // 3. Encontrar contornos
                    Cv2.FindContours(cleaned, out Point[][] contours, out _,
                        RetrievalModes.External, ContourApproximationModes.ApproxSimple);

                    if (contours.Length == 0) return 0.0;

                    // 4. Buscar el mejor contorno - VALIDACIÓN MÁS FLEXIBLE
                    var eggContour = contours
                        .Where(c => c != null && c.Length > 4) // 🔹 Mínimo 4 puntos
                        .Where(c => { double a = Cv2.ContourArea(c); return a >= MIN_EGG_AREA && a <= MAX_EGG_AREA; })
                        .OrderByDescending(c => Cv2.ContourArea(c))
                        .FirstOrDefault();

                    if (eggContour == null) return 0.0;

                    // 5. Ajustar Elipse
                    RotatedRect ellipse = Cv2.FitEllipse(eggContour);
                    double majorAxis = Math.Max(ellipse.Size.Width, ellipse.Size.Height);
                    double minorAxis = Math.Min(ellipse.Size.Width, ellipse.Size.Height);

                    // 🔹 Validación más permisiva
                    if (majorAxis < 15 || minorAxis < 10) return 0.0;

                    // 6. Cálculo de volumen
                    double largoCm = majorAxis / PIXELS_PER_CM;
                    double anchoCm = minorAxis / PIXELS_PER_CM;
                    double volumen = FACTOR_FORMA_HUEVO * largoCm * (anchoCm * anchoCm);

                    // 🔹 Validación de rango más amplia
                    if (volumen < 5 || volumen > 200) return 0.0;

                    // 7. Dibujar resultados
                    var center = new Point(
                        (int)(ellipse.Center.X + searchArea.X),
                        (int)(ellipse.Center.Y + searchArea.Y));

                    var ellipseSizeInt = new Size(
                        (int)Math.Round(ellipse.Size.Width),
                        (int)Math.Round(ellipse.Size.Height));

                    Cv2.Ellipse(frame, center, ellipseSizeInt, ellipse.Angle, 0, 360, Scalar.Blue, 2);

                    // Indicador visual
                    string textoVol = _volumenBloqueado ? $"🔒 {volumen:F1}" : $"📐 {volumen:F1}";
                    Scalar color = _volumenBloqueado ? Scalar.Green : Scalar.Cyan;

                    Cv2.PutText(frame, $"{textoVol} cm³",
                        new Point(center.X - 40, center.Y - 20),
                        HersheyFonts.HersheySimplex, 0.65, color, 2);

                    deteccionExitosa = true; // ✅ Detección exitosa
                    return Math.Round(volumen, 1);
                }
            }
            catch (Exception ex) { Debug.WriteLine($"Error Vol: {ex.Message}"); return 0.0; }
            finally { hsv?.Dispose(); mask?.Dispose(); cleaned?.Dispose(); }
        }

        private double ProcesarOCR(Mat frame, Rect roi, TesseractEngine engine)
        {
            if (frame == null || engine == null) return _ultimoPesoConfirmadoUI;

            Mat subMat = null, gray = null, thresh = null, dilated = null;

            try
            {
                if (roi.X < 0 || roi.Y < 0 || roi.X + roi.Width > frame.Width || roi.Y + roi.Height > frame.Height)
                    return _ultimoPesoConfirmadoUI;

                subMat = new Mat(frame, roi);
                gray = new Mat();
                thresh = new Mat();
                dilated = new Mat();

                Cv2.CvtColor(subMat, gray, ColorConversionCodes.BGR2GRAY);
                Cv2.GaussianBlur(gray, gray, new Size(3, 3), 0);
                Cv2.Threshold(gray, thresh, 0, 255, ThresholdTypes.BinaryInv | ThresholdTypes.Otsu);

                var kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new Size(2, 2));
                Cv2.Dilate(thresh, dilated, kernel);

                var bytes = dilated.ToBytes(".png");
                using (var pix = Pix.LoadFromMemory(bytes))
                using (var page = engine.Process(pix, PageSegMode.SingleLine))
                {
                    string rawText = page.GetText()?.Trim() ?? "";
                    string cleanText = new string(rawText.Where(c => char.IsDigit(c) || c == '.').ToArray());

                    if (double.TryParse(cleanText, NumberStyles.Any, CultureInfo.InvariantCulture, out double rawPeso))
                    {
                        if (rawPeso > 200.0 || rawPeso < 5.0) return _ultimoPesoConfirmadoUI;

                        if (Math.Abs(rawPeso - _ultimoPesoConfirmadoUI) < 0.3)
                            _lecturasEstables++;
                        else
                        {
                            _ultimoPesoConfirmadoUI = rawPeso;
                            _lecturasEstables = 0;
                        }

                        if (_lecturasEstables >= 2) return rawPeso;
                    }
                }
            }
            catch (Exception ex) { Debug.WriteLine($"Error OCR: {ex.Message}"); }
            finally { subMat?.Dispose(); gray?.Dispose(); thresh?.Dispose(); dilated?.Dispose(); }

            return _ultimoPesoConfirmadoUI;
        }

        private static string ClasificarPeso(double p)
        {
            if (p >= 78.0) return "Jumbo";
            if (p >= 67.0) return "AAA";
            if (p >= 60.0) return "AA";
            if (p >= 53.0) return "A";
            if (p >= 46.0) return "B";
            if (p > 5.0) return "C";
            return "---";
        }

        private void BtnRegistrar_Click(object sender, RoutedEventArgs e)
        {
            string cat = ClasificarPeso(_ultimoPesoConfirmadoUI);
            if (cat == "---") return;

            switch (cat)
            {
                case "Jumbo": _countJumbo++; txtJumbo.Text = $"🥚 Jumbo: {_countJumbo}"; break;
                case "AAA": _countAAA++; txtAAA.Text = $"🥚 AAA: {_countAAA}"; break;
                case "AA": _countAA++; txtAA.Text = $"🥚 AA: {_countAA}"; break;
                case "A": _countA++; txtA.Text = $"🥚 A: {_countA}"; break;
                case "B": _countB++; txtB.Text = $"🥚 B: {_countB}"; break;
                case "C": _countC++; txtC.Text = $"🥚 C: {_countC}"; break;
            }

            int total = _countJumbo + _countAAA + _countAA + _countA + _countB + _countC;
            txtTotal.Text = $"📦 TOTAL: {total}";

            // Resetear para nuevo huevo
            _volumenBloqueado = false;
            _volumenActual = 0.0;
            _framesSinDetectar = 0;

            txtEstadoRegistro.Text = $"✅ Registrado!";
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
                    MessageBox.Show("⚠️ Seleccione un lote", "Advertencia",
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

                string resumen = $"✅ GUARDADO\n━━━━━━━━\n" +
                               $"Lote: {textoLote}\n" +
                               $"Peso: {_ultimoPesoConfirmadoUI:F1}g | Vol: {_volumenActual:F1} cm³\n" +
                               $"━━━━━━━━\n" +
                               $"J:{_countJumbo} AAA:{_countAAA} AA:{_countAA}\n" +
                               $"A:{_countA} B:{_countB} C:{_countC}\n" +
                               $"━━━━━━━━\n" +
                               $"TOTAL: {prod.TotalHuevos}\nID BD: {prod.Id}";

                MessageBox.Show(resumen, "✅ Guardado", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error BD: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnDetenerCamara_Click(object sender, RoutedEventArgs e)
        {
            _isRunning = false;
            _cts?.Cancel();
            if (_cameraTask != null) await Task.WhenAny(_cameraTask, Task.Delay(5000));
            LibrearRecursosCamara();
            _cts?.Dispose();
            _cts = null;
        }

        private void LibrearRecursosCamara()
        {
            try { _capture?.Release(); _capture?.Dispose(); } catch { }
            _capture = null;
        }

        protected override void OnClosed(EventArgs e)
        {
            _isRunning = false;
            _cts?.Cancel();
            LibrearRecursosCamara();
            _cts?.Dispose();
            base.OnClosed(e);
        }
    }
}