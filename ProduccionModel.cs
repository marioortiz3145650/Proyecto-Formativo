using System;

namespace login
{
    public class ProduccionModel
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public string Lote { get; set; } = string.Empty;

        // ✅ Categorías de huevos
        public int Jumbo { get; set; }
        public int AAA { get; set; }
        public int AA { get; set; }
        public int A { get; set; }
        public int B { get; set; }
        public int C { get; set; }

        // ✅ Totales calculados (se guardan en BD)
        public int TotalHuevos { get; set; }
        public int HuevosBuenos { get; set; }
        public int HuevosRotos { get; set; }

        // Auditoria
        public int? UsuarioId { get; set; }
        public string UsuarioNombre { get; set; } = string.Empty;
    }
}