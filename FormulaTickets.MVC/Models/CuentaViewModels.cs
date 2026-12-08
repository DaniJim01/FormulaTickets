using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace FormulaTickets.MVC.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Ingrese su correo.")]
        [EmailAddress(ErrorMessage = "Correo inválido.")]
        [Display(Name = "Correo")]
        public string correo { get; set; }

        [Required(ErrorMessage = "Ingrese su contraseña.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string password { get; set; }

        [Display(Name = "Mantener la sesión iniciada")]
        public bool recordar { get; set; }

        public string returnUrl { get; set; }
    }

    /// <summary>Datos comunes para crear un usuario (con contraseña).</summary>
    public class NuevoUsuarioViewModel
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(100)]
        [Display(Name = "Nombre")]
        public string nombre { get; set; }

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [StringLength(150)]
        [EmailAddress(ErrorMessage = "Correo inválido.")]
        [Display(Name = "Correo (usuario para iniciar sesión)")]
        public string correo { get; set; }

        [StringLength(20)]
        [RegularExpression(@"^[0-9+\-\s()]*$", ErrorMessage = "Solo números, espacios, + - ( )")]
        [Display(Name = "Teléfono")]
        public string telefono { get; set; }

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mínimo 6 caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string password { get; set; }

        [System.ComponentModel.DataAnnotations.Compare("password", ErrorMessage = "Las contraseñas no coinciden.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirmar contraseña")]
        public string confirmar { get; set; }
    }

    /// <summary>Usuario creado por el administrador: puede elegir el rol.</summary>
    public class UsuarioCrearViewModel : NuevoUsuarioViewModel
    {
        [Required(ErrorMessage = "Seleccione un rol.")]
        [Display(Name = "Rol")]
        public string rol { get; set; }

        [Display(Name = "Cliente asociado (solo rol Cliente)")]
        public int? id_cliente { get; set; }

        public IEnumerable<SelectListItem> Roles { get; set; }
        public IEnumerable<SelectListItem> Clientes { get; set; }

        /// <summary>Nombre y teléfono principal por id de cliente, para autorrellenar el formulario.</summary>
        public IDictionary<string, DatosContacto> DatosClientes { get; set; }
    }

    public class DatosContacto
    {
        public string nombre { get; set; }
        public string telefono { get; set; }
    }

    /// <summary>Acceso al portal que un mecánico le crea a un cliente del taller.</summary>
    public class CrearAccesoViewModel : NuevoUsuarioViewModel
    {
        public int id_cliente { get; set; }
        public string NombreCliente { get; set; }
    }

    public class UsuarioEditarViewModel
    {
        public int id { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(100)]
        [Display(Name = "Nombre")]
        public string nombre { get; set; }

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [StringLength(150)]
        [EmailAddress(ErrorMessage = "Correo inválido.")]
        [Display(Name = "Correo")]
        public string correo { get; set; }

        [StringLength(20)]
        [RegularExpression(@"^[0-9+\-\s()]*$", ErrorMessage = "Solo números, espacios, + - ( )")]
        [Display(Name = "Teléfono")]
        public string telefono { get; set; }

        [Required(ErrorMessage = "Seleccione un rol.")]
        [Display(Name = "Rol")]
        public string rol { get; set; }

        [Display(Name = "Cliente asociado (solo rol Cliente)")]
        public int? id_cliente { get; set; }

        public IEnumerable<SelectListItem> Roles { get; set; }
        public IEnumerable<SelectListItem> Clientes { get; set; }
    }

    public class RestablecerPasswordViewModel
    {
        public int id { get; set; }

        [Required(ErrorMessage = "Ingrese la nueva contraseña.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mínimo 6 caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Nueva contraseña")]
        public string nueva { get; set; }
    }

    public class CambiarPasswordViewModel
    {
        [Required(ErrorMessage = "Ingrese su contraseña actual.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña actual")]
        public string actual { get; set; }

        [Required(ErrorMessage = "Ingrese la nueva contraseña.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mínimo 6 caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Nueva contraseña")]
        public string nueva { get; set; }

        [System.ComponentModel.DataAnnotations.Compare("nueva", ErrorMessage = "Las contraseñas no coinciden.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirmar nueva contraseña")]
        public string confirmar { get; set; }
    }
}
