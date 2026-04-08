using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using OxyPlot;
using OxyPlot.Series;
using OxyPlot.Axes;

namespace login
{
    public partial class DashboardView : UserControl
    {
        private readonly DashboardService service = new();
        private DispatcherTimer _refreshTimer;

        private readonly OxyColor[] ColoresDona = new[]
        {
            OxyColor.FromRgb(56, 142, 60),   // Verde oscuro
            OxyColor.FromRgb(102, 187, 106), // Verde medio
            OxyColor.FromRgb(129, 199, 132), // Verde claro
            OxyColor.FromRgb(165, 214, 167), // Verde muy claro
            OxyColor.FromRgb(200, 230, 201), // Verde pastel
            OxyColor.FromRgb(232, 245, 233)  // Verde muy pastel
        };

        public DashboardView()
        {
            InitializeComponent();

            // ✅ Cargar datos iniciales
            CargarDashboard();
            CargarGraficas();

            // ✅ Configurar refresco automático cada 30 segundos
            ConfigurarRefrescoAutomatico();
        }

        private void ConfigurarRefrescoAutomatico()
        {
            _refreshTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(30)
            };
            _refreshTimer.Tick += (s, e) => RefrescarDashboard();
            _refreshTimer.Start();
        }

        private void CargarDashboard()
        {
            
                // FILA 1 - Tarjetas principales
                txtGallinas.Text = service.ObtenerTotalGallinas().ToString("N0");
                txtHuevos.Text = service.ObtenerTotalHuevos().ToString("N0");
                txtConsumo.Text = service.ObtenerConsumoTotal().ToString("0.00") + " kg";
                txtMuertes.Text = service.ObtenerTotalMuertes().ToString("N0");

                // FILA 2 - Métricas adicionales
                txtLotesActivos.Text = service.ObtenerLotesActivos().ToString();
                txtTasaMortalidad.Text = service.ObtenerTasaMortalidad().ToString("0.00") + " %";
                txtProduccionHoy.Text = service.ObtenerProduccionHoy().ToString("N0");
                txtAlimentoDisponible.Text = service.ObtenerAlimentoDisponible().ToString("0.00") + " kg";
            
        }

        private void CargarGraficas()
        {
            
                var datosLinea = service.ObtenerProduccionUltimos7Dias();
                var datosDona = service.ObtenerDistribucionPorTipo();

                CargarGraficaLinea(datosLinea);
                CargarGraficaDona(datosDona);
            
        }

        private void CargarGraficaLinea(List<(string Fecha, int Cantidad)> datosLinea)
        {
            var model = new PlotModel
            {
                Background = OxyColors.Transparent,
                PlotAreaBorderColor = OxyColors.Transparent
            };

            if (datosLinea == null || datosLinea.Count == 0)
            {
                datosLinea = new List<(string, int)> { ("Sin datos", 0) };
            }

            var maximo = datosLinea.Max(d => d.Cantidad);
            var ejeYMax = maximo > 0 ? maximo * 1.15 : 100;

            var ejeY = new LinearAxis
            {
                Position = AxisPosition.Left,
                Minimum = 0,
                Maximum = ejeYMax,
                MajorGridlineStyle = LineStyle.Dot,
                MinorGridlineStyle = LineStyle.None,
                AxislineStyle = LineStyle.None,
                TickStyle = TickStyle.None,
                FontSize = 9,
                TextColor = OxyColor.FromRgb(100, 100, 100)
            };
            model.Axes.Add(ejeY);

            var ejeX = new CategoryAxis
            {
                Position = AxisPosition.Bottom,
                AxislineStyle = LineStyle.None,
                TickStyle = TickStyle.None,
                FontSize = 9,
                TextColor = OxyColor.FromRgb(100, 100, 100),
                Angle = 0
            };

            var linea = new LineSeries
            {
                Color = OxyColor.FromRgb(46, 125, 50),
                StrokeThickness = 2,
                MarkerType = MarkerType.Circle,
                MarkerSize = 5,
                MarkerFill = OxyColors.White,
                MarkerStroke = OxyColor.FromRgb(46, 125, 50),
                MarkerStrokeThickness = 2
            };

            for (int i = 0; i < datosLinea.Count; i++)
            {
                linea.Points.Add(new DataPoint(i, datosLinea[i].Cantidad));
                ejeX.Labels.Add(datosLinea[i].Fecha);
            }

            model.Series.Add(linea);
            model.Axes.Add(ejeX);

            ChartProduccion.Model = model;
            ChartProduccion.InvalidatePlot(true);
        }

        private void CargarGraficaDona(Dictionary<string, int> datosDona)
        {
            var model = new PlotModel
            {
                Background = OxyColors.Transparent
            };

            var serieDona = new PieSeries
            {
                StrokeThickness = 1,
                InnerDiameter = 0.5,
                StartAngle = -90,
                AngleSpan = 360,
                Font = "Segoe UI",
                FontSize = 10,
                LabelField = "Label"
                
            };

            if (datosDona == null || datosDona.Count == 0)
            {
                datosDona = new Dictionary<string, int> { { "Sin datos", 1 } };
            }

            int index = 0;
            foreach (var item in datosDona)
            {
                if (item.Value > 0)
                {
                    var slice = new PieSlice(item.Key, item.Value)
                    {
                        Fill = ColoresDona[index % ColoresDona.Length],
                        IsExploded = false,
                        
                    };
                    serieDona.Slices.Add(slice);
                    index++;
                }
            }

            // ✅ Si no hay datos, mostrar mensaje
            if (serieDona.Slices.Count == 0)
            {
                serieDona.Slices.Add(new PieSlice("Sin datos", 1)
                {
                    Fill = OxyColor.FromRgb(200, 200, 200),
                    IsExploded = false
                });
            }

            model.Series.Add(serieDona);
            ChartDistribucion.Model = model;
            ChartDistribucion.InvalidatePlot(true);
        }

        public void RefrescarDashboard()
        {
            
                CargarDashboard();
                CargarGraficas();
            
        }

        public void OnUnloaded()
        {
            _refreshTimer?.Stop();
            _refreshTimer = null;
        }
    }
}