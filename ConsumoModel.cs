using System;

namespace login
{
    public class ConsumoModel
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public string Lote { get; set; } = string.Empty;
        public string Alimento { get; set; } = string.Empty;
        public double CantidadKg { get; set; }
    }
}