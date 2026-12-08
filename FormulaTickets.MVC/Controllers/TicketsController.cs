using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using FormulaTickets.Business;
using FormulaTickets.DataAccess;
using FormulaTickets.MVC.Models;
using FormulaTickets.MVC.Seguridad;
using FormulaTickets.Repositories;

namespace FormulaTickets.MVC.Controllers
{
    /// <summary>
    /// Pantalla principal del taller (Mecánico y Administrador). Las acciones que modifican
    /// el ticket (estado, bitácora, repuestos, datos) pasan por <see cref="ITicketService"/>,
    /// que se encarga de las transacciones y del stock. Eliminar es solo para Administrador.
    /// </summary>
    [Autorizar(RolUsuario.Personal)]
    public class TicketsController : BaseController
    {
        private readonly ITicketService _service;

        public TicketsController()
        {
            _service = new TicketService(Uow);
        }

        public TicketsController(IUnitOfWork uow, ITicketService service) : base(uow)
        {
            _service = service;
        }

        // GET: Tickets?estado=En revisión&q=ABC123&mios=true
        public ActionResult Index(string estado, string q, bool? mios)
        {
            ViewBag.EstadoActual = estado;
            ViewBag.Busqueda = q;
            ViewBag.Mios = mios == true;
            ViewBag.Estados = new SelectList(EstadoTicket.Todos, estado);
            ViewBag.Conteos = Uow.Tickets.ContarPorEstado();

            int? idMecanico = mios == true ? (int?)UsuarioActual.Id : null;
            return View(Uow.Tickets.Buscar(estado, q, idMecanico));
        }

        // GET: Tickets/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null) return IdInvalido();
            var vm = ConstruirDetalle(id.Value);
            if (vm == null) return HttpNotFound();
            return View(vm);
        }

        // GET: Tickets/Create?idVehiculo=3
        public ActionResult Create(int? idVehiculo)
        {
            var vm = new TicketCreateViewModel
            {
                id_vehiculo = idVehiculo ?? 0,
                // Por defecto el ticket queda asignado al mecánico que lo crea.
                id_mecanico = UsuarioActual.EsMecanico ? (int?)UsuarioActual.Id : null
            };
            CargarListas(vm);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(TicketCreateViewModel vm)
        {
            if (ModelState.IsValid)
            {
                var resultado = _service.CrearTicket(vm.id_vehiculo, vm.descripcion, vm.id_mecanico,
                                                     vm.fecha_prevista, vm.anotaciones);
                if (resultado.Ok)
                {
                    Exito(resultado.Mensaje);
                    return RedirectToAction("Details", new { id = resultado.Id });
                }
                ModelState.AddModelError("", resultado.Mensaje);
            }

            CargarListas(vm);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditarDatos(EditarTicketViewModel vm)
        {
            if (!ModelState.IsValid)
                MensajeError(ErroresDeModelo());
            else
                Notificar(_service.ActualizarDatos(vm.id_ticket, vm.id_mecanico, vm.fecha_prevista, vm.anotaciones));

            return RedirectToAction("Details", new { id = vm.id_ticket });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CambiarEstado(CambiarEstadoViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                MensajeError(ErroresDeModelo());
                return RedirectToAction("Details", new { id = vm.id_ticket });
            }

            Notificar(_service.CambiarEstado(vm.id_ticket, vm.nuevoEstado, vm.comentario));
            return RedirectToAction("Details", new { id = vm.id_ticket });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AgregarActualizacion(NuevaActualizacionViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                MensajeError(ErroresDeModelo());
                return RedirectToAction("Details", new { id = vm.id_ticket });
            }

            Notificar(_service.AgregarActualizacion(vm.id_ticket, vm.titulo, vm.descripcion));
            return RedirectToAction("Details", new { id = vm.id_ticket });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AgregarRepuesto(AgregarRepuestoViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                MensajeError(ErroresDeModelo());
                return RedirectToAction("Details", new { id = vm.id_ticket });
            }

            Notificar(_service.AgregarRepuesto(vm.id_ticket, vm.id_inventario, vm.cantidad));
            return RedirectToAction("Details", new { id = vm.id_ticket });
        }

        // idDetalle = Detalle_Ticket.id ; id_ticket solo sirve para volver a la pantalla
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult QuitarRepuesto(int idDetalle, int id_ticket)
        {
            Notificar(_service.QuitarRepuesto(idDetalle));
            return RedirectToAction("Details", new { id = id_ticket });
        }

        // GET: Tickets/Delete/5
        [Autorizar(RolUsuario.Administrador)]
        public ActionResult Delete(int? id)
        {
            if (id == null) return IdInvalido();
            var ticket = Uow.Tickets.GetDetalle(id.Value);
            if (ticket == null) return HttpNotFound();
            return View(ticket);
        }

        [Autorizar(RolUsuario.Administrador)]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            var resultado = _service.EliminarTicket(id);
            if (!resultado.Ok)
            {
                MensajeError(resultado.Mensaje);
                return RedirectToAction("Details", new { id });
            }

            Exito(resultado.Mensaje);
            return RedirectToAction("Index");
        }

        // ---- helpers ----

        private TicketDetailsViewModel ConstruirDetalle(int id)
        {
            var ticket = Uow.Tickets.GetDetalle(id);
            if (ticket == null) return null;

            var conStock = Uow.Inventario.Find(i => (i.stock ?? 0) > 0)
                .OrderBy(i => i.categoria).ThenBy(i => i.nombre_producto)
                .Select(i => new SelectListItem
                {
                    Value = i.id.ToString(),
                    Text = i.nombre_producto
                           + (string.IsNullOrWhiteSpace(i.especificacion_tecnica) ? "" : " (" + i.especificacion_tecnica + ")")
                           + " — " + i.categoria + " — stock: " + i.stock
                })
                .ToList();

            return new TicketDetailsViewModel
            {
                Ticket = ticket,
                Updates = ticket.Updates.OrderByDescending(u => u.fecha).ThenByDescending(u => u.id).ToList(),
                Repuestos = ticket.Detalle_Ticket.OrderBy(d => d.id).ToList(),
                Compatibles = Uow.Inventario.GetCompatibles(ticket.Vehiculo.VehiculoSpecs).ToList(),
                Productos = conStock,
                Estados = new SelectList(EstadoTicket.Todos, ticket.estado),
                Mecanicos = ListaMecanicos(ticket.id_mecanico),
                CambioEstado = new CambiarEstadoViewModel { id_ticket = id, nuevoEstado = ticket.estado },
                NuevaActualizacion = new NuevaActualizacionViewModel { id_ticket = id },
                NuevoRepuesto = new AgregarRepuestoViewModel { id_ticket = id, cantidad = 1 },
                EditarDatos = new EditarTicketViewModel
                {
                    id_ticket = id,
                    id_mecanico = ticket.id_mecanico,
                    fecha_prevista = ticket.fecha_prevista,
                    anotaciones = ticket.anotaciones
                }
            };
        }

        /// <summary>Mecánicos y administradores (cualquiera del personal puede atender un ticket).</summary>
        private IEnumerable<SelectListItem> ListaMecanicos(int? seleccionado)
        {
            return Uow.Usuarios.GetByRol(RolUsuario.Mecanico, RolUsuario.Administrador)
                .Select(u => new SelectListItem
                {
                    Value = u.id.ToString(),
                    Text = u.nombre + (u.rol == RolUsuario.Administrador ? " (admin)" : ""),
                    Selected = u.id == seleccionado
                })
                .ToList();
        }

        private void CargarListas(TicketCreateViewModel vm)
        {
            vm.Vehiculos = Uow.Vehiculos.Buscar(null)
                .Select(v => new SelectListItem
                {
                    Value = v.id.ToString(),
                    Text = v.placa + " — " + v.VehiculoSpecs.marca + " " + v.VehiculoSpecs.modelo + " " +
                           v.VehiculoSpecs.anio + " (" + v.Cliente.nombre + ")",
                    Selected = v.id == vm.id_vehiculo
                })
                .ToList();
            vm.Mecanicos = ListaMecanicos(vm.id_mecanico);
        }
    }
}
