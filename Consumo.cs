using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace login
{
    public class Consumo : INotifyPropertyChanged
    {
        private int _id;
        private DateTime _fecha;
        private string _lote = string.Empty;
        private string _alimento = string.Empty;
        private double _cantidadKg;

        // ✅ ID para PostgreSQL
        public int Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(); }
        }

        public DateTime Fecha
        {
            get => _fecha;
            set { _fecha = value; OnPropertyChanged(); }
        }

        public string Lote
        {
            get => _lote;
            set { _lote = value; OnPropertyChanged(); }
        }

        public string Alimento
        {
            get => _alimento;
            set { _alimento = value; OnPropertyChanged(); }
        }

        public double CantidadKg
        {
            get => _cantidadKg;
            set { _cantidadKg = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}