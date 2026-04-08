using System;

namespace login
{
    public class MuerteModel
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public string Lote { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public string Causa { get; set; } = string.Empty;
    }
}