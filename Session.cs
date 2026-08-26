// Session.cs
namespace login
{
    public static class Session
    {
        public static Usuario? UsuarioActual { get; set; }

        public static bool EsAdministrador => UsuarioActual?.Rol == "Administrador";
        public static bool EsAprendiz => UsuarioActual?.Rol == "Aprendiz";
        public static bool EsVisitante => UsuarioActual?.Rol == "Visitante";

        public static bool PuedeEliminar => EsAdministrador;
        public static bool EsSoloLectura => EsVisitante;
    }
}