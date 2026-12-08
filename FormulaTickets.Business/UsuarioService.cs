using System;
using System.Linq;
using FormulaTickets.DataAccess;
using FormulaTickets.Repositories;

namespace FormulaTickets.Business
{
    public interface IUsuarioService
    {
        /// <summary>Devuelve el usuario si el correo y la contraseña son correctos; si no, null.</summary>
        Usuario Validar(string correo, string password);

        bool ExisteAlguno();

        ResultadoOperacion Crear(Usuario usuario, string password);

        /// <summary>Actualiza nombre, correo, teléfono, rol y cliente asociado.</summary>
        ResultadoOperacion Actualizar(Usuario datos, int idEditor);

        ResultadoOperacion CambiarPassword(int idUsuario, string actual, string nueva);

        /// <summary>El administrador fija una contraseña nueva sin conocer la anterior.</summary>
        ResultadoOperacion RestablecerPassword(int idUsuario, string nueva);

        ResultadoOperacion Eliminar(int idUsuario, int idEditor);
    }

    /// <summary>
    /// Reglas de usuarios y roles. Las contraseñas se guardan con BCrypt.
    /// Siempre debe quedar al menos un Administrador en el sistema.
    /// </summary>
    public class UsuarioService : IUsuarioService
    {
        public const int LargoMinimoPassword = 6;

        private readonly IUnitOfWork _uow;

        public UsuarioService(IUnitOfWork uow)
        {
            if (uow == null) throw new ArgumentNullException("uow");
            _uow = uow;
        }

        public Usuario Validar(string correo, string password)
        {
            if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrEmpty(password)) return null;

            var u = _uow.Usuarios.GetByCorreo(correo);
            if (u == null) return null;

            try
            {
                return BCrypt.Net.BCrypt.Verify(password, u.password_hash) ? u : null;
            }
            catch (BCrypt.Net.SaltParseException)
            {
                return null; // hash inválido en la BD
            }
        }

        public bool ExisteAlguno()
        {
            return _uow.Usuarios.Count() > 0;
        }

        public ResultadoOperacion Crear(Usuario usuario, string password)
        {
            Normalizar(usuario);

            var error = ValidarDatos(usuario, null) ?? ValidarPassword(password);
            if (error != null) return ResultadoOperacion.Error(error);

            usuario.password_hash = BCrypt.Net.BCrypt.HashPassword(password);
            _uow.Usuarios.Add(usuario);
            _uow.Complete();

            return ResultadoOperacion.Exito("Usuario \"" + usuario.correo + "\" creado.", null, usuario.id);
        }

        public ResultadoOperacion Actualizar(Usuario datos, int idEditor)
        {
            var actual = _uow.Usuarios.GetById(datos.id);
            if (actual == null) return ResultadoOperacion.Error("El usuario no existe.");

            Normalizar(datos);
            var error = ValidarDatos(datos, datos.id);
            if (error != null) return ResultadoOperacion.Error(error);

            if (actual.rol == RolUsuario.Administrador && datos.rol != RolUsuario.Administrador)
            {
                if (actual.id == idEditor)
                    return ResultadoOperacion.Error("No puede quitarse a sí mismo el rol de Administrador.");
                if (_uow.Usuarios.ContarPorRol(RolUsuario.Administrador) <= 1)
                    return ResultadoOperacion.Error("Debe existir al menos un Administrador.");
            }

            if (actual.rol != RolUsuario.Cliente && datos.rol == RolUsuario.Cliente
                && _uow.Usuarios.TieneTickets(actual.id))
            {
                return ResultadoOperacion.Error(
                    "Este usuario tiene tickets asignados como mecánico. Reasígnelos antes de convertirlo en Cliente.");
            }

            actual.nombre = datos.nombre;
            actual.correo = datos.correo;
            actual.telefono = datos.telefono;
            actual.rol = datos.rol;
            actual.id_cliente = datos.id_cliente;

            _uow.Complete();
            return ResultadoOperacion.Exito("Usuario actualizado.");
        }

        public ResultadoOperacion CambiarPassword(int idUsuario, string actual, string nueva)
        {
            var u = _uow.Usuarios.GetById(idUsuario);
            if (u == null) return ResultadoOperacion.Error("El usuario no existe.");

            if (string.IsNullOrEmpty(actual) || !BCrypt.Net.BCrypt.Verify(actual, u.password_hash))
                return ResultadoOperacion.Error("La contraseña actual no es correcta.");

            var error = ValidarPassword(nueva);
            if (error != null) return ResultadoOperacion.Error(error);

            u.password_hash = BCrypt.Net.BCrypt.HashPassword(nueva);
            _uow.Complete();
            return ResultadoOperacion.Exito("Contraseña actualizada.");
        }

        public ResultadoOperacion RestablecerPassword(int idUsuario, string nueva)
        {
            var u = _uow.Usuarios.GetById(idUsuario);
            if (u == null) return ResultadoOperacion.Error("El usuario no existe.");

            var error = ValidarPassword(nueva);
            if (error != null) return ResultadoOperacion.Error(error);

            u.password_hash = BCrypt.Net.BCrypt.HashPassword(nueva);
            _uow.Complete();
            return ResultadoOperacion.Exito("Contraseña de " + u.correo + " restablecida.");
        }

        public ResultadoOperacion Eliminar(int idUsuario, int idEditor)
        {
            var u = _uow.Usuarios.GetById(idUsuario);
            if (u == null) return ResultadoOperacion.Error("El usuario no existe.");

            if (u.id == idEditor)
                return ResultadoOperacion.Error("No puede eliminar su propio usuario.");

            if (u.rol == RolUsuario.Administrador && _uow.Usuarios.ContarPorRol(RolUsuario.Administrador) <= 1)
                return ResultadoOperacion.Error("Debe existir al menos un Administrador.");

            // Los tickets que tenía asignados quedan sin mecánico (no se pierde el historial).
            foreach (var idTicket in _uow.Tickets.Find(t => t.id_mecanico == idUsuario).Select(t => t.id).ToList())
                _uow.Tickets.GetById(idTicket).id_mecanico = null;

            _uow.Usuarios.Remove(u);
            _uow.Complete();
            return ResultadoOperacion.Exito("Usuario eliminado.");
        }

        // ---- helpers ----

        private static void Normalizar(Usuario u)
        {
            u.nombre = (u.nombre ?? "").Trim();
            u.correo = (u.correo ?? "").Trim().ToLowerInvariant();
            u.telefono = string.IsNullOrWhiteSpace(u.telefono) ? null : u.telefono.Trim();

            // Solo los clientes se ligan a un registro de Cliente.
            if (u.rol != RolUsuario.Cliente) u.id_cliente = null;
        }

        private string ValidarDatos(Usuario u, int? excluirId)
        {
            if (string.IsNullOrEmpty(u.nombre)) return "El nombre es obligatorio.";
            if (string.IsNullOrEmpty(u.correo)) return "El correo es obligatorio.";
            if (!RolUsuario.EsValido(u.rol)) return "El rol seleccionado no es válido.";

            if (_uow.Usuarios.CorreoExiste(u.correo, excluirId))
                return "Ya existe un usuario con ese correo.";

            if (u.rol == RolUsuario.Cliente)
            {
                if (u.id_cliente == null)
                    return "Un usuario con rol Cliente debe estar asociado a un cliente del taller.";
                if (_uow.Clientes.GetById(u.id_cliente.Value) == null)
                    return "El cliente asociado no existe.";
            }

            return null;
        }

        private static string ValidarPassword(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < LargoMinimoPassword)
                return "La contraseña debe tener al menos " + LargoMinimoPassword + " caracteres.";
            return null;
        }
    }
}
