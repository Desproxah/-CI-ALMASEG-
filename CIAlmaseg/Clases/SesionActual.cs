namespace CIAlmaseg.Clases
{
    public static class SesionActual
    {
        public static int IdUsuario { get; private set; }
        public static string Nombre { get; private set; }
        public static string Correo { get; private set; }
        public static string Rol { get; private set; }

        public static bool EstaAutenticado
        {
            get { return IdUsuario > 0; }
        }

        public static bool EsAdministrador
        {
            get { return string.Equals(Rol, "ADMINISTRADOR", System.StringComparison.OrdinalIgnoreCase); }
        }

        public static bool EsVendedor
        {
            get { return string.Equals(Rol, "VENDEDOR", System.StringComparison.OrdinalIgnoreCase); }
        }

        /* Roles que pueden iniciar sesión en el panel de gestión.
           El catálogo no requiere sesión. */
        public static bool PuedeEntrarAlPanel(string rol)
        {
            return string.Equals(rol, "ADMINISTRADOR", System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(rol, "VENDEDOR", System.StringComparison.OrdinalIgnoreCase);
        }

        /* Módulos visibles en el menú según el rol autenticado. */
        public static bool PuedeVer(string modulo)
        {
            if (EsAdministrador)
            {
                return true;
            }

            if (EsVendedor)
            {
                switch ((modulo ?? string.Empty).ToLowerInvariant())
                {
                    case "inicio":
                    case "ventas":
                    case "productos":
                    case "categorias":
                    case "clientes":
                    case "reportes":
                        return true;
                    default:
                        return false;
                }
            }

            return false;
        }

        public static void Iniciar(int idUsuario, string nombre, string correo, string rol)
        {
            IdUsuario = idUsuario;
            Nombre = nombre;
            Correo = correo;
            Rol = rol;
        }

        public static void Cerrar()
        {
            IdUsuario = 0;
            Nombre = null;
            Correo = null;
            Rol = null;
        }

        public static string Iniciales()
        {
            return Tema.Iniciales(Nombre);
        }
    }
}
