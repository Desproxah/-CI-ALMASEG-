using System;
using System.Configuration;
using System.Net;
using System.Net.Mail;

namespace CIAlmaseg.Clases
{
    /* Envío de correos electrónicos por SMTP.
       La configuración vive en App.config (appSettings) y puede
       sobrescribirse con variables de entorno:

         CIALMASEG_SMTP_HOST     Servidor SMTP (p. ej. smtp.gmail.com)
         CIALMASEG_SMTP_PUERTO   Puerto (por defecto 587)
         CIALMASEG_SMTP_USUARIO  Usuario / correo de envío
         CIALMASEG_SMTP_CLAVE    Contraseña o contraseña de aplicación
         CIALMASEG_SMTP_DESDE    Dirección que aparece como remitente
         CIALMASEG_CORREO_ADMIN  Correo del administrador (destinatario)

       Si el SMTP no está configurado, la aplicación sigue funcionando:
       genera el PDF y avisa que falta configurar el correo. */
    public static class CorreoService
    {
        public static string Host { get; private set; }
        public static int Puerto { get; private set; }
        public static string Usuario { get; private set; }
        public static string Clave { get; private set; }
        public static string Desde { get; private set; }
        public static string CorreoAdmin { get; private set; }

        static CorreoService()
        {
            Host = Leer("CorreoSmtpHost", "CIALMASEG_SMTP_HOST", string.Empty);
            Desde = Leer("CorreoSmtpDesde", "CIALMASEG_SMTP_DESDE", string.Empty);
            Usuario = Leer("CorreoSmtpUsuario", "CIALMASEG_SMTP_USUARIO", string.Empty);
            Clave = Leer("CorreoSmtpClave", "CIALMASEG_SMTP_CLAVE", string.Empty);
            CorreoAdmin = Leer("CorreoAdmin", "CIALMASEG_CORREO_ADMIN", "admin@cialmaseg.com");

            int puerto;
            string textoPuerto = Leer("CorreoSmtpPuerto", "CIALMASEG_SMTP_PUERTO", "587");
            Puerto = int.TryParse(textoPuerto, out puerto) && puerto > 0 ? puerto : 587;
        }

        private static string Leer(string claveApp, string claveEnv, string defecto)
        {
            string variable = Environment.GetEnvironmentVariable(claveEnv);

            if (!string.IsNullOrWhiteSpace(variable))
            {
                return variable.Trim();
            }

            string valor = ConfigurationManager.AppSettings[claveApp];
            return string.IsNullOrWhiteSpace(valor) ? defecto : valor.Trim();
        }

        public static bool EstaConfigurado
        {
            get { return !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(Desde); }
        }

        /* Mensaje claro para cuando falta la configuración. */
        public static string MensajeSinConfigurar
        {
            get
            {
                return "El correo saliente (SMTP) aún no está configurado. " +
                       "El PDF se generó correctamente; para enviarlo por correo " +
                       "completa los datos en App.config o en las variables de " +
                       "entorno CIALMASEG_SMTP_* (ver README).";
            }
        }

        /* Destinatarios válidos, sin duplicados ni vacíos. */
        private static string[] LimpiarDestinatarios(string[] destinatarios)
        {
            System.Collections.Generic.List<string> lista =
                new System.Collections.Generic.List<string>();

            if (destinatarios != null)
            {
                foreach (string correo in destinatarios)
                {
                    if (!string.IsNullOrWhiteSpace(correo) &&
                        correo.Contains("@") &&
                        !lista.Exists(c => string.Equals(c, correo, StringComparison.OrdinalIgnoreCase)))
                    {
                        lista.Add(correo.Trim());
                    }
                }
            }

            return lista.ToArray();
        }

        public static void Enviar(string asunto, string cuerpoHtml, string rutaAdjunto,
            params string[] destinatarios)
        {
            if (!EstaConfigurado)
            {
                throw new InvalidOperationException(MensajeSinConfigurar);
            }

            string[] destinos = LimpiarDestinatarios(destinatarios);

            if (destinos.Length == 0)
            {
                throw new InvalidOperationException(
                    "No hay destinatarios con correo electrónico válido.");
            }

            using (MailMessage mensaje = new MailMessage())
            {
                mensaje.From = new MailAddress(Desde);
                mensaje.Subject = asunto;
                mensaje.Body = cuerpoHtml;
                mensaje.IsBodyHtml = true;

                foreach (string destino in destinos)
                {
                    mensaje.To.Add(destino);
                }

                if (!string.IsNullOrWhiteSpace(rutaAdjunto) && System.IO.File.Exists(rutaAdjunto))
                {
                    mensaje.Attachments.Add(new Attachment(rutaAdjunto));
                }

                using (SmtpClient cliente = new SmtpClient(Host, Puerto))
                {
                    cliente.EnableSsl = true;
                    cliente.DeliveryMethod = SmtpDeliveryMethod.Network;

                    if (!string.IsNullOrWhiteSpace(Usuario))
                    {
                        cliente.Credentials = new NetworkCredential(Usuario, Clave);
                    }

                    cliente.Send(mensaje);
                }
            }
        }
    }
}
