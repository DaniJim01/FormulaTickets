using System.Linq;
using System.Web.Mvc;
using FormulaTickets.Business;
using FormulaTickets.DataAccess;
using FormulaTickets.MVC.Models;
using FormulaTickets.MVC.Seguridad;
using FormulaTickets.Repositories;

namespace FormulaTickets.MVC.Controllers
{
    /// <summary>Administración de usuarios y roles. Solo Administrador.</summary>
    [Autorizar(RolUsuario.Administrador)]
    public class UsuariosController : BaseController
    {
        private readonly IUsuarioService _service;

        public UsuariosController()
        {
            _service = new UsuarioService(Uow);
        }

        public UsuariosController(IUnitOfWork uow, IUsuarioService service) : base(uow)
        {
            _service = service;
        }

        // GET: Usuarios?q=ana&rol=Mecanico
        public ActionResult Index(string q, string rol)
        {
            ViewBag.Busqueda = q;
            ViewBag.Rol = rol;
            ViewBag.Roles = ListaRoles(rol);
            return View(Uow.Usuarios.Buscar(q, rol));
        }

        // GET: Usuarios/Create?rol=Cliente&idCliente=4
        public ActionResult Create(string rol, int? idCliente)
        {
            var vm = new UsuarioCrearViewModel
            {
                rol = RolUsuario.EsValido(rol) ? rol : RolUsuario.Mecanico,
                id_cliente = idCliente
            };

            var cliente = idCliente.HasValue ? Uow.Clientes.GetById(idCliente.Value) : null;
            if (cliente != null)
            {
                vm.nombre = cliente.nombre;
                vm.telefono = cliente.telefono_1;
            }
            CargarListas(vm);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(UsuarioCrearViewModel vm)
        {
            if (ModelState.IsValid)
            {
                var r = _service.Crear(new Usuario
                {
                    nombre = vm.nombre,
                    correo = vm.correo,
                    telefono = vm.telefono,
                    rol = vm.rol,
                    id_cliente = vm.id_cliente
                }, vm.password);

                if (r.Ok)
                {
                    Exito(r.Mensaje);
                    return RedirectToAction("Index");
                }
                ModelState.AddModelError("", r.Mensaje);
            }

            vm.password = vm.confirmar = null;
            CargarListas(vm);
            return View(vm);
        }

        public ActionResult Edit(int? id)
        {
            if (id == null) return IdInvalido();
            var u = Uow.Usuarios.GetById(id.Value);
            if (u == null) return HttpNotFound();

            var vm = new UsuarioEditarViewModel
            {
                id = u.id,
                nombre = u.nombre,
                correo = u.correo,
                telefono = u.telefono,
                rol = u.rol,
                id_cliente = u.id_cliente
            };
            CargarListas(vm);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(UsuarioEditarViewModel vm)
        {
            if (ModelState.IsValid)
            {
                var r = _service.Actualizar(new Usuario
                {
                    id = vm.id,
                    nombre = vm.nombre,
                    correo = vm.correo,
                    telefono = vm.telefono,
                    rol = vm.rol,
                    id_cliente = vm.id_cliente
                }, UsuarioActual.Id);

                if (r.Ok)
                {
                    Exito(r.Mensaje);
                    return RedirectToAction("Index");
                }
                ModelState.AddModelError("", r.Mensaje);
            }

            CargarListas(vm);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RestablecerPassword(RestablecerPasswordViewModel vm)
        {
            if (!ModelState.IsValid)
                MensajeError(ErroresDeModelo());
            else
                Notificar(_service.RestablecerPassword(vm.id, vm.nueva));

            return RedirectToAction("Edit", new { id = vm.id });
        }

        public ActionResult Delete(int? id)
        {
            if (id == null) return IdInvalido();
            var u = Uow.Usuarios.Buscar(null, null).FirstOrDefault(x => x.id == id.Value);
            if (u == null) return HttpNotFound();

            ViewBag.TieneTickets = Uow.Usuarios.TieneTickets(u.id);
            return View(u);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            var r = _service.Eliminar(id, UsuarioActual.Id);
            Notificar(r);
            return r.Ok ? RedirectToAction("Index") : RedirectToAction("Edit", new { id });
        }

        // ---- helpers ----

        private static SelectList ListaRoles(string seleccionado)
        {
            return new SelectList(
                RolUsuario.Todos.Select(r => new { Valor = r, Texto = RolUsuario.Nombre(r) }),
                "Valor", "Texto", seleccionado);
        }

        private SelectList ListaClientes(int? seleccionado)
        {
            return new SelectList(
                Uow.Clientes.Buscar(null)
                    .Select(c => new { c.id, Texto = c.nombre + (string.IsNullOrEmpty(c.cedula) ? "" : " (" + c.cedula + ")") }),
                "id", "Texto", seleccionado);
        }

        private void CargarListas(UsuarioCrearViewModel vm)
        {
            vm.Roles = ListaRoles(vm.rol);
            vm.Clientes = ListaClientes(vm.id_cliente);
            vm.DatosClientes = Uow.Clientes.Buscar(null).ToDictionary(
                c => c.id.ToString(),
                c => new DatosContacto { nombre = c.nombre, telefono = c.telefono_1 });
        }

        private void CargarListas(UsuarioEditarViewModel vm)
        {
            vm.Roles = ListaRoles(vm.rol);
            vm.Clientes = ListaClientes(vm.id_cliente);
        }
    }
}
