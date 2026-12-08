using System.Linq;
using System.Web.Mvc;
using FormulaTickets.DataAccess;
using FormulaTickets.MVC.Models;
using FormulaTickets.MVC.Seguridad;
using FormulaTickets.Repositories;

namespace FormulaTickets.MVC.Controllers
{
    /// <summary>
    /// Portal del cliente: historial y estado de SUS tickets, y contacto con el mecánico asignado.
    /// Solo lectura; nunca muestra tickets de otros clientes.
    /// </summary>
    [Autorizar(RolUsuario.Cliente)]
    public class MisTicketsController : BaseController
    {
        public MisTicketsController() { }
        public MisTicketsController(IUnitOfWork uow) : base(uow) { }

        // GET: MisTickets
        public ActionResult Index()
        {
            var idCliente = UsuarioActual.IdCliente;
            if (idCliente == null) return View("SinCliente");

            var cliente = Uow.Clientes.GetCompleto(idCliente.Value);
            if (cliente == null) return View("SinCliente");

            ViewBag.Cliente = cliente;
            return View(Uow.Tickets.GetByCliente(idCliente.Value).ToList());
        }

        // GET: MisTickets/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null) return IdInvalido();

            var ticket = Uow.Tickets.GetDetalle(id.Value);
            // Si el ticket no es de este cliente se responde 404 (no se revela que existe).
            if (ticket == null || UsuarioActual.IdCliente == null
                || ticket.Vehiculo.id_cliente != UsuarioActual.IdCliente.Value)
                return HttpNotFound();

            return View(new TicketDetailsViewModel
            {
                Ticket = ticket,
                Updates = ticket.Updates.OrderByDescending(u => u.fecha).ThenByDescending(u => u.id).ToList(),
                Repuestos = ticket.Detalle_Ticket.OrderBy(d => d.id).ToList()
            });
        }
    }
}
