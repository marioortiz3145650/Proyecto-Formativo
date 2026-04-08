using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;

namespace login
{
    public class SaludViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<Tratamiento> Tratamientos { get; } = new();

        public int TotalTratamientos => Tratamientos.Count;
        public int Aplicados => Tratamientos.Count(t => t.Estado == "Aplicado");
        public int Pendientes => Tratamientos.Count(t => t.Estado == "Pendiente");

        public SaludViewModel()
        {
            CargarDatos();
        }

        public void CargarDatos()
        {
            Tratamientos.Clear();
            foreach (var t in TratamientoService.Tratamientos)
                Tratamientos.Add(t);
        }

        public void GuardarDatos()
        {
            // Los cambios se guardan automáticamente en TratamientoService
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string prop) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }
}