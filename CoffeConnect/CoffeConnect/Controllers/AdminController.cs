using CoffeConnect.Data;
using CoffeConnect.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeConnect.Controllers
{
    [Authorize]
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private const string ADMIN_EMAIL = "admin@coffeconnect.com";

        public AdminController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public async Task<IActionResult> Index()
        {
            // Si no es el admin, lo devolvemos a Home
            if (User.Identity?.Name != ADMIN_EMAIL)
            {
                return RedirectToAction("Index", "Home");
            }

            var hoy = DateTime.Today;

            var vm = new AdminDashboardViewModel
            {
                TotalUsuarios = await _context.Users.CountAsync(),
                TotalPublicaciones = await _context.Publicaciones.CountAsync(),
                TotalLikes = await _context.Likes.CountAsync(),
                TotalComentarios = await _context.Comentarios.CountAsync(),

                // MERCADO - Tabla Producto
                TotalProductosMercado = await _context.Productos.CountAsync(),
                ProductosAgotados = await _context.Productos.CountAsync(p => p.Cantidad <= 0),
                ProductosDisponibles = await _context.Productos.CountAsync(p => p.Cantidad > 0),
                StockTotal = await _context.Productos.SumAsync(p => p.Cantidad),
                ValorTotalInventario = await _context.Productos.SumAsync(p => p.Precio * p.Cantidad),

                PublicacionesHoy = await _context.Publicaciones
                    .Where(p => p.FechaCreacion >= hoy)
                    .CountAsync(),

                UsuariosNuevosHoy = await _context.Users
                    .Where(u => u.FechaRegistro >= hoy)
                    .CountAsync(),

                UltimasPublicaciones = await _context.Publicaciones
                    .AsNoTracking()
                    .OrderByDescending(p => p.FechaCreacion)
                    .Take(5)
                    .Select(p => new PublicacionFeedViewModel
                    {
                        Id = p.Id,
                        Titulo = p.Titulo,
                        Tema = p.Tema,
                        NombreAutor = p.User.NombreCompleto,
                        FechaCreacion = p.FechaCreacion,
                        TotalLikes = p.Likes.Count(),
                        TotalComentarios = p.Comentarios.Count()
                    }).ToListAsync(),

                TopUsuarios = await _context.Users
                    .AsNoTracking()
                    .Select(u => new UsuarioTopViewModel
                    {
                        Nombre = u.NombreCompleto,
                        Email = u.Email!,
                        Region = u.Region,
                        TotalPublicaciones = _context.Publicaciones.Count(p => p.UserId == u.Id),
                        FechaRegistro = u.FechaRegistro
                    })
                    .OrderByDescending(u => u.TotalPublicaciones)
                    .Take(5)
                    .ToListAsync(),

                UltimosProductos = await _context.Productos
                    .AsNoTracking()
                    .OrderByDescending(p => p.FechaCreacion)
                    .Take(5)
                    .Select(p => new ProductoAdminViewModel
                    {
                        Nombre = p.Nombre,
                        Precio = p.Precio,
                        Cantidad = p.Cantidad,
                        Vendedor = p.Vendedor.NombreCompleto,
                        Agotado = p.Cantidad <= 0
                    }).ToListAsync()
            };

            return View(vm);
        }

        // LISTA PARA EL ADMIN
        public async Task<IActionResult> Enfermedades()
        {
            if (User.Identity?.Name != ADMIN_EMAIL)
                return RedirectToAction("Index", "Home");

            var lista = await _context.EnfermedadesCafe
                .AsNoTracking()
                .OrderByDescending(e => e.Fecha)
                .ToListAsync();

            return View(lista);
        }

        // FORMULARIO PARA CREAR
        [HttpGet]
        public IActionResult CrearEnfermedad()
        {
            if (User.Identity?.Name != ADMIN_EMAIL)
                return RedirectToAction("Index", "Home");
            return View();
        }

        // GUARDAR
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CrearEnfermedad(string Titulo, string Descripcion, string Zona, IFormFile? Imagen)
        {
            if (User.Identity?.Name != ADMIN_EMAIL)
                return RedirectToAction("Index", "Home");

            string? url = null;
            if (Imagen != null && Imagen.Length > 0)
            {
                var fileName = Guid.NewGuid() + Path.GetExtension(Imagen.FileName);
                var uploads = Path.Combine(_env.WebRootPath, "uploads", "enfermedades");
                Directory.CreateDirectory(uploads);
                var path = Path.Combine(uploads, fileName);
                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await Imagen.CopyToAsync(stream);
                }
                url = "/uploads/enfermedades/" + fileName;
            }

            var enfermedad = new EnfermedadCafe
            {
                Titulo = Titulo,
                Descripcion = Descripcion,
                Zona = Zona,
                ImagenUrl = url,
                Fecha = DateTime.Now
            };

            _context.EnfermedadesCafe.Add(enfermedad);
            await _context.SaveChangesAsync();

            return RedirectToAction("Enfermedades");
        }

        // ELIMINAR (opcional pero útil)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarEnfermedad(int id)
        {
            if (User.Identity?.Name != ADMIN_EMAIL)
                return RedirectToAction("Index", "Home");

            var e = await _context.EnfermedadesCafe.FindAsync(id);
            if (e != null)
            {
                _context.EnfermedadesCafe.Remove(e);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Enfermedades");
        }



        // LISTA PARA EL ADMIN
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Recursos()
        {
            var lista = await _context.Recursos
                .AsNoTracking()
                .OrderByDescending(r => r.Fecha)
                .ToListAsync();
            return View(lista);
        }

        // FORMULARIO
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult CrearRecurso()
        {
            return View();
        }

        // GUARDAR
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CrearRecurso(string Titulo, string Descripcion, string Link, string? Categoria)
        {
            // Si el link no tiene https:// se lo agregamos
            if (!Link.StartsWith("http"))
                Link = "https://" + Link;

            _context.Recursos.Add(new Recurso
            {
                Titulo = Titulo,
                Descripcion = Descripcion,
                Link = Link,
                Categoria = Categoria,
                Fecha = DateTime.Now
            });
            await _context.SaveChangesAsync();
            return RedirectToAction("Recursos");
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarRecurso(int id)
        {
            var r = await _context.Recursos.FindAsync(id);
            if (r != null)
            {
                _context.Recursos.Remove(r);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Recursos");
        }
    }


}