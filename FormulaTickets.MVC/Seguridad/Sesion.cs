using System;
using System.Linq;
using System.Security.Principal;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using FormulaTickets.DataAccess;

namespace FormulaTickets.MVC.Seguridad
{
    /// <summary>Datos del usuario que inició sesión (se leen de la BD en cada petición).</summary>
    public class UsuarioSesion
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Correo { get; set; }
        public string Rol { get; set; }
        public int? IdCliente { get; set; }

        public bool EsAdministrador { get { return Rol == RolUsuario.Administrador; } }
        public bool EsMecanico { get { return Rol == RolUsuario.Mecanico; } }
        public bool EsCliente { get { return Rol == RolUsuario.Cliente; } }

        /// <summary>Administrador o mecánico.</summary>
        public bool EsPersonal { get { return EsAdministrador || EsMecanico; } }
    }

    /// <summary>Principal con el rol del usuario; lo usa [Authorize(Roles = ...)].</summary>
    public class PrincipalTaller : GenericPrincipal
    {
        public UsuarioSesion Usuario { get; private set; }

        public PrincipalTaller(IIdentity identity, UsuarioSesion usuario)
            : base(identity, new[] { usuario.Rol })
        {
            Usuario = usuario;
        }
    }

    /// <summary>
    /// Autenticación por cookie (Forms Authentication). La cookie solo guarda el id del usuario;
    /// el rol se vuelve a leer de la BD en cada petición, así que si el administrador cambia
    /// el rol o elimina a alguien, el cambio aplica de inmediato.
    /// </summary>
    public static class Sesion
    {
        public static void Iniciar(Usuario usuario, bool recordar)
        {
            var ahora = DateTime.Now;
            var ticket = new FormsAuthenticationTicket(
                1, usuario.correo, ahora,
                ahora.Add(recordar ? TimeSpan.FromDays(7) : FormsAuthentication.Timeout),
                recordar, usuario.id.ToString());

            var cookie = new HttpCookie(FormsAuthentication.FormsCookieName, FormsAuthentication.Encrypt(ticket))
            {
                HttpOnly = true,
                Secure = FormsAuthentication.RequireSSL,
                Path = FormsAuthentication.FormsCookiePath
            };
            if (recordar) cookie.Expires = ticket.Expiration;

            HttpContext.Current.Response.Cookies.Add(cookie);
        }

        public static void Cerrar()
        {
            FormsAuthentication.SignOut();
        }

        /// <summary>Usuario actual, o null si no hay sesión.</summary>
        public static UsuarioSesion Actual
        {
            get
            {
                var ctx = HttpContext.Current;
                var p = ctx == null ? null : ctx.User as PrincipalTaller;
                return p == null ? null : p.Usuario;
            }
        }

        /// <summary>
        /// Se llama desde Global.asax (PostAuthenticateRequest): convierte la cookie
        /// en un PrincipalTaller con el rol vigente. Si el usuario ya no existe, cierra la sesión.
        /// </summary>
        public static void CargarPrincipal(HttpContext ctx)
        {
            var identity = ctx.User == null ? null : ctx.User.Identity as FormsIdentity;
            if (identity == null || !identity.IsAuthenticated) return;

            int id;
            if (!int.TryParse(identity.Ticket.UserData, out id))
            {
                AnularSesion(ctx);
                return;
            }

            UsuarioSesion datos;
            using (var db = new FormulaTicketsDBEntities())
            {
                datos = db.Usuario.AsNoTracking()
                    .Where(u => u.id == id)
                    .Select(u => new UsuarioSesion
                    {
                        Id = u.id,
                        Nombre = u.nombre,
                        Correo = u.correo,
                        Rol = u.rol,
                        IdCliente = u.id_cliente
                    })
                    .FirstOrDefault();
            }

            if (datos == null)
            {
                AnularSesion(ctx);
                return;
            }

            ctx.User = new PrincipalTaller(identity, datos);
            System.Threading.Thread.CurrentPrincipal = ctx.User;
        }

        private static void AnularSesion(HttpContext ctx)
        {
            FormsAuthentication.SignOut();
            ctx.User = new GenericPrincipal(new GenericIdentity(""), new string[0]);
        }
    }

    /// <summary>
    /// Igual que [Authorize], pero si el usuario SÍ inició sesión y no tiene el rol,
    /// lo manda a "Acceso denegado" en vez de devolverlo al login.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class AutorizarAttribute : AuthorizeAttribute
    {
        public AutorizarAttribute() { }

        public AutorizarAttribute(string roles)
        {
            Roles = roles;
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            if (filterContext.HttpContext.Request.IsAuthenticated)
            {
                filterContext.Result = new RedirectResult(
                    new UrlHelper(filterContext.RequestContext).Action("AccesoDenegado", "Account"));
                return;
            }
            base.HandleUnauthorizedRequest(filterContext);
        }
    }
}
