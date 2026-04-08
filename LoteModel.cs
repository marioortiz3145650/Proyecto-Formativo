using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace login
{
    public class LoteModel : INotifyPropertyChanged
    {
        private int _id;
        private string _galpon = string.Empty;
        private int _totalGallinas;
        private int _edadInicial;
        private string _raza = string.Empty;
        private DateTime _fechaInicio;
        private DateTime? _fechaFin;
        private bool _activo = true;

        // ✅ ID auto-generado (NO editable)
        public int Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(); }
        }

        // ✅ ELIMINADO: IdLote ya no existe

        public string Galpon
        {
            get => _galpon;
            set { _galpon = value; OnPropertyChanged(); }
        }

        public int TotalGallinas
        {
            get => _totalGallinas;
            set { _totalGallinas = value; OnPropertyChanged(); }
        }

        public int EdadInicial
        {
            get => _edadInicial;
            set { _edadInicial = value; OnPropertyChanged(); }
        }

        public string Raza
        {
            get => _raza;
            set { _raza = value; OnPropertyChanged(); }
        }

        public DateTime FechaInicio
        {
            get => _fechaInicio;
            set { _fechaInicio = value; OnPropertyChanged(); OnPropertyChanged(nameof(EdadSemanas)); }
        }

        public DateTime? FechaFin
        {
            get => _fechaFin;
            set { _fechaFin = value; OnPropertyChanged(); }
        }

        public bool Activo
        {
            get => _activo;
            set
            {
                if (_activo != value)
                {
                    _activo = value;
                    OnPropertyChanged();
                }
            }
        }

        // ✅ Propiedad calculada para mostrar en vista
        public string IdDisplay => $"#{Id}";

        public int EdadSemanas
        {
            get
            {
                if (FechaInicio == default) return EdadInicial;
                var semanasTranscurridas = (int)(DateTime.Today - FechaInicio).TotalDays / 7;
                return EdadInicial + semanasTranscurridas;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}