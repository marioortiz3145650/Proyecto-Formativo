using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Point = OpenCvSharp.Point;
using Rect = OpenCvSharp.Rect;  // ✅ Evita ambigüedad
using Size = OpenCvSharp.Size;
using Tesseract;  // ✅ Agregar al inicio del archivo

namespace login
{
    public partial class ClasificarIAWindow : System.Windows.Window
    {
        private VideoCapture _capture;
        private Thread _cameraThread;
        private bool _isRunning;

        // ✅ Contadores TOTALES acumulados
        private int _totalJumbo = 0;
        private int _totalAAA = 0;
        private int _totalAA = 0;
        private int _totalA = 0;
        private int _totalB = 0;
        private int _totalC = 0;

        private List<EggInfo> _huevosDetectadosAhora = new List<EggInfo>();
        private List<string> _historialDetecciones = new List<string>();
        private List<LoteModel> _lotesDisponibles = new List<LoteModel>();
        private Dictionary<string, string> _lotesTextoAId = new Dictionary<string, string>();

        // ✅ Peso leído de la báscula
        private double _pesoBasculaGramos = 0.0;

        private class EggInfo
        {
            public string Categoria { get; set; }
            public double Peso { get; set; }
        }

        public ClasificarIAWindow()
        {
            InitializeComponent();

            LoteService.RecargarLotesDesdeBD();

            // ✅ Ejecutar en el hilo de la UI
            Dispatcher.Invoke(() =>
            {
                DetectarCameras();
                CargarLotes();
            });

            ActualizarEstadoBotones(false);
            ActualizarContadoresUI();
        }

        // ✅ Cargar lotes
        private void CargarLotes()
        {
            cmbLotes.Items.Clear();
            _lotesDisponibles.Clear();
            _lotesTextoAId.Clear();

            // ✅ Verificar que haya lotes
            if (LoteService.Lotes == null || !LoteService.Lotes.Any())
            {
                cmbLotes.Items.Add("⚠️ No hay lotes registrados");
                cmbLotes.SelectedIndex = 0;
                cmbLotes.IsEnabled = false;
                txtLoteInfo.Text = "⚠️ No hay lotes activos en el sistema.";

                MessageBox.Show(
                    "No hay lotes activos disponibles.\n\n" +
                    "Primero debes registrar al menos un lote en el sistema.",
                    "Sin Lotes",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            // ✅ Cargar solo lotes activos
            var lotesActivos = LoteService.Lotes.Where(l => l.Activo).ToList();
            if (!lotesActivos.Any())
            {
                cmbLotes.Items.Add("⚠️ No hay lotes activos");
                cmbLotes.SelectedIndex = 0;
                cmbLotes.IsEnabled = false;
                txtLoteInfo.Text = "⚠️ No hay lotes activos disponibles.";

                MessageBox.Show(
                    "No hay lotes activos.\n\n" +
                    "Activa al menos un lote desde el módulo de Lotes.",
                    "Sin Lotes Activos",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            foreach (var lote in lotesActivos)
            {
                _lotesDisponibles.Add(lote);
                string textoMostrar = $"{lote.Id} - {lote.Galpon}";
                cmbLotes.Items.Add(textoMostrar);
                _lotesTextoAId[textoMostrar] = lote.Id.ToString();
            }
            if (cmbLotes.Items.Count > 0)
            {
                cmbLotes.SelectedIndex = 0;
                cmbLotes.IsEnabled = true;

                if (cmbLotes.SelectedItem is string selectedItem)
                {
                    txtLoteInfo.Text = $"✅ Lote seleccionado: {selectedItem}";
                }
            }
            else
            {
                cmbLotes.Items.Add("No hay lotes disponibles");
                cmbLotes.SelectedIndex = 0;
                cmbLotes.IsEnabled = false;
                txtLoteInfo.Text = "⚠️ No hay lotes activos.";
            }
        }

        private string ObtenerIdLoteSeleccionado()
        {
            if (cmbLotes.SelectedItem is string selectedItem)
            {
                if (_lotesTextoAId.TryGetValue(selectedItem, out string idLote))
                {
                    return idLote;
                }
            }
            return "Sin lote";
        }

        private void DetectarCameras()
        {
            cmbCameras.Items.Clear();

            // ✅ Probar índices 0-5 (suficiente para la mayoría de sistemas)
            for (int i = 0; i <= 5; i++)
            {
                try
                {
                    using (var testCapture = new VideoCapture(i))
                    {
                        if (testCapture.IsOpened())
                        {
                            // ✅ Agregar al ComboBox
                            cmbCameras.Items.Add(new
                            {
                                Index = i,
                                Name = $"Cámara {i} (Índice: {i})"
                            });

                            testCapture.Release();
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Cámara {i} no disponible: {ex.Message}");
                    continue;
                }
            }

            if (cmbCameras.Items.Count > 0)
            {
                cmbCameras.SelectedIndex = 0;
                cmbCameras.IsEnabled = true;
            }
            else
            {
                // ✅ Agregar mensaje claro
                cmbCameras.Items.Add(new { Index = -1, Name = "❌ No se encontraron cámaras" });
                cmbCameras.SelectedIndex = 0;
                cmbCameras.IsEnabled = false;

                MessageBox.Show(
                    "No se detectaron cámaras conectadas.\n\n" +
                    "Verifica que:\n" +
                    "• La cámara esté conectada\n" +
                    "• Los drivers estén instalados\n" +
                    "• Otra aplicación no esté usando la cámara",
                    "Sin Cámaras Disponibles",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private void ActualizarEstadoBotones(bool camaraActiva)
        {
            Dispatcher.Invoke(() =>
            {
                BtnIniciar.IsEnabled = !camaraActiva;
                BtnDetener.IsEnabled = camaraActiva;
                cmbCameras.IsEnabled = !camaraActiva;
                cmbLotes.IsEnabled = !camaraActiva;
                BtnRegistrar.IsEnabled = camaraActiva && _pesoBasculaGramos > 0;
            });
        }

        private void ActualizarUI()
        {
            Dispatcher.Invoke(() =>
            {
                txtEstadoRegistro.Text = _pesoBasculaGramos > 0
                    ? $"⚖️ Peso actual: {_pesoBasculaGramos:F1}g - {ClasificarPorPeso(_pesoBasculaGramos)}"
                    : "⚖️ Esperando lectura de báscula...";
            });
        }

        private void BtnIniciarCamara_Click(object sender, RoutedEventArgs e)
        {
            if (_capture != null && _capture.IsOpened())
            {
                MessageBox.Show("Ya hay una cámara activa. Deténgala primero.");
                return;
            }

            if (cmbCameras.SelectedItem == null || cmbCameras.SelectedIndex == -1)
            {
                MessageBox.Show("Seleccione una cámara válida");
                return;
            }

            if (cmbLotes.SelectedItem == null || !cmbLotes.IsEnabled)
            {
                MessageBox.Show("Seleccione un lote antes de iniciar");
                return;
            }

            var selectedCamera = cmbCameras.SelectedItem as dynamic;
            int cameraIndex = selectedCamera?.Index ?? 0;

            if (cameraIndex < 0)
            {
                MessageBox.Show("No hay cámaras disponibles");
                return;
            }

            try
            {
                _capture = new VideoCapture(cameraIndex);

                if (!_capture.IsOpened())
                {
                    _capture.Dispose();
                    _capture = null;
                    MessageBox.Show($"No se pudo abrir la cámara {cameraIndex}");
                    return;
                }

                _capture.Set(VideoCaptureProperties.FrameWidth, 1280);
                _capture.Set(VideoCaptureProperties.FrameHeight, 720);

                _isRunning = true;

                _totalJumbo = 0; _totalAAA = 0; _totalAA = 0;
                _totalA = 0; _totalB = 0; _totalC = 0;
                _huevosDetectadosAhora.Clear();
                _historialDetecciones.Clear();

                _cameraThread = new Thread(CameraLoop);
                _cameraThread.IsBackground = true;
                _cameraThread.Start();

                ActualizarEstadoBotones(true);
                ActualizarContadoresUI();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error al iniciar cámara: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                _capture?.Dispose();
                _capture = null;
                _isRunning = false;
            }
        }

        private void CmbLotes_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbLotes.SelectedItem is string selectedItem)
            {
                txtLoteInfo.Text = $"Lote seleccionado: {selectedItem}";
            }
        }

        private void CameraLoop()
        {
            Mat frame = new Mat();

            while (_isRunning)
            {
                if (_capture == null || !_capture.IsOpened())
                    break;

                try
                {
                    _capture.Read(frame);

                    if (!frame.Empty())
                    {
                        // ✅ DIBUJAR ROI VISIBLE para calibración
                        DibujarRectanguloROI(frame);

                        // ✅ Leer peso de la báscula
                        _pesoBasculaGramos = LeerPesoBascula(frame);

                        // ✅ Mostrar frame con información
                        Mat processed = frame.Clone();
                        Cv2.PutText(processed, $"Peso: {_pesoBasculaGramos:F1}g - {ClasificarPorPeso(_pesoBasculaGramos)}",
                            new Point(10, 30), HersheyFonts.HersheySimplex, 0.7, Scalar.Green, 2);

                        BitmapSource bitmap = MatToBitmapSource(processed);
                        bitmap.Freeze();
                        Dispatcher.Invoke(() => { imgCamara.Source = bitmap; });

                        Dispatcher.Invoke(() =>
                        {
                            txtPesoBascula.Text = $"⚖️ Peso: {_pesoBasculaGramos:F1}g";
                            txtCategoria.Text = $"Categoría: {ClasificarPorPeso(_pesoBasculaGramos)}";
                            ActualizarUI();
                            ActualizarEstadoBotones(true);
                        });

                        processed.Dispose();
                    }
                }
                catch (OpenCVException)
                {
                    break;
                }

                Thread.Sleep(100);
            }

            frame.Dispose();
        }

        // ✅ NUEVO: Dibujar rectángulo VISIBLE del ROI (verde brillante)
        private void DibujarRectanguloROI(Mat frame)
        {
            int x = 300;    // Ajustar según posición de tu báscula
            int y = 150;   // Ajustar según posición de tu báscula
            int width = 300;
            int height = 200;

            // ✅ Dibujar rectángulo VERDE BRILLANTE con grosor
            Cv2.Rectangle(frame,
                new OpenCvSharp.Rect(x, y, width, height),
                new Scalar(0, 255, 0),  // Verde brillante (BGR)
                3);  // Grosor de 3 píxeles

            // ✅ Agregar texto
            Cv2.PutText(frame, "ROI BASCULA",
                new Point(x, y - 10),
                HersheyFonts.HersheySimplex,
                0.8,
                new Scalar(0, 255, 0),
                2);

            // ✅ Líneas de esquina para mayor visibilidad
            int cornerLength = 30;

            // Esquina superior izquierda
            Cv2.Line(frame, new Point(x, y), new Point(x + cornerLength, y), new Scalar(0, 255, 0), 3);
            Cv2.Line(frame, new Point(x, y), new Point(x, y + cornerLength), new Scalar(0, 255, 0), 3);

            // Esquina superior derecha
            Cv2.Line(frame, new Point(x + width, y), new Point(x + width - cornerLength, y), new Scalar(0, 255, 0), 3);
            Cv2.Line(frame, new Point(x + width, y), new Point(x + width, y + cornerLength), new Scalar(0, 255, 0), 3);

            // Esquina inferior izquierda
            Cv2.Line(frame, new Point(x, y + height), new Point(x + cornerLength, y + height), new Scalar(0, 255, 0), 3);
            Cv2.Line(frame, new Point(x, y + height), new Point(x, y + height - cornerLength), new Scalar(0, 255, 0), 3);

            // Esquina inferior derecha
            Cv2.Line(frame, new Point(x + width, y + height), new Point(x + width - cornerLength, y + height), new Scalar(0, 255, 0), 3);
            Cv2.Line(frame, new Point(x + width, y + height), new Point(x + width, y + height - cornerLength), new Scalar(0, 255, 0), 3);
        }






        private double LeerPesoBascula(Mat frame)
        {
            try
            {
                // 🔧 CONFIGURACIÓN DEL ROI - AJUSTA ESTOS VALORES SEGÚN TU CÁMARA
                // 💡 Tip: Usa DibujarRectanguloROI para visualizar y calibrar
                int roiX = 300;
                int roiY = 150;
                int roiWidth = 300;   // Debe cubrir SOLO los dígitos del display
                int roiHeight = 200;

                // Validación de límites
                if (roiX + roiWidth > frame.Width || roiY + roiHeight > frame.Height ||
                    roiX < 0 || roiY < 0 || roiWidth <= 0 || roiHeight <= 0)
                    return 0.0;

                // Extraer ROI
                using (Mat roi = new Mat(frame, new Rect(roiX, roiY, roiWidth, roiHeight)))
                using (Mat gray = new Mat())
                using (Mat processed = new Mat())
                {
                    // 1️⃣ Conversión a escala de grises
                    Cv2.CvtColor(roi, gray, ColorConversionCodes.BGR2GRAY);

                    // 2️⃣ Mejora de contraste (CLAHE) - CRUCIAL para displays LCD/LED
                    using (var clahe = Cv2.CreateCLAHE(2.0, new Size(8, 8)))
                    {
                        clahe.Apply(gray, gray);
                    }

                    // 3️⃣ Suavizado para reducir ruido
                    Cv2.GaussianBlur(gray, gray, new Size(3, 3), 0);

                    // 4️⃣ Umbral adaptativo (funciona con cualquier iluminación)
                    Cv2.AdaptiveThreshold(gray, processed, 255,
                        AdaptiveThresholdTypes.MeanC,
                        ThresholdTypes.BinaryInv,
                        11, 2);

                    // 5️⃣ Morfología: cerrar pequeños huecos en los dígitos
                    using (Mat kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new Size(2, 2)))
                    using (Mat closed = new Mat())
                    {
                        Cv2.MorphologyEx(processed, closed, MorphTypes.Close, kernel, iterations: 1);

                        // 6️⃣ Encontrar contornos y filtrar por área
                        Point[][] contours = Cv2.FindContoursAsArray(closed,
                            RetrievalModes.External,
                            ContourApproximationModes.ApproxSimple);

                        if (contours.Length == 0)
                        {
                            // 🆘 DEBUG: Guarda imagen para análisis
                            // Cv2.ImWrite($"debug_ocr_{DateTime.Now:HHmmss}.png", processed);
                            return 0.0;
                        }

                        // 7️⃣ Crear imagen limpia solo con contornos válidos
                        using (Mat cleanImage = Mat.Zeros(processed.Size(), MatType.CV_8UC1))
                        {
                            foreach (var contour in contours)
                            {
                                double area = Cv2.ContourArea(contour);
                                // Filtrar ruido (<10) y elementos muy grandes (>80% del ROI)
                                if (area > 10 && area < (roiWidth * roiHeight * 0.8))
                                {
                                    Cv2.DrawContours(cleanImage, new[] { contour }, -1, Scalar.White, -1);
                                }
                            }

                            // 8️⃣ OCR con Tesseract - CONFIGURACIÓN CORREGIDA
                            string tessdataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tessdata");

                            // Verificar que existe la carpeta tessdata
                            if (!Directory.Exists(tessdataPath))
                            {
                                System.Diagnostics.Debug.WriteLine($"⚠️ Carpeta tessdata no encontrada: {tessdataPath}");
                                return 0.0;
                            }

                            string tempPath = Path.Combine(Path.GetTempPath(), $"ocr_{Guid.NewGuid()}.png");
                            try
                            {
                                Cv2.ImWrite(tempPath, cleanImage);

                                using (var engine = new TesseractEngine(tessdataPath, "eng", EngineMode.Default))
                                {
                                    // ✅ Whitelist: solo dígitos y punto decimal
                                    engine.SetVariable("tessedit_char_whitelist", "0123456789.");

                                    // ✅ PageSegMode 6 = "Assume a single uniform block of text" (IDEAL para números)
                                    engine.SetVariable("tessedit_pageseg_mode", "6");

                                    // ✅ Mejorar precisión en dígitos
                                    engine.SetVariable("tessedit_do_invert", "0");

                                    using (var img = Pix.LoadFromFile(tempPath))
                                    using (var page = engine.Process(img))
                                    {
                                        string textoCrudo = page.GetText().Trim();
                                        System.Diagnostics.Debug.WriteLine($"🔍 OCR Raw: '{textoCrudo}'");

                                        // Limpiar texto: solo números y punto
                                        string textoLimpio = new string(textoCrudo
                                            .Where(c => char.IsDigit(c) || c == '.').ToArray());

                                        double peso = 0.0;

                                        if (!string.IsNullOrEmpty(textoLimpio) &&
                                            double.TryParse(textoLimpio,
                                                System.Globalization.NumberStyles.Number,
                                                System.Globalization.CultureInfo.InvariantCulture,
                                                out peso) &&
                                            peso > 0 && peso <= 500) // ✅ Rango ampliado para básculas reales
                                        {
                                            // ✅ ÉXITO: Mostrar peso en el frame principal
                                            Cv2.PutText(frame, $"PESO: {peso:F1}g",
                                                new Point(10, frame.Height - 20),
                                                HersheyFonts.HersheySimplex, 1.2, new Scalar(0, 255, 0), 2);

                                            return peso;
                                        }
                                        else
                                        {
                                            System.Diagnostics.Debug.WriteLine($"⚠️ Peso inválido: '{textoLimpio}' -> {peso}");
                                        }
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"❌ Error en OCR: {ex.Message}");
                            }
                            finally
                            {
                                try { File.Delete(tempPath); } catch { }
                            }
                        }
                    }
                }
                return 0.0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Excepción en LeerPesoBascula: {ex}");
                return 0.0;
            }
        }


        // ✅ Conversión Mat a BitmapSource (sin OpenCvSharp.Extensions)
        private BitmapSource MatToBitmapSource(Mat mat)
        {
            using (var ms = new MemoryStream())
            {
                // ✅ CORREGIDO: Usar array de bytes con 'out'
                Cv2.ImEncode(".bmp", mat, out byte[] data);
                ms.Write(data, 0, data.Length);
                ms.Seek(0, SeekOrigin.Begin);

                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.StreamSource = ms;
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();

                return bitmap;
            }
        }

        // ✅ CLASIFICACIÓN POR PESO (estándar internacional)
        private string ClasificarPorPeso(double pesoGramos)
        {
            if (pesoGramos >= 70) return "Jumbo";
            if (pesoGramos >= 65) return "AAA";
            if (pesoGramos >= 60) return "AA";
            if (pesoGramos >= 55) return "A";
            if (pesoGramos >= 50) return "B";
            return "C";
        }

        private void ActualizarContadoresUI()
        {
            Dispatcher.Invoke(() =>
            {
                txtJumbo.Text = $"Jumbo: {_totalJumbo}";
                txtAAA.Text = $"AAA: {_totalAAA}";
                txtAA.Text = $"AA: {_totalAA}";
                txtA.Text = $"A: {_totalA}";
                txtB.Text = $"B: {_totalB}";
                txtC.Text = $"C: {_totalC}";
                txtTotal.Text = $"Total: {_totalJumbo + _totalAAA + _totalAA + _totalA + _totalB + _totalC}";
            });
        }

        // ✅ REGISTRAR HUEVO ACTUAL (basado en peso de báscula)
        private void BtnRegistrar_Click(object sender, RoutedEventArgs e)
        {
            if (_pesoBasculaGramos <= 0)
            {
                MessageBox.Show("No se detectó peso en la báscula. Coloque un huevo.",
                    "Sin Peso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string categoria = ClasificarPorPeso(_pesoBasculaGramos);

            _huevosDetectadosAhora.Add(new EggInfo
            {
                Categoria = categoria,
                Peso = _pesoBasculaGramos
            });

            // ✅ Acumular contadores
            switch (categoria)
            {
                case "Jumbo": _totalJumbo++; break;
                case "AAA": _totalAAA++; break;
                case "AA": _totalAA++; break;
                case "A": _totalA++; break;
                case "B": _totalB++; break;
                case "C": _totalC++; break;
            }

            string registro = $"Huevo #{_huevosDetectadosAhora.Count}: {_pesoBasculaGramos:F1}g - {categoria}";
            _historialDetecciones.Add(registro);

            ActualizarContadoresUI();
            ActualizarUI();

            MessageBox.Show($"✅ Registrado: {registro}", "Éxito",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // ✅ GUARDAR TODO EN BASE DE DATOS
        private void BtnGuardarTodo_Click(object sender, RoutedEventArgs e)
        {
            int totalAcumulado = _totalJumbo + _totalAAA + _totalAA + _totalA + _totalB + _totalC;

            if (totalAcumulado == 0)
            {
                MessageBox.Show("No hay huevos acumulados para guardar.",
                    "Sin Datos", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string loteSeleccionado = ObtenerIdLoteSeleccionado();

            try
            {
                var nuevoRegistro = new ProduccionModel
                {
                    Id = 0,
                    Fecha = DateTime.Now,
                    Lote = loteSeleccionado,
                    Jumbo = _totalJumbo,
                    AAA = _totalAAA,
                    AA = _totalAA,
                    A = _totalA,
                    B = _totalB,
                    C = _totalC
                };

                ProduccionService.GuardarProduccion(nuevoRegistro);

                string mensaje = $"✅ Se guardó UNA SOLA FILA con {totalAcumulado} huevo(s):\n\n";
                mensaje += $"Lote: {loteSeleccionado}\n";
                mensaje += $"Huevos registrados: {_huevosDetectadosAhora.Count}\n\n";
                if (_totalJumbo > 0) mensaje += $"  🥚 Jumbo: {_totalJumbo}\n";
                if (_totalAAA > 0) mensaje += $"  🥚 AAA: {_totalAAA}\n";
                if (_totalAA > 0) mensaje += $"  🥚 AA: {_totalAA}\n";
                if (_totalA > 0) mensaje += $"  🥚 A: {_totalA}\n";
                if (_totalB > 0) mensaje += $"  🥚 B: {_totalB}\n";
                if (_totalC > 0) mensaje += $"  🥚 C: {_totalC}\n";

                MessageBox.Show(mensaje, "Guardado Exitoso",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                // ✅ Resetear contadores
                _totalJumbo = 0; _totalAAA = 0; _totalAA = 0;
                _totalA = 0; _totalB = 0; _totalC = 0;
                _huevosDetectadosAhora.Clear();
                _historialDetecciones.Clear();

                ActualizarContadoresUI();
                ActualizarEstadoBotones(_isRunning);
                ActualizarUI();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error al guardar: {ex.Message}",
                    "Error de Base de Datos", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnDetenerCamara_Click(object sender, RoutedEventArgs e)
        {
            _isRunning = false;

            if (_cameraThread != null && _cameraThread.IsAlive)
            {
                _cameraThread.Join(1000);
            }

            Thread.Sleep(100);

            try
            {
                if (_capture != null)
                {
                    if (_capture.IsOpened())
                        _capture.Release();
                    _capture.Dispose();
                    _capture = null;
                }
            }
            catch (ObjectDisposedException) { }

            Dispatcher.Invoke(() =>
            {
                imgCamara.Source = null;
                ActualizarEstadoBotones(false);
            });
        }


        protected override void OnClosed(EventArgs e)
        {
            _isRunning = false;

            if (_cameraThread != null && _cameraThread.IsAlive)
            {
                _cameraThread.Join(1000);
            }

            try
            {
                if (_capture != null)
                {
                    if (_capture.IsOpened())
                        _capture.Release();
                    _capture.Dispose();
                    _capture = null;
                }
            }
            catch (ObjectDisposedException) { }

            base.OnClosed(e);
        }
        // ✅ Botón Recargar Lotes
        private void BtnRecargarLotes_Click(object sender, RoutedEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine("🔄 Recargando lotes manualmente...");

            // ✅ Forzar recarga desde la base de datos
            try
            {
                // Si tienes un método para recargar desde BD, llámalo aquí
                // Ejemplo: LoteService.RecargarDesdeBD();

                CargarLotes();

                if (cmbLotes.IsEnabled && cmbLotes.Items.Count > 0)
                {
                    MessageBox.Show("✅ Lotes recargados correctamente",
                        "Éxito",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("⚠️ Sigue sin haber lotes disponibles.\n\n" +
                        "Ve al módulo de 'Lotes' y:\n" +
                        "1. Registra al menos un lote\n" +
                        "2. O activa un lote existente",
                        "Sin Lotes",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error al recargar: {ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}