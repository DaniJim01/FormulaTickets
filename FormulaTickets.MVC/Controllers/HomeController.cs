using System.Linq;
using System.Web.Mvc;
using FormulaTickets.DataAccess;
using FormulaTickets.MVC.Seguridad;

namespace FormulaTickets.MVC.Controllers
{
    public class HomeController : BaseController
    {
        private const int UmbralStockBajo = 5;

        /// <summary>
        /// Cliente → su historial de tickets. Mecánico / Administrador → panel del taller.
        /// </summary>
        public ActionResult Index()
        {
            var u = UsuarioActual;
            if (u == null) return RedirectToAction("Login", "Account");
            if (u.EsCliente) return RedirectToAction("Index", "MisTickets");

            ViewBag.Conteos = Uow.Tickets.ContarPorEstado();
            ViewBag.Abiertos = Uow.Tickets.Buscar(null, null)
                .Where(t => t.estado != EstadoTicket.Terminado)
                .ToList();
            ViewBag.MisAsignados = Uow.Tickets.Buscar(null, null, u.Id)
                .Count(t => t.estado != EstadoTicket.Terminado);
            ViewBag.StockBajo = Uow.Inventario.Buscar(null, null, UmbralStockBajo).Count();
            ViewBag.TotalClientes = Uow.Clientes.Count();
            ViewBag.TotalVehiculos = Uow.Vehiculos.Count();

            return View();
        }
    }
}
