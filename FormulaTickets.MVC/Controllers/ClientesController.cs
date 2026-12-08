using System.Data.Entity.Infrastructure;
using System.Linq;
using FormulaTickets.Business;
using FormulaTickets.MVC.Models;
using System.Web.Mvc;
using FormulaTickets.DataAccess;
using FormulaTickets.MVC.Seguridad;
using FormulaTickets.Repositories;

namespace FormulaTickets.MVC.Controllers
{
    [Autorizar(RolUsuario.Personal)]
    public class ClientesController : BaseController
    {
        public ClientesController() { }
        public ClientesController(IUnitOfWork uow) : base(uow) { }

        // GET: Clientes?q=juan
        public ActionResult Index(string q)
        {
            ViewBag.Busqueda = q;
            return View(Uow.Clientes.Buscar(q));
        }

        // GET: Clientes/Details/5  (incluye direcciones y vehículos)
        public ActionResult Details(int? id)
        {
            if (id == null) return IdInvalido();
            var cliente = Uow.Clientes.GetCompleto(id.Value);
            if (cliente == null) return HttpNotFound();

            ViewBag.Usuarios = Uow.Usuarios.GetByCliente(id.Value);
            ViewBag.Tickets = Uow.Tickets.GetByCliente(id.Value);
            return View(cliente);
        }

        /// <summary>
        /// El mecánico le crea al cliente un usuario (rol Cliente) para que vea sus tickets.
        /// GET: Clientes/CrearAcceso/5
        /// </summary>
        public ActionResult CrearAcceso(int? id)
        {
            if (id == null) return IdInvalido();
            var cliente = Uow.Clientes.GetById(id.Value);
            if (cliente == null) return HttpNotFound();

            return View(new CrearAccesoViewModel
            {
                id_cliente = cliente.id,
                NombreCliente = cliente.nombre,
                nombre = cliente.nombre,
                telefono = cliente.telefono_1
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CrearAcceso(CrearAccesoViewModel vm)
        {
            var cliente = Uow.Clientes.GetById(vm.id_cliente);
            if (cliente == null) return HttpNotFound();
            vm.NombreCliente = cliente.nombre;

            if (ModelState.IsValid)
            {
                var r = new UsuarioService(Uow).Crear(new Usuario
                {
                    nombre = vm.nombre,
                    correo = vm.correo,
                    telefono = vm.telefono,
                    rol = RolUsuario.Cliente,
                    id_cliente = vm.id_cliente
                }, vm.password);

                if (r.Ok)
                {
                    Exito("Acceso creado. El cliente ya puede iniciar sesión con " + vm.correo.Trim().ToLowerInvariant() + ".");
                    return RedirectToAction("Details", new { id = vm.id_cliente });
                }
                ModelState.AddModelError("", r.Mensaje);
            }

            vm.password = vm.confirmar = null;
            return View(vm);
        }

        // GET: Clientes/Create
        public ActionResult Create()
        {
            return View(new Cliente());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "nombre,cedula,telefono_1,telefono_2")] Cliente cliente)
        {
            if (!ModelState.IsValid) return View(cliente);

            cliente.nombre = cliente.nombre.Trim();
            Uow.Clientes.Add(cliente);
            Uow.Complete();

            Exito("Cliente creado. Ahora puede agregarle una dirección y sus vehículos.");
            return RedirectToAction("Details", new { id = cliente.id });
        }

        // GET: Clientes/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null) return IdInvalido();
            var cliente = Uow.Clientes.GetById(id.Value);
            if (cliente == null) return HttpNotFound();
            return View(cliente);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "id,nombre,cedula,telefono_1,telefono_2")] Cliente cliente)
        {
            if (!ModelState.IsValid) return View(cliente);

            cliente.nombre = cliente.nombre.Trim();
            Uow.Clientes.Update(cliente);
            Uow.Complete();

            Exito("Cliente actualizado.");
            return RedirectToAction("Details", new { id = cliente.id });
        }

        // GET: Clientes/Delete/5
        [Autorizar(RolUsuario.Administrador)]
        public ActionResult Delete(int? id)
        {
            if (id == null) return IdInvalido();
            var cliente = Uow.Clientes.GetCompleto(id.Value);
            if (cliente == null) return HttpNotFound();

            ViewBag.TotalTickets = Uow.Tickets.ContarPorCliente(id.Value);
            return View(cliente);
        }

        [Autorizar(RolUsuario.Administrador)]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            // La BD borra en cascada direcciones, vehículos y tickets. Para no perder
            // el historial del taller por accidente, se bloquea si hay tickets.
            int tickets = Uow.Tickets.ContarPorCliente(id);
            if (tickets > 0)
            {
                MensajeError("No se puede eliminar: el cliente tiene " + tickets +
                             " ticket(s) en su historial.");
                return RedirectToAction("Details", new { id });
            }

            if (Uow.Usuarios.GetByCliente(id).Any())
            {
                MensajeError("No se puede eliminar: el cliente tiene un usuario de acceso. Elimínelo primero en Usuarios.");
                return RedirectToAction("Details", new { id });
            }

            try
            {
                Uow.Clientes.RemoveById(id);
                Uow.Complete();
            }
            catch (DbUpdateException)
            {
                MensajeError("No se pudo eliminar el cliente porque tiene registros relacionados.");
                return RedirectToAction("Details", new { id });
            }

            Exito("Cliente eliminado.");
            return RedirectToAction("Index");
        }
    }
}
