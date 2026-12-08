using System;
using System.Text.RegularExpressions;
using FormulaTickets.DataAccess;

namespace FormulaTickets.MVC.Helpers
{
    /// <summary>Pequeños helpers de presentación usados en las vistas.</summary>
    public static class Ui
    {
        /// <summary>Clase de Bootstrap para el badge de un estado de ticket.</summary>
        public static string ClaseEstado(string estado)
        {
            switch (estado)
            {
                case EstadoTicket.EnRevision: return "bg-info text-dark";
                case EstadoTicket.EnReparacion: return "bg-primary";
                case EstadoTicket.EsperandoRepuestos: return "bg-warning text-dark";
                case EstadoTicket.Terminado: return "bg-success";
                default: return "bg-secondary";
            }
        }

        public static string ClaseRol(string rol)
        {
            switch (rol)
            {
                case RolUsuario.Administrador: return "bg-danger";
                case RolUsuario.Mecanico: return "bg-primary";
                case RolUsuario.Cliente: return "bg-secondary";
                default: return "bg-light text-dark";
            }
        }

        public static string Dinero(decimal valor)
        {
            return "₡" + valor.ToString("N2");
        }

        public static string Fecha(DateTime? fecha)
        {
            return fecha.HasValue ? fecha.Value.ToString("dd/MM/yyyy") : "—";
        }

        public static string FechaHora(DateTime? fecha)
        {
            return fecha.HasValue ? fecha.Value.ToString("dd/MM/yyyy HH:mm") : "—";
        }

        /// <summary>Valor para un &lt;input type="date"&gt;.</summary>
        public static string FechaInput(DateTime? fecha)
        {
            return fecha.HasValue ? fecha.Value.ToString("yyyy-MM-dd") : "";
        }

        /// <summary>Solo los dígitos del teléfono, para enlaces tel: y WhatsApp.</summary>
        public static string Digitos(string telefono)
        {
            return string.IsNullOrWhiteSpace(telefono) ? "" : Regex.Replace(telefono, @"\D", "");
        }

        /// <summary>
        /// Número para wa.me (requiere código de país). Si el teléfono tiene 8 dígitos
        /// se asume Costa Rica y se antepone 506.
        /// </summary>
        public static string WhatsApp(string telefono)
        {
            var d = Digitos(telefono);
            return d.Length == 8 ? "506" + d : d;
        }

        public static string Vehiculo(Vehiculo v)
        {
            if (v == null) return "";
            var s = v.VehiculoSpecs;
            return v.placa + (s == null ? "" : " — " + s.marca + " " + s.modelo + " " + s.anio);
        }
    }
}
