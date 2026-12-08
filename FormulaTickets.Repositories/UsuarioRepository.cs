using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using FormulaTickets.DataAccess;

namespace FormulaTickets.Repositories
{
    public interface IUsuarioRepository : IRepository<Usuario>
    {
        /// <summary>Usuario por correo (sin distinguir mayúsculas). Con tracking.</summary>
        Usuario GetByCorreo(string correo);

        bool CorreoExiste(string correo, int? excluirId = null);

        /// <summary>Filtra por texto (nombre/correo) y rol. Incluye el Cliente asociado.</summary>
        IEnumerable<Usuario> Buscar(string termino, string rol);

        IEnumerable<Usuario> GetByRol(params string[] roles);

        IEnumerable<Usuario> GetByCliente(int idCliente);

        int ContarPorRol(string rol);

        bool TieneTickets(int id);
    }

    public class UsuarioRepository : Repository<Usuario>, IUsuarioRepository
    {
        public UsuarioRepository(FormulaTicketsDBEntities context) : base(context) { }

        public Usuario GetByCorreo(string correo)
        {
            correo = (correo ?? "").Trim().ToLower();
            return DbSet.FirstOrDefault(u => u.correo.ToLower() == correo);
        }

        public bool CorreoExiste(string correo, int? excluirId = null)
        {
            correo = (correo ?? "").Trim().ToLower();
            return DbSet.AsNoTracking().Any(u => u.correo.ToLower() == correo
                                              && (!excluirId.HasValue || u.id != excluirId.Value));
        }

        public IEnumerable<Usuario> Buscar(string termino, string rol)
        {
            var query = DbSet.AsNoTracking().Include(u => u.Cliente).AsQueryable();

            if (!string.IsNullOrWhiteSpace(termino))
            {
                termino = termino.Trim();
                query = query.Where(u => u.nombre.Contains(termino) || u.correo.Contains(termino));
            }

            if (!string.IsNullOrWhiteSpace(rol))
                query = query.Where(u => u.rol == rol);

            return query.OrderBy(u => u.rol).ThenBy(u => u.nombre).ToList();
        }

        public IEnumerable<Usuario> GetByRol(params string[] roles)
        {
            return DbSet.AsNoTracking()
                .Where(u => roles.Contains(u.rol))
                .OrderBy(u => u.nombre)
                .ToList();
        }

        public IEnumerable<Usuario> GetByCliente(int idCliente)
        {
            return DbSet.AsNoTracking().Where(u => u.id_cliente == idCliente).OrderBy(u => u.nombre).ToList();
        }

        public int ContarPorRol(string rol)
        {
            return DbSet.Count(u => u.rol == rol);
        }

        public bool TieneTickets(int id)
        {
            return Context.Ticket.Any(t => t.id_mecanico == id);
        }
    }
}
