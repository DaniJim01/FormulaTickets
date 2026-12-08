using System;
using System.Collections.Generic;
using System.Web.Mvc;
using FormulaTickets.Business;
using FormulaTickets.DataAccess;
using FormulaTickets.MVC.Seguridad;
using FormulaTickets.Repositories;

namespace FormulaTickets.MVC.Controllers
{
    /// <summary>
    /// Pestaña "Testing" (solo Administrador): generadores de datos semi aleatorios
    /// para llenar la base y probar la aplicación.
    /// </summary>
    [Autorizar(RolUsuario.Administrador)]
    public class TestingController : BaseController
    {
        public TestingController() { }
        public TestingController(IUnitOfWork uow) : base(uow) { }

        // GET: Testing
        public ActionResult Index()
        {
            ViewBag.Conteos = new Dictionary<string, int>
            {
                { "Catálogo", Uow.VehiculosSpecs.Count() },
                { "Inventario", Uow.Inventario.Count() },
                { "Clientes", Uow.Clientes.Count() },
                { "Vehículos", Uow.Vehiculos.Count() },
                { "Usuarios", Uow.Usuarios.Count() },
                { "Tickets", Uow.Tickets.Count() }
            };
            ViewBag.MaximoPorLote = GeneradorDatosService.MaximoPorLote;
            ViewBag.MaximoUsuarios = GeneradorDatosService.MaximoUsuariosPorLote;
            ViewBag.PasswordPrueba = GeneradorDatosService.PasswordPrueba;
            return View();
        }

        // POST: Testing/Generar  (tipo = catalogo | inventario | clientes | mecanicos | accesos | tickets)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Generar(string tipo, int? cantidad, int? maxVehiculos)
        {
            if (cantidad == null)
            {
                MensajeError("Indique la cantidad a generar.");
                return RedirectToAction("Index");
            }

            var generador = new GeneradorDatosService(Uow);
            ResultadoOperacion r;

            try
            {
                switch (tipo)
                {
                    case "catalogo": r = generador.GenerarCatalogo(cantidad.Value); break;
                    case "inventario": r = generador.GenerarInventario(cantidad.Value); break;
                    case "clientes": r = generador.GenerarClientes(cantidad.Value, maxVehiculos ?? 2); break;
                    case "mecanicos": r = generador.GenerarMecanicos(cantidad.Value); break;
                    case "accesos": r = generador.GenerarAccesosCliente(cantidad.Value); break;
                    case "tickets": r = generador.GenerarTickets(cantidad.Value); break;
                    default: r = ResultadoOperacion.Error("Generador desconocido."); break;
                }
            }
            catch (Exception ex)
            {
                r = ResultadoOperacion.Error("No se pudieron generar los datos: " + ex.GetBaseException().Message);
            }

            Notificar(r);
            return RedirectToAction("Index");
        }
    }
}
