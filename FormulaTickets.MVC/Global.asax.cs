using System;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using FormulaTickets.MVC.Seguridad;

namespace FormulaTickets.MVC
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
        }

        /// <summary>Carga el usuario y su rol actual a partir de la cookie de sesión.</summary>
        protected void Application_PostAuthenticateRequest(object sender, EventArgs e)
        {
            Sesion.CargarPrincipal(HttpContext.Current);
        }
    }
}
