using System;

namespace login
{
    public class Tratamiento
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public string Lote { get; set; } = string.Empty;
        public string Galpon { get; set; } = string.Empty;  // ✅ Se llena desde Lote
        public string Nombre { get; set; } = string.Empty;
        public string Estado { get; set; } = "Pendiente";
        public string Descripcion { get; set; } = string.Empty;
    }
}