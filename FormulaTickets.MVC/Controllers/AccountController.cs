using System.Web.Mvc;
using FormulaTickets.Business;
using FormulaTickets.DataAccess;
using FormulaTickets.MVC.Models;
using FormulaTickets.MVC.Seguridad;
using FormulaTickets.Repositories;

namespace FormulaTickets.MVC.Controllers
{
    /// <summary>Inicio/cierre de sesión, primer administrador y cambio de contraseña.</summary>
    public class AccountController : BaseController
    {
        private readonly IUsuarioService _usuarios;

        public AccountController()
        {
            _usuarios = new UsuarioService(Uow);
        }

        public AccountController(IUnitOfWork uow, IUsuarioService usuarios) : base(uow)
        {
            _usuarios = usuarios;
        }

        // GET: Account/Login
        [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {
            if (!_usuarios.ExisteAlguno()) return RedirectToAction("Setup");
            if (Request.IsAuthenticated && UsuarioActual != null) return RedirectToAction("Index", "Home");

            return View(new LoginViewModel { returnUrl = returnUrl });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var usuario = _usuarios.Validar(vm.correo, vm.password);
            if (usuario == null)
            {
                ModelState.AddModelError("", "Correo o contraseña incorrectos.");
                vm.password = null;
                return View(vm);
            }

            Sesion.Iniciar(usuario, vm.recordar);

            if (!string.IsNullOrEmpty(vm.returnUrl) && Url.IsLocalUrl(vm.returnUrl))
                return Redirect(vm.returnUrl);

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            Sesion.Cerrar();
            Session.Abandon();
            return RedirectToAction("Login");
        }

        /// <summary>
        /// Primera ejecución: si la tabla Usuario está vacía, permite crear el administrador inicial.
        /// En cuanto existe un usuario, esta pantalla deja de estar disponible.
        /// </summary>
        [AllowAnonymous]
        public ActionResult Setup()
        {
            if (_usuarios.ExisteAlguno()) return RedirectToAction("Login");
            return View(new NuevoUsuarioViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult Setup(NuevoUsuarioViewModel vm)
        {
            if (_usuarios.ExisteAlguno()) return RedirectToAction("Login");
            if (!ModelState.IsValid) return View(vm);

            var usuario = new Usuario
            {
                nombre = vm.nombre,
                correo = vm.correo,
                telefono = vm.telefono,
                rol = RolUsuario.Administrador
            };

            var r = _usuarios.Crear(usuario, vm.password);
            if (!r.Ok)
            {
                ModelState.AddModelError("", r.Mensaje);
                return View(vm);
            }

            Sesion.Iniciar(usuario, false);
            Exito("Administrador creado. ¡Bienvenido!");
            return RedirectToAction("Index", "Home");
        }

        public ActionResult CambiarPassword()
        {
            return View(new CambiarPasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CambiarPassword(CambiarPasswordViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var r = _usuarios.CambiarPassword(UsuarioActual.Id, vm.actual, vm.nueva);
            if (!r.Ok)
            {
                ModelState.AddModelError("", r.Mensaje);
                return View(new CambiarPasswordViewModel());
            }

            Exito(r.Mensaje);
            return RedirectToAction("Index", "Home");
        }

        public ActionResult AccesoDenegado()
        {
            Response.StatusCode = 403;
            Response.TrySkipIisCustomErrors = true;
            return View();
        }
    }
}
