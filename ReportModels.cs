using System;

namespace login
{
    public class ReporteLoteDTO
    {
        public string Galpon { get; set; }
        public string Raza { get; set; }
        public int TotalGallinas { get; set; }
        public DateTime FechaInicio { get; set; }
        public string Estado { get; set; }
    }

    public class ReporteConsumoAlimentoDTO
    {
        public string Alimento { get; set; }
        public double CantidadKg { get; set; }
        public DateTime FechaRegistro { get; set; }
        public string Lote { get; set; }
    }

    public class ReporteProduccionDTO
    {
        public string Lote { get; set; }
        public DateTime Fecha { get; set; }
        public int Huevos { get; set; }
        public int Jumbo { get; set; }
        public int AAA { get; set; }
        public int AA { get; set; }
        public int A { get; set; }
        public int B { get; set; }
        public int C { get; set; }

        // ✅ Eliminar: HuevosDefectuosos y TasaPostura
    }

    public class ReporteMortalidadDTO
    {
        public string Lote { get; set; }
        public DateTime Fecha { get; set; }
        public int Cantidad { get; set; }
        public string Causa { get; set; }
        // public string Observaciones { get; set; }
    }
}