using CoffeConnect.Data;
using CoffeConnect.Models;
using CoffeConnect.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeConnect.Controllers
{
    [Authorize]
    public class ComunidadController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;
        private readonly GrafoService _grafo;
        private readonly TrieService _trie;
        private readonly SeguridadService _seguridad;

        public ComunidadController(AppDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment env, GrafoService grafo, TrieService trie, SeguridadService seg)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
            _grafo = grafo;
            _trie = trie;
            _seguridad = seg;
        }

        public async Task<IActionResult> Index(string? q)
        {
            var miId = _userManager.GetUserId(User)!;

            IQueryable<Publicacion> query = _context.Publicaciones.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var ids = _trie.Buscar(q);
                if (!ids.Any()) ids = new List<int> { -1 };
                query = query.Where(p => ids.Contains(p.Id));
            }

            var pubs = await query
                .OrderByDescending(p => p.FechaCreacion)
                .Select(p => new PublicacionFeedViewModel
                {
                    Id = p.Id,
                    Titulo = p.Titulo,
                    Tema = p.Tema,
                    Descripcion = p.Descripcion,
                    ImagenUrl = p.ImagenUrl,
                    FechaCreacion = p.FechaCreacion,
                    NombreAutor = p.User.NombreCompleto,
                    RegionAutor = p.User.Region,
                    TotalLikes = p.Likes.Count(),
                    TotalComentarios = p.Comentarios.Count(),
                    YoLeDiLike = p.Likes.Any(l => l.UserId == miId),
                    UltimosComentarios = p.Comentarios
                        .OrderByDescending(c => c.Fecha)
                        .Take(3)
                        .Select(c => new ComentarioFeedViewModel
                        {
                            Texto = c.Texto,
                            Fecha = c.Fecha,
                            NombreAutor = c.User.NombreCompleto
                        }).ToList()
                })
                .Take(20)
                .ToListAsync();

            var idsSugeridos = _grafo.QuizasConozcas(miId);
            var usuariosSugeridos = await _context.Users
                .AsNoTracking()
                .Where(u => idsSugeridos.Contains(u.Id))
                .Select(u => new UsuarioSugeridoViewModel
                {
                    Id = u.Id,
                    NombreCompleto = u.NombreCompleto,
                    Region = u.Region
                })
                .ToListAsync();

            ViewBag.Sugeridos = usuariosSugeridos;
            ViewBag.Query = q;
            ViewBag.DebugGrafo = _grafo.GetDebugInfo(miId);
            ViewBag.MiId = miId;

            return View(pubs);
        }

        [HttpGet]
        public IActionResult BuscarTrie(string q)
        {
            if (string.IsNullOrWhiteSpace(q)) return Json(new List<int>());
            var ids = _trie.Buscar(q);
            var resultados = _context.Publicaciones
                .AsNoTracking()
                .Where(p => ids.Contains(p.Id))
                .Select(p => new { id = p.Id, titulo = p.Titulo })
                .Take(5).ToList();
            return Json(resultados);
        }

        [HttpPost]
        public async Task<IActionResult> Crear(string Titulo, string Tema, string Descripcion, IFormFile? Imagen)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index");

            string? url = null;
            if (Imagen != null && Imagen.Length > 0)
            {
                var fileName = Guid.NewGuid() + Path.GetExtension(Imagen.FileName);
                var uploads = Path.Combine(_env.WebRootPath, "uploads");
                Directory.CreateDirectory(uploads);
                var path = Path.Combine(uploads, fileName);
                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await Imagen.CopyToAsync(stream);
                }
                url = "/uploads/" + fileName;
            }
            var pub = new Publicacion { Titulo = Titulo, Tema = Tema, Descripcion = Descripcion, ImagenUrl = url, UserId = user.Id, FechaCreacion = DateTime.Now };
            _context.Add(pub);
            await _context.SaveChangesAsync();

            // Actualiza Trie y Grafo solo con la nueva, NO recargues todo
            _trie.Insertar(pub.Titulo, pub.Id);
            _trie.Insertar(pub.Tema, pub.Id);

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Like(int id)
        {
            var userId = _userManager.GetUserId(User)!;

            var existe = await _context.Likes.FirstOrDefaultAsync(l => l.PublicacionId == id && l.UserId == userId);

            if (existe == null)
                _context.Likes.Add(new Like { PublicacionId = id, UserId = userId });
            else
                _context.Likes.Remove(existe);

            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Comentar(int publicacionId, string texto)
        {
            var userId = _userManager.GetUserId(User)!;

            if (!_seguridad.PuedeComentar(userId))
            {
                TempData["Error"] = "Espera 10 segundos entre comentarios.";
                return RedirectToAction("Index");
            }

            if (string.IsNullOrWhiteSpace(texto)) return RedirectToAction("Index");

            _context.Comentarios.Add(new Comentario
            {
                PublicacionId = publicacionId,
                Texto = texto,
                UserId = userId,
                Fecha = DateTime.Now
            });

            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }
    }
}