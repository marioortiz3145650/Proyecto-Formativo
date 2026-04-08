using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace login
{
    public partial class InventarioView : UserControl
    {
        private readonly InventarioService service = new();
        private string ultimoReporteSeleccionado = "";

        public InventarioView()
        {
            InitializeComponent();
            Loaded += (s, e) => CargarInventario();
            IsVisibleChanged += (s, e) => { if (IsVisible) CargarInventario(); };
        }

        private void CargarInventario()
        {
            try
            {
                int gallinas = service.ObtenerTotalGallinas();
                int huevos = service.ObtenerTotalHuevosConDebug();
                double alimento = service.ObtenerAlimentoDisponible();

                txtTotalGallinas.Text = gallinas.ToString("N0");
                txtTotalHuevos.Text = huevos.ToString("N0");
                txtAlimentoDisponible.Text = alimento.ToString("0.00") + " kg";

                var lotes = service.ObtenerLotesActivos();
                if (!lotes.Any()) { txtSinLotes.Visibility = Visibility.Visible; lstLotes.Visibility = Visibility.Collapsed; }
                else { txtSinLotes.Visibility = Visibility.Collapsed; lstLotes.Visibility = Visibility.Visible; lstLotes.ItemsSource = lotes; }

                var alimentos = service.ObtenerAlimentos();
                if (!alimentos.Any()) { txtSinAlimentos.Visibility = Visibility.Visible; lstAlimentos.Visibility = Visibility.Collapsed; }
                else { txtSinAlimentos.Visibility = Visibility.Collapsed; lstAlimentos.Visibility = Visibility.Visible; lstAlimentos.ItemsSource = alimentos; }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ========== EVENTOS DE FECHAS ==========
        private void DatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!string.IsNullOrEmpty(ultimoReporteSeleccionado) &&
                dpFechaDesde.SelectedDate.HasValue &&
                dpFechaHasta.SelectedDate.HasValue)
            {
                ActualizarVistaPreviaActual();
            }
        }

        private void ActualizarVistaPreviaActual()
        {
            switch (ultimoReporteSeleccionado)
            {
                case "Lotes": BtnReporteLotes_Click(null, null); break;
                case "Alimento": BtnReporteAlimento_Click(null, null); break;
                case "Produccion": BtnReporteProduccion_Click(null, null); break;
                case "Mortalidad": BtnReporteMortalidad_Click(null, null); break;
            }
        }

        // ========== BOTONES DE REPORTES ==========
        private void BtnReporteLotes_Click(object sender, RoutedEventArgs e)
        {
            ultimoReporteSeleccionado = "Lotes";
            txtTituloReporte.Text = "🐣 Lotes Activos - Vista Previa";
            var datos = service.ObtenerLotesActivosParaReporte(dpFechaDesde.SelectedDate, dpFechaHasta.SelectedDate);
            MostrarVistaPrevia(datos);
        }

        private void BtnReporteAlimento_Click(object sender, RoutedEventArgs e)
        {
            ultimoReporteSeleccionado = "Alimento";
            txtTituloReporte.Text = "🌽 Consumo de Alimento - Vista Previa";
            var datos = service.ObtenerConsumoAlimentoParaReporte(dpFechaDesde.SelectedDate, dpFechaHasta.SelectedDate);
            MostrarVistaPrevia(datos);
        }

        private void BtnReporteProduccion_Click(object sender, RoutedEventArgs e)
        {
            ultimoReporteSeleccionado = "Produccion";
            txtTituloReporte.Text = "🥚 Producción por Lote - Vista Previa";
            var datos = service.ObtenerProduccionPorLoteParaReporte(dpFechaDesde.SelectedDate, dpFechaHasta.SelectedDate);
            MostrarVistaPrevia(datos);
        }

        private void BtnReporteMortalidad_Click(object sender, RoutedEventArgs e)
        {
            ultimoReporteSeleccionado = "Mortalidad";
            txtTituloReporte.Text = "💀 Mortalidad - Vista Previa";
            var datos = service.ObtenerMortalidadParaReporte(dpFechaDesde.SelectedDate, dpFechaHasta.SelectedDate);
            MostrarVistaPrevia(datos);
            foreach (var column in dgVistaPrevia.Columns)
            {
                if (column.Header?.ToString() == "Observaciones")
                {
                    column.Visibility = Visibility.Collapsed;
                }
            }
        }

        private void MostrarVistaPrevia(object datos)
        {
            if (datos == null)
            {
                dgVistaPrevia.ItemsSource = null;
                txtSinDatosReporte.Visibility = Visibility.Visible;
                BtnExportarFilaPDF.IsEnabled = false;
                BtnExportarFilaExcel.IsEnabled = false;
                return;
            }

            dgVistaPrevia.ItemsSource = datos as System.Collections.IEnumerable;
            txtSinDatosReporte.Visibility = Visibility.Collapsed;
        }

        // ========== SELECCIÓN DE FILA ==========
        private void dgVistaPrevia_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            bool haySeleccion = dgVistaPrevia.SelectedItem != null;
            BtnExportarFilaPDF.IsEnabled = haySeleccion;
            BtnExportarFilaExcel.IsEnabled = haySeleccion;
        }

        // ========== EXPORTACIÓN GENERAL ==========
        private void BtnExportarPDF_Click(object sender, RoutedEventArgs e) => ExportarReporte("PDF");
        private void BtnExportarExcel_Click(object sender, RoutedEventArgs e) => ExportarReporte("Excel");
        private void ExportarReportePDF(object datos, string titulo, string filePath)
        {
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(30);

                    // ✅ Estilos globales para TODA la página (incluye footer)
                    page.DefaultTextStyle(x => x
                        .FontSize(9)
                        .FontColor(QuestPDF.Helpers.Colors.Black));

                    // Header del documento
                    page.Header().Column(header =>
                    {
                        header.Item()
                            .Text(titulo.Replace(" - Vista Previa", ""))
                            .FontSize(18)
                            .Bold()
                            .FontColor(QuestPDF.Helpers.Colors.Green.Medium)
                            .AlignCenter();

                        header.Item()
                            .PaddingTop(10)
                            .Text($"Generado: {DateTime.Now:dd/MM/yyyy HH:mm}")
                            .FontSize(10)
                            .FontColor(QuestPDF.Helpers.Colors.Grey.Medium)
                            .AlignCenter();

                        header.Item()
                            .PaddingTop(5)
                            .Text($"Período: {dpFechaDesde.SelectedDate:dd/MM/yyyy} al {dpFechaHasta.SelectedDate:dd/MM/yyyy}")
                            .FontSize(10)
                            .FontColor(QuestPDF.Helpers.Colors.Grey.Medium)
                            .AlignCenter();

                        header.Item()
                            .PaddingTop(15)
                            .BorderBottom(2)
                            .BorderColor(QuestPDF.Helpers.Colors.Green.Medium);
                    });

                    // Tabla de datos
                    page.Content()
                        .PaddingVertical(20)
                        .Table(table =>
                        {
                            var columns = new List<(string Nombre, System.Reflection.PropertyInfo Prop)>();

                            if (datos is System.Collections.IEnumerable enumerable)
                            {
                                var primerItem = enumerable.Cast<object>().FirstOrDefault();
                                if (primerItem != null)
                                {
                                    foreach (var prop in primerItem.GetType().GetProperties())
                                    {
                                        columns.Add((prop.Name, prop));
                                    }
                                }
                            }

                            table.ColumnsDefinition(columnsDef =>
                            {
                                for (int i = 0; i < columns.Count; i++)
                                {
                                    if (i == 0)
                                        columnsDef.ConstantColumn(60);
                                    else if (i == 1)
                                        columnsDef.ConstantColumn(100);
                                    else
                                        columnsDef.RelativeColumn();
                                }
                            });

                            table.Header(header =>
                            {
                                foreach (var col in columns)
                                {
                                    header.Cell()
                                        .Border(1)
                                        .BorderColor(QuestPDF.Helpers.Colors.Green.Medium)
                                        .Background(QuestPDF.Helpers.Colors.Green.Medium)
                                        .Padding(8)
                                        .Text(col.Nombre)
                                        .Bold()
                                        .FontSize(10)
                                        .FontColor(QuestPDF.Helpers.Colors.White)
                                        .AlignCenter();
                                }
                            });

                            if (datos is System.Collections.IEnumerable data)
                            {
                                foreach (var item in data)
                                {
                                    foreach (var col in columns)
                                    {
                                        var valor = col.Prop.GetValue(item);
                                        string textoValor = "N/A";

                                        if (valor is DateTime fecha)
                                        {
                                            textoValor = fecha.ToString("dd/MM/yyyy");
                                        }
                                        else if (valor != null)
                                        {
                                            textoValor = valor.ToString();
                                        }

                                        table.Cell()
                                            .BorderBottom(1)
                                            .BorderColor(QuestPDF.Helpers.Colors.Grey.Lighten2)
                                            .Padding(8)
                                            .Text(textoValor)
                                            .FontSize(9)
                                            .AlignCenter()
                                            .WrapAnywhere(false);
                                    }
                                }
                            }
                        });

                    // ✅ Footer ÚNICO - Una sola llamada
                    page.Footer().Column(footer =>
                    {
                        footer.Item()
                            .PaddingTop(10)
                            .PaddingBottom(5)
                            .AlignCenter()
                            .Text("layingHens - Sistema de Gestión Avícola")
                            .FontSize(9)
                            .FontColor(QuestPDF.Helpers.Colors.Grey.Medium);

                        footer.Item()
                            .AlignCenter()
                            .Text(t =>
                            {
                                t.CurrentPageNumber();
                                t.Span(" de ");
                                t.TotalPages();
                            });
                        // ✅ Sin .FontSize() después - usa DefaultTextStyle de la página
                    });
                });
            })
            .GeneratePdf(filePath);
        }

        private void ExportarReporte(string formato)
        {
            try
            {
                if (!dpFechaDesde.SelectedDate.HasValue || !dpFechaHasta.SelectedDate.HasValue)
                {
                    MessageBox.Show("⚠️ Selecciona fechas", "Fechas", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (dgVistaPrevia.ItemsSource == null)
                {
                    MessageBox.Show("⚠️ Genera un reporte primero", "Sin datos", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "Reportes_layingHens");
                Directory.CreateDirectory(folder);
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string reporteTipo = txtTituloReporte.Text.Split('-')[0].Trim().Replace(" ", "_").Replace("🐣", "").Replace("🌽", "").Replace("🥚", "").Replace("💀", "").Trim();
                string fileName = $"Reporte_{reporteTipo}_{timestamp}";

                if (formato == "PDF")
                {
                    string filePath = Path.Combine(folder, $"{fileName}.pdf");
                    ExportarReportePDF(dgVistaPrevia.ItemsSource, txtTituloReporte.Text, filePath);
                    MessageBox.Show($"✅ PDF guardado:\n📁 {folder}", "Exportado", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else // Excel
                {
                    string filePath = Path.Combine(folder, $"{fileName}.xlsx");
                    ExportarAExcelReal(dgVistaPrevia.ItemsSource, filePath, txtTituloReporte.Text);
                    MessageBox.Show($"✅ Excel guardado:\n📁 {folder}", "Exportado", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportarAExcelReal(object datos, string filePath, string titulo)
        {
            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Reporte");
                ws.Cell(1, 1).Value = titulo.Replace(" - Vista Previa", "");
                ws.Cell(1, 1).Style.Font.SetBold();
                ws.Cell(1, 1).Style.Font.SetFontSize(16);

                int fila = 3;
                bool first = true;
                if (datos is System.Collections.IEnumerable enumerable)
                {
                    foreach (var item in enumerable)
                    {
                        if (first)
                        {
                            int c = 1;
                            foreach (var p in item.GetType().GetProperties())
                            {
                                ws.Cell(fila, c).Value = p.Name;
                                ws.Cell(fila, c).Style.Font.SetBold();
                                ws.Cell(fila, c).Style.Fill.SetBackgroundColor(XLColor.LightGray);
                                c++;
                            }
                            fila++;
                            first = false;
                        }
                        int col = 1;
                        foreach (var prop in item.GetType().GetProperties())
                        {
                            ws.Cell(fila, col).Value = prop.GetValue(item)?.ToString() ?? "";
                            col++;
                        }
                        fila++;
                    }
                }
                ws.Columns().AdjustToContents();
                wb.SaveAs(filePath);
            }
        }
        // ========== EXPORTAR FILA SELECCIONADA - PDF ==========
        private void BtnExportarFilaPDF_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (dgVistaPrevia.SelectedItem == null)
                {
                    MessageBox.Show("⚠️ Selecciona una fila primero", "Sin selección",
                                  MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var datos = dgVistaPrevia.SelectedItem;
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "Reportes_layingHens");
                Directory.CreateDirectory(folder);
                string fileName = $"Registro_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                string filePath = Path.Combine(folder, fileName);

                Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Margin(40);

                        // ✅ Header único
                        page.Header().Column(header =>
                        {
                            header.Item()
                                .Text("REGISTRO EXPORTADO")
                                .FontSize(20)
                                .Bold()
                                .FontColor(QuestPDF.Helpers.Colors.Green.Medium)
                                .AlignCenter();

                            header.Item()
                                .PaddingTop(5)
                                .Text($"{DateTime.Now:dd/MM/yyyy HH:mm:ss}")
                                .FontSize(12)
                                .FontColor(QuestPDF.Helpers.Colors.Grey.Medium)
                                .AlignCenter();

                            header.Item()
                                .PaddingTop(10)
                                .PaddingBottom(10)
                                .BorderBottom(2)
                                .BorderColor(QuestPDF.Helpers.Colors.Green.Medium);
                        });

                        // Contenido
                        page.Content()
                            .PaddingVertical(20)
                            .Column(column =>
                            {
                                foreach (var prop in datos.GetType().GetProperties())
                                {
                                    var nombre = prop.Name;
                                    var valor = prop.GetValue(datos)?.ToString() ?? "N/A";

                                    column.Item().Row(row =>
                                    {
                                        row.RelativeItem(1)
                                            .Text($"{nombre}:")
                                            .FontSize(12)
                                            .Bold()
                                            .FontColor(QuestPDF.Helpers.Colors.Grey.Medium);

                                        row.RelativeItem(2)
                                            .Text(valor)
                                            .FontSize(12)
                                            .FontColor(QuestPDF.Helpers.Colors.Black);
                                    });

                                    column.Item()
                                        .PaddingTop(8)
                                        .PaddingBottom(8)
                                        .BorderBottom(1)
                                        .BorderColor(QuestPDF.Helpers.Colors.Grey.Lighten2);
                                }
                            });

                        // ✅ Footer único
                        page.Footer()
                            .AlignCenter()
                            .Text($"Generado por layingHens - {DateTime.Now:dd/MM/yyyy}")
                            .FontSize(10)
                            .FontColor(QuestPDF.Helpers.Colors.Grey.Medium);
                    });
                })
                .GeneratePdf(filePath);

                MessageBox.Show($"✅ PDF guardado:\n📁 {folder}", "Exportado",
                              MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error: {ex.Message}", "Error",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ========== EXPORTAR FILA SELECCIONADA - Excel ==========
        private void BtnExportarFilaExcel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (dgVistaPrevia.SelectedItem == null)
                {
                    MessageBox.Show("⚠️ Selecciona una fila primero", "Sin selección", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var datos = dgVistaPrevia.SelectedItem;
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "Reportes_layingHens");
                Directory.CreateDirectory(folder);
                string fileName = $"Registro_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                string filePath = Path.Combine(folder, fileName);

                using (var wb = new XLWorkbook())
                {
                    var ws = wb.Worksheets.Add("Registro");
                    ws.Cell(1, 1).Value = "REGISTRO EXPORTADO";
                    ws.Cell(1, 1).Style.Font.SetBold();
                    ws.Cell(1, 1).Style.Font.SetFontSize(14);

                    int fila = 3;
                    foreach (var prop in datos.GetType().GetProperties())
                    {
                        ws.Cell(fila, 1).Value = prop.Name;
                        ws.Cell(fila, 1).Style.Font.SetBold();
                        ws.Cell(fila, 2).Value = prop.GetValue(datos)?.ToString() ?? "N/A";
                        fila++;
                    }

                    ws.Columns(1, 2).AdjustToContents();
                    ws.Column(1).Width = 25;
                    ws.Column(2).Width = 40;
                    wb.SaveAs(filePath);
                }

                MessageBox.Show($"✅ Excel guardado:\n📁 {folder}", "Exportado", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ========== EXPORTAR TODOS LOS LOTES ==========
        private void BtnExportarTodosLotes_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var lotes = service.ObtenerLotesActivos();
                if (!lotes.Any()) { MessageBox.Show("⚠️ No hay lotes", "Sin datos", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "Reportes_layingHens");
                Directory.CreateDirectory(folder);
                string filePath = Path.Combine(folder, $"Todos_Lotes_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");

                using (var wb = new XLWorkbook())
                {
                    var ws = wb.Worksheets.Add("Lotes");
                    ws.Cell(1, 1).Value = "TODOS LOS LOTES ACTIVOS";
                    ws.Cell(1, 1).Style.Font.SetBold();
                    ws.Cell(1, 1).Style.Font.SetFontSize(16);

                    int f = 3;
                    ws.Cell(f, 1).Value = "Galpón";
                    ws.Cell(f, 2).Value = "Raza";
                    ws.Cell(f, 3).Value = "Total Gallinas";
                    ws.Cell(f, 4).Value = "Edad";
                    ws.Cell(f, 5).Value = "Fecha Inicio";
                    var hdr = ws.Range(f, 1, f, 5);
                    hdr.Style.Font.SetBold();
                    hdr.Style.Fill.SetBackgroundColor(XLColor.LightGray);
                    f++;

                    foreach (var l in lotes)
                    {
                        ws.Cell(f, 1).Value = l.Galpon;
                        ws.Cell(f, 2).Value = l.Raza;
                        ws.Cell(f, 3).Value = l.TotalGallinas;
                        ws.Cell(f, 4).Value = l.EdadInicial;
                        ws.Cell(f, 5).Value = l.FechaInicio.ToString("dd/MM/yyyy");
                        f++;
                    }
                    ws.Columns().AdjustToContents();
                    wb.SaveAs(filePath);
                }
                MessageBox.Show($"✅ Exportado:\n{folder}", "Listo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show($"❌ Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        // ========== EXPORTAR TODOS LOS ALIMENTOS ==========
        private void BtnExportarTodosAlimentos_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var alimentos = service.ObtenerAlimentos();
                if (!alimentos.Any()) { MessageBox.Show("⚠️ No hay alimentos", "Sin datos", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "Reportes_layingHens");
                Directory.CreateDirectory(folder);
                string filePath = Path.Combine(folder, $"Inventario_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");

                using (var wb = new XLWorkbook())
                {
                    var ws = wb.Worksheets.Add("Alimentos");
                    ws.Cell(1, 1).Value = "INVENTARIO DE ALIMENTOS";
                    ws.Cell(1, 1).Style.Font.SetBold();
                    ws.Cell(1, 1).Style.Font.SetFontSize(16);

                    int f = 3;
                    ws.Cell(f, 1).Value = "Nombre";
                    ws.Cell(f, 2).Value = "Cantidad (kg)";
                    ws.Cell(f, 3).Value = "Precio/kg";
                    ws.Cell(f, 4).Value = "Total $";
                    ws.Cell(f, 5).Value = "Fecha";
                    var hdr = ws.Range(f, 1, f, 5);
                    hdr.Style.Font.SetBold();
                    hdr.Style.Fill.SetBackgroundColor(XLColor.LightGray);
                    f++;

                    foreach (var a in alimentos)
                    {
                        ws.Cell(f, 1).Value = a.Nombre;
                        ws.Cell(f, 2).Value = a.CantidadKg;
                        ws.Cell(f, 3).Value = a.PrecioKg;
                        ws.Cell(f, 4).Value = a.CantidadKg * a.PrecioKg;
                        ws.Cell(f, 5).Value = a.Fecha.ToString("dd/MM/yyyy");
                        f++;
                    }
                    ws.Columns().AdjustToContents();
                    wb.SaveAs(filePath);
                }
                MessageBox.Show($"✅ Exportado:\n{folder}", "Listo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show($"❌ Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
        public void OcultarBotonesAccion()
        {
            // Ocultar botones de exportación individual
            if (BtnExportarFilaPDF != null)
                BtnExportarFilaPDF.Visibility = Visibility.Collapsed;

            if (BtnExportarFilaExcel != null)
                BtnExportarFilaExcel.Visibility = Visibility.Collapsed;

            // Ocultar botones de exportar todos
            if (BtnExportarTodosLotes != null)
                BtnExportarTodosLotes.Visibility = Visibility.Collapsed;

            if (BtnExportarTodosAlimentos != null)
                BtnExportarTodosAlimentos.Visibility = Visibility.Collapsed;

            // Ocultar botones de exportación general
            if (BtnExportarPDF != null)
                BtnExportarPDF.Visibility = Visibility.Collapsed;

            if (BtnExportarExcel != null)
                BtnExportarExcel.Visibility = Visibility.Collapsed;
        }
    }
}