using System.Web.Mvc;
using FormulaTickets.MVC.Seguridad;

namespace FormulaTickets.MVC
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());

            // Todo requiere iniciar sesión, salvo las acciones marcadas con [AllowAnonymous].
            filters.Add(new AutorizarAttribute());
        }
    }
}
