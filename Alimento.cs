using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace login
{
    public class Alimento : INotifyPropertyChanged
    {
        private int _id;
        private string _nombre = string.Empty;
        private double _cantidadKg;
        private double _precioKg;
        private DateTime _fecha;

        public int Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(); }
        }

        public string Nombre
        {
            get => _nombre;
            set { _nombre = value; OnPropertyChanged(); }
        }

        public double CantidadKg
        {
            get => _cantidadKg;
            set { _cantidadKg = value; OnPropertyChanged(); OnPropertyChanged(nameof(PrecioTotal)); }
        }

        public double PrecioKg
        {
            get => _precioKg;
            set { _precioKg = value; OnPropertyChanged(); OnPropertyChanged(nameof(PrecioTotal)); }
        }

        public DateTime Fecha
        {
            get => _fecha;
            set { _fecha = value; OnPropertyChanged(); }
        }

        // ✅ Propiedad calculada
        public double PrecioTotal => CantidadKg * PrecioKg;

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}