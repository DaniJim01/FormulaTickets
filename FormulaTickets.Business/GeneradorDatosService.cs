using System;
using System.Collections.Generic;
using System.Linq;
using FormulaTickets.DataAccess;
using FormulaTickets.Repositories;

namespace FormulaTickets.Business
{
    /// <summary>
    /// Genera datos semi aleatorios para probar la aplicación (pestaña "Testing" del administrador).
    /// Cada generador respeta las reglas de la BD (placas y correos únicos, stock no negativo, etc.)
    /// y, si le faltan datos previos (ej. tickets sin vehículos), los crea primero.
    /// </summary>
    public class GeneradorDatosService
    {
        public const int MaximoPorLote = 500;
        public const int MaximoUsuariosPorLote = 50; // BCrypt es lento a propósito
        public const string PasswordPrueba = "Prueba123";
        public const string DominioCorreo = "prueba.test";

        private readonly IUnitOfWork _uow;
        private readonly Random _rnd;
        private readonly HashSet<string> _correosLote = new HashSet<string>();

        public GeneradorDatosService(IUnitOfWork uow) : this(uow, new Random()) { }

        public GeneradorDatosService(IUnitOfWork uow, Random rnd)
        {
            if (uow == null) throw new ArgumentNullException("uow");
            _uow = uow;
            _rnd = rnd ?? new Random();
        }

        // ------------------------------------------------------------------
        // Datos base
        // ------------------------------------------------------------------

        private static readonly string[] Nombres =
        {
            "José", "María", "Luis", "Ana", "Carlos", "Sofía", "Andrés", "Valeria", "Diego", "Camila",
            "Jorge", "Daniela", "Pablo", "Gabriela", "Ricardo", "Fernanda", "Esteban", "Mariana", "Kevin", "Laura",
            "Sebastián", "Paola", "Mauricio", "Natalia", "Alejandro", "Carolina", "Fabián", "Melissa"
        };

        private static readonly string[] Apellidos =
        {
            "Rodríguez", "Jiménez", "Mora", "Vargas", "Rojas", "Solís", "Araya", "Castro", "Chaves", "Hernández",
            "Sánchez", "Ramírez", "Alfaro", "Quesada", "Brenes", "Ulate", "Calderón", "Salazar", "Navarro", "Campos"
        };

        private static readonly Dictionary<string, string[]> Provincias = new Dictionary<string, string[]>
        {
            { "San José", new[] { "Escazú", "Desamparados", "Curridabat", "Moravia", "Tibás" } },
            { "Alajuela", new[] { "Alajuela", "Grecia", "San Ramón", "Atenas" } },
            { "Cartago", new[] { "Cartago", "Paraíso", "La Unión", "Turrialba" } },
            { "Heredia", new[] { "Heredia", "Barva", "Santo Domingo", "Belén" } },
            { "Guanacaste", new[] { "Liberia", "Nicoya", "Santa Cruz" } },
            { "Puntarenas", new[] { "Puntarenas", "Esparza", "Quepos" } },
            { "Limón", new[] { "Limón", "Guápiles", "Siquirres" } }
        };

        private static readonly string[] Calles =
        {
            "100 m norte de la iglesia", "200 m sur del parque central", "Frente a la escuela",
            "Residencial Los Robles, casa 12", "Calle 5, avenida 3", "Del supermercado 50 m oeste",
            "Condominio Las Palmas, apto 4B", "Contiguo a la plaza de deportes"
        };

        /// <summary>Modelo de vehículo con las especificaciones que requiere.</summary>
        private class ModeloBase
        {
            public string Marca, Modelo, Aceite, Llanta, Filtro, Caliper, Pastilla, Aro;
            public ModeloBase(string marca, string modelo, string aceite, string llanta, string filtro,
                              string caliper, string pastilla, string aro)
            {
                Marca = marca; Modelo = modelo; Aceite = aceite; Llanta = llanta; Filtro = filtro;
                Caliper = caliper; Pastilla = pastilla; Aro = aro;
            }
        }

        private static readonly ModeloBase[] Modelos =
        {
            new ModeloBase("Toyota", "Corolla", "5W-30", "205/55R16", "FT-100", "CAL-TY1", "PAS-TY1", "16\""),
            new ModeloBase("Toyota", "Hilux", "15W-40", "265/65R17", "FT-210", "CAL-TY2", "PAS-TY2", "17\""),
            new ModeloBase("Toyota", "RAV4", "0W-20", "225/65R17", "FT-150", "CAL-TY3", "PAS-TY3", "17\""),
            new ModeloBase("Hyundai", "Accent", "5W-30", "185/65R15", "FH-080", "CAL-HY1", "PAS-HY1", "15\""),
            new ModeloBase("Hyundai", "Tucson", "5W-30", "225/60R17", "FH-120", "CAL-HY2", "PAS-HY2", "17\""),
            new ModeloBase("Nissan", "Sentra", "5W-30", "205/55R16", "FN-090", "CAL-NI1", "PAS-NI1", "16\""),
            new ModeloBase("Nissan", "Frontier", "15W-40", "255/70R16", "FN-200", "CAL-NI2", "PAS-NI2", "16\""),
            new ModeloBase("Suzuki", "Swift", "0W-20", "175/65R15", "FS-050", "CAL-SZ1", "PAS-SZ1", "15\""),
            new ModeloBase("Kia", "Rio", "5W-30", "185/65R15", "FK-070", "CAL-KI1", "PAS-KI1", "15\""),
            new ModeloBase("Kia", "Sportage", "5W-30", "225/60R17", "FK-130", "CAL-KI2", "PAS-KI2", "17\""),
            new ModeloBase("Honda", "Civic", "0W-20", "215/55R16", "FHO-100", "CAL-HO1", "PAS-HO1", "16\""),
            new ModeloBase("Honda", "CR-V", "0W-20", "235/60R18", "FHO-140", "CAL-HO2", "PAS-HO2", "18\""),
            new ModeloBase("Mitsubishi", "L200", "15W-40", "245/70R16", "FM-200", "CAL-MI1", "PAS-MI1", "16\""),
            new ModeloBase("Mazda", "3", "0W-20", "205/60R16", "FMZ-090", "CAL-MZ1", "PAS-MZ1", "16\"")
        };

        private static readonly string[] Problemas =
        {
            "Cambio de aceite y filtro.", "Ruido en los frenos delanteros.", "Vibración al frenar.",
            "Revisión de los 50 000 km.", "Cambio de llantas.", "El motor pierde potencia en subida.",
            "Luz de check engine encendida.", "Alineado y balanceo.", "Golpe en la suspensión delantera.",
            "El aire acondicionado no enfría."
        };

        private static readonly string[] Avances =
        {
            "Se realizó diagnóstico completo.", "Se desmontaron las piezas para revisión.",
            "Se cotizaron los repuestos con el proveedor.", "Prueba de manejo satisfactoria.",
            "Se limpiaron y ajustaron los componentes.", "Se notificó al cliente el costo estimado."
        };

        // ------------------------------------------------------------------
        // Generadores
        // ------------------------------------------------------------------

        /// <summary>Agrega modelos (marca/modelo/año) al catálogo, sin repetir.</summary>
        public ResultadoOperacion GenerarCatalogo(int cantidad)
        {
            var error = ValidarCantidad(cantidad, MaximoPorLote);
            if (error != null) return ResultadoOperacion.Error(error);

            var existentes = new HashSet<string>(_uow.VehiculosSpecs.GetAll()
                .Select(s => Clave(s.marca, s.modelo, s.anio)));

            var candidatos = (from m in Modelos
                              from anio in Enumerable.Range(2008, DateTime.Today.Year - 2008 + 1)
                              where !existentes.Contains(Clave(m.Marca, m.Modelo, anio))
                              select new { m, anio })
                             .OrderBy(x => _rnd.Next())
                             .Take(cantidad)
                             .ToList();

            foreach (var c in candidatos)
            {
                _uow.VehiculosSpecs.Add(new VehiculoSpecs
                {
                    marca = c.m.Marca,
                    modelo = c.m.Modelo,
                    anio = c.anio,
                    viscosidad_aceite_requerida = c.m.Aceite,
                    medida_llanta_requerida = c.m.Llanta,
                    tipo_filtro_requerido = c.m.Filtro,
                    modelo_caliper_requerido = c.m.Caliper,
                    modelo_pastilla_requerido = c.m.Pastilla,
                    medida_aro_requerida = c.m.Aro
                });
            }
            _uow.Complete();

            string msg = candidatos.Count + " modelo(s) agregados al catálogo.";
            if (candidatos.Count < cantidad) msg += " (No hay más combinaciones disponibles.)";
            return ResultadoOperacion.Exito(msg);
        }

        /// <summary>Agrega productos de inventario compatibles con los modelos conocidos.</summary>
        public ResultadoOperacion GenerarInventario(int cantidad)
        {
            var error = ValidarCantidad(cantidad, MaximoPorLote);
            if (error != null) return ResultadoOperacion.Error(error);

            for (int i = 0; i < cantidad; i++)
            {
                var m = Elegir(Modelos);
                string categoria = Elegir(CategoriaInventario.Todas);
                string spec, nombre;
                decimal precioBase;

                switch (categoria)
                {
                    case CategoriaInventario.Aceite: spec = m.Aceite; nombre = "Aceite " + Elegir(new[] { "sintético", "semisintético", "mineral" }) + " " + spec; precioBase = 9000; break;
                    case CategoriaInventario.Filtro: spec = m.Filtro; nombre = "Filtro de aceite " + spec; precioBase = 4500; break;
                    case CategoriaInventario.Llanta: spec = m.Llanta; nombre = "Llanta " + Elegir(new[] { "Bridgestone", "Michelin", "Hankook", "Firestone" }) + " " + spec; precioBase = 55000; break;
                    case CategoriaInventario.Caliper: spec = m.Caliper; nombre = "Caliper " + m.Marca + " " + spec; precioBase = 38000; break;
                    case CategoriaInventario.Pastilla: spec = m.Pastilla; nombre = "Pastillas de freno " + spec; precioBase = 18000; break;
                    default: spec = m.Aro; nombre = "Aro de aleación " + spec; precioBase = 70000; break;
                }

                _uow.Inventario.Add(new Inventario
                {
                    nombre_producto = Recortar(nombre, 100),
                    categoria = categoria,
                    especificacion_tecnica = spec,
                    stock = _rnd.Next(0, 31),
                    precio = Math.Round(precioBase * (decimal)(0.8 + _rnd.NextDouble() * 0.5) / 50m) * 50m
                });
            }
            _uow.Complete();
            return ResultadoOperacion.Exito(cantidad + " producto(s) agregados al inventario.");
        }

        /// <summary>Crea clientes con dirección y de 1 a <paramref name="maxVehiculos"/> vehículos.</summary>
        public ResultadoOperacion GenerarClientes(int cantidad, int maxVehiculos)
        {
            var error = ValidarCantidad(cantidad, MaximoPorLote);
            if (error != null) return ResultadoOperacion.Error(error);
            if (maxVehiculos < 0 || maxVehiculos > 5) return ResultadoOperacion.Error("Vehículos por cliente: entre 0 y 5.");

            string extra = "";
            var specs = _uow.VehiculosSpecs.GetAll().ToList();
            if (maxVehiculos > 0 && specs.Count == 0)
            {
                GenerarCatalogo(15);
                specs = _uow.VehiculosSpecs.GetAll().ToList();
                extra = " Se generó también un catálogo base de modelos.";
            }

            var placas = new HashSet<string>(_uow.Vehiculos.GetAll().Select(v => v.placa));
            int totalVehiculos = 0;

            for (int i = 0; i < cantidad; i++)
            {
                var provincia = Elegir(Provincias.Keys.ToArray());
                var cliente = new Cliente
                {
                    nombre = Elegir(Nombres) + " " + Elegir(Apellidos) + " " + Elegir(Apellidos),
                    cedula = _rnd.Next(1, 8) + "-" + _rnd.Next(1000, 10000).ToString("0000") + "-" + _rnd.Next(1000, 10000).ToString("0000"),
                    telefono_1 = Telefono(),
                    telefono_2 = _rnd.Next(3) == 0 ? Telefono() : null
                };
                cliente.Direccion.Add(new Direccion
                {
                    provincia = provincia,
                    ciudad = Elegir(Provincias[provincia]),
                    zip = _rnd.Next(10101, 70700).ToString(),
                    calle = Elegir(Calles)
                });

                int nVehiculos = maxVehiculos == 0 ? 0 : _rnd.Next(1, maxVehiculos + 1);
                for (int v = 0; v < nVehiculos; v++)
                {
                    cliente.Vehiculo.Add(new Vehiculo
                    {
                        id_vehiculospecs = Elegir(specs).id,
                        placa = PlacaUnica(placas),
                        kilometraje = _rnd.Next(5, 300) * 1000
                    });
                    totalVehiculos++;
                }

                _uow.Clientes.Add(cliente);
            }
            _uow.Complete();
            return ResultadoOperacion.Exito(cantidad + " cliente(s) y " + totalVehiculos + " vehículo(s) creados." + extra);
        }

        /// <summary>Crea usuarios Mecánico con contraseña <see cref="PasswordPrueba"/>.</summary>
        public ResultadoOperacion GenerarMecanicos(int cantidad)
        {
            var error = ValidarCantidad(cantidad, MaximoUsuariosPorLote);
            if (error != null) return ResultadoOperacion.Error(error);

            string hash = BCrypt.Net.BCrypt.HashPassword(PasswordPrueba); // mismo hash para todo el lote: mucho más rápido
            for (int i = 0; i < cantidad; i++)
            {
                string nombre = Elegir(Nombres) + " " + Elegir(Apellidos);
                _uow.Usuarios.Add(new Usuario
                {
                    nombre = nombre,
                    correo = CorreoUnico("mecanico"),
                    telefono = Telefono(),
                    rol = RolUsuario.Mecanico,
                    password_hash = hash
                });
            }
            _uow.Complete();
            return ResultadoOperacion.Exito(cantidad + " mecánico(s) creados. Contraseña: " + PasswordPrueba);
        }

        /// <summary>Crea usuario de portal (rol Cliente) a clientes que aún no tienen uno.</summary>
        public ResultadoOperacion GenerarAccesosCliente(int cantidad)
        {
            var error = ValidarCantidad(cantidad, MaximoUsuariosPorLote);
            if (error != null) return ResultadoOperacion.Error(error);

            var conAcceso = new HashSet<int>(_uow.Usuarios.Find(u => u.id_cliente != null).Select(u => u.id_cliente.Value));
            var sinAcceso = _uow.Clientes.GetAll().Where(c => !conAcceso.Contains(c.id))
                .OrderBy(c => _rnd.Next()).Take(cantidad).ToList();

            if (sinAcceso.Count == 0)
                return ResultadoOperacion.Error("Todos los clientes ya tienen acceso. Genere más clientes primero.");

            string hash = BCrypt.Net.BCrypt.HashPassword(PasswordPrueba);
            foreach (var c in sinAcceso)
            {
                _uow.Usuarios.Add(new Usuario
                {
                    nombre = c.nombre,
                    correo = CorreoUnico("cliente"),
                    telefono = c.telefono_1,
                    rol = RolUsuario.Cliente,
                    id_cliente = c.id,
                    password_hash = hash
                });
            }
            _uow.Complete();

            string msg = sinAcceso.Count + " acceso(s) de cliente creados. Contraseña: " + PasswordPrueba;
            if (sinAcceso.Count < cantidad) msg += " (Solo había " + sinAcceso.Count + " cliente(s) sin acceso.)";
            return ResultadoOperacion.Exito(msg);
        }

        /// <summary>
        /// Crea tickets en vehículos existentes con estado, fechas, mecánico, bitácora y repuestos
        /// aleatorios. Los repuestos se descuentan del inventario (si no hay stock, se omiten).
        /// </summary>
        public ResultadoOperacion GenerarTickets(int cantidad)
        {
            var error = ValidarCantidad(cantidad, MaximoPorLote);
            if (error != null) return ResultadoOperacion.Error(error);

            string extra = "";
            var vehiculos = _uow.Vehiculos.Buscar(null).ToList();
            if (vehiculos.Count == 0)
            {
                GenerarClientes(Math.Max(5, cantidad / 3), 2);
                vehiculos = _uow.Vehiculos.Buscar(null).ToList();
                extra = " Se generaron también clientes y vehículos.";
            }

            var personal = _uow.Usuarios.GetByRol(RolUsuario.Mecanico, RolUsuario.Administrador).ToList();
            var inventario = _uow.Inventario.GetAll().ToList();
            var stock = inventario.ToDictionary(i => i.id, i => i.stock ?? 0);
            int repuestos = 0;

            using (var tx = _uow.BeginTransaction())
            {
                for (int i = 0; i < cantidad; i++)
                {
                    var vehiculo = Elegir(vehiculos);
                    var creado = DateTime.Now.AddDays(-_rnd.Next(0, 90)).AddMinutes(-_rnd.Next(0, 600));
                    string estado = Elegir(EstadoTicket.Todos);

                    var ticket = new Ticket
                    {
                        id_vehiculo = vehiculo.id,
                        estado = estado,
                        fecha_creacion = creado,
                        fecha_prevista = _rnd.Next(5) == 0 ? (DateTime?)null : creado.Date.AddDays(_rnd.Next(1, 15)),
                        id_mecanico = personal.Count == 0 || _rnd.Next(6) == 0 ? (int?)null : Elegir(personal).id,
                        anotaciones = _rnd.Next(2) == 0 ? null : Elegir(new[]
                        {
                            "Cliente solicita llamar antes de cambiar piezas.", "Vehículo de flotilla.",
                            "Traer factura anterior.", "Cliente espera en sala."
                        })
                    };

                    var fecha = creado;
                    ticket.Updates.Add(new Updates { fecha = fecha, titulo = "Ticket creado", descripcion = Elegir(Problemas) });

                    int nAvances = _rnd.Next(0, 3);
                    for (int a = 0; a < nAvances; a++)
                    {
                        fecha = fecha.AddHours(_rnd.Next(1, 30));
                        ticket.Updates.Add(new Updates { fecha = fecha, titulo = "Avance", descripcion = Elegir(Avances) });
                    }

                    // Repuestos: preferir los compatibles con el vehículo.
                    var compatibles = inventario.Where(p =>
                        CategoriaInventario.Equivalentes(CategoriaInventario.RequeridaPor(p.categoria, vehiculo.VehiculoSpecs), p.especificacion_tecnica)).ToList();
                    var fuente = compatibles.Count > 0 ? compatibles : inventario;

                    int nRepuestos = fuente.Count == 0 ? 0 : _rnd.Next(0, 3);
                    foreach (var p in fuente.OrderBy(x => _rnd.Next()).Take(nRepuestos))
                    {
                        int cant = _rnd.Next(1, 5);
                        if (stock[p.id] < cant || !_uow.Inventario.DescontarStock(p.id, cant)) continue;
                        stock[p.id] -= cant;
                        ticket.Detalle_Ticket.Add(new Detalle_Ticket { id_inventario = p.id, cantidad = cant });
                        fecha = fecha.AddHours(1);
                        ticket.Updates.Add(new Updates { fecha = fecha, titulo = "Repuesto agregado", descripcion = cant + " x " + p.nombre_producto });
                        repuestos++;
                    }

                    if (estado != EstadoTicket.EnRevision)
                    {
                        fecha = fecha.AddHours(_rnd.Next(1, 24));
                        ticket.Updates.Add(new Updates
                        {
                            fecha = fecha,
                            titulo = "Cambio de estado",
                            descripcion = EstadoTicket.EnRevision + " -> " + estado
                        });
                    }

                    _uow.Tickets.Add(ticket);
                }

                _uow.Complete();
                tx.Commit();
            }

            return ResultadoOperacion.Exito(cantidad + " ticket(s) creados con " + repuestos + " línea(s) de repuestos." + extra);
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private static string ValidarCantidad(int cantidad, int maximo)
        {
            if (cantidad < 1 || cantidad > maximo)
                return "La cantidad debe estar entre 1 y " + maximo + ".";
            return null;
        }

        private T Elegir<T>(IList<T> lista)
        {
            return lista[_rnd.Next(lista.Count)];
        }

        private static string Clave(string marca, string modelo, int anio)
        {
            return (marca + "|" + modelo + "|" + anio).ToLowerInvariant();
        }

        private string Telefono()
        {
            return Elegir(new[] { "8", "7", "6", "2" }) + _rnd.Next(100, 1000) + "-" + _rnd.Next(1000, 10000);
        }

        private string PlacaUnica(HashSet<string> usadas)
        {
            const string letras = "ABCDEFGHJKLMNPRSTVWXYZ";
            string placa;
            do
            {
                placa = _rnd.Next(4) == 0
                    ? _rnd.Next(100000, 1000000).ToString()                       // placa numérica
                    : new string(Enumerable.Range(0, 3).Select(_ => letras[_rnd.Next(letras.Length)]).ToArray())
                      + _rnd.Next(100, 1000);                                     // ABC123
            } while (!usadas.Add(placa));
            return placa;
        }

        private string CorreoUnico(string prefijo)
        {
            string correo;
            do
            {
                correo = prefijo + _rnd.Next(1000, 100000) + "@" + DominioCorreo;
            } while (!_correosLote.Add(correo) || _uow.Usuarios.CorreoExiste(correo));
            return correo;
        }

        private static string Recortar(string s, int max)
        {
            return s.Length <= max ? s : s.Substring(0, max);
        }
    }
}
