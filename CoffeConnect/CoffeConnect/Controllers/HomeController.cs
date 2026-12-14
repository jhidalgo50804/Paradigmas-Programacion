/*

using CoffeConnect.Data;
using CoffeConnect.Models;
using CoffeConnect.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace CoffeConnect.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly GrafoService _grafo;
        private readonly TrieService _trie;

        public HomeController(AppDbContext context, UserManager<ApplicationUser> userManager, GrafoService grafo, TrieService trie)
        {
            _context = context;
            _userManager = userManager;
            _grafo = grafo;
            _trie = trie;
        }

        public async Task<IActionResult> Index(string? q)
        {
            var miId = _userManager.GetUserId(User);

            // CORREGIDO: Ya no traemos TODA la tabla para llenar el Trie en cada click.
            // El Trie se llena solo si está vacío (1 vez), no en cada request.
            // Si tu TrieService no tiene un método EstaVacio(), usa este truco: solo cargar si q tiene texto.
            // Lo ideal: cargar Trie/Grafo en Program.cs al arrancar.
            // Si es el admin, NO lo dejamos en Home, lo mandamos a su dashboard
    if (User.Identity?.IsAuthenticated == true && User.Identity.Name == "admin@coffeconnect.com")
            {
                return RedirectToAction("Index", "Admin");
            }

            IQueryable<Publicacion> query = _context.Publicaciones.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var ids = _trie.Buscar(q);
                if (!ids.Any())
                    ids = new List<int> { -1 };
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
                    YoLeDiLike = miId != null && p.Likes.Any(l => l.UserId == miId),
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

            List<UsuarioSugeridoViewModel> usuariosSugeridos = new();
            if (!string.IsNullOrEmpty(miId))
            {
                var idsSugeridos = _grafo.QuizasConozcas(miId);
                usuariosSugeridos = await _context.Users
                    .AsNoTracking()
                    .Where(u => idsSugeridos.Contains(u.Id))
                    .Select(u => new UsuarioSugeridoViewModel
                    {
                        Id = u.Id,
                        NombreCompleto = u.NombreCompleto,
                        Region = u.Region
                    })
                    .ToListAsync();
            }

            ViewBag.Sugeridos = usuariosSugeridos;
            ViewBag.Query = q;
            ViewBag.DebugGrafo = miId != null ? _grafo.GetDebugInfo(miId) : "";
            ViewBag.MiId = miId;

            return View(pubs);
        }

        [HttpGet]
        public IActionResult BuscarTrie(string q)
        {
            if (string.IsNullOrWhiteSpace(q)) return Json(new List<object>());
            var ids = _trie.Buscar(q);
            var resultados = _context.Publicaciones
                .AsNoTracking()
                .Where(p => ids.Contains(p.Id))
                .Select(p => new { id = p.Id, titulo = p.Titulo })
                .Take(5)
                .ToList();
            return Json(resultados);
        }
    }
} */


using CoffeConnect.Data;
using CoffeConnect.Models;
using CoffeConnect.Services;
using CoffeConnect.ViewModels.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class HomeController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RecomendadorService _recomendador;

    public HomeController(AppDbContext context, UserManager<ApplicationUser> userManager, RecomendadorService recomendador)
    {
        _context = context;
        _userManager = userManager;
        _recomendador = recomendador;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Account");

        if (User.IsInRole("Admin"))
        {
            return RedirectToAction("Index", "Admin");
        }

        // FINCA - tu modelo se llama Finca, campo NombreFinca, CantidadTerreno en manzanas
        var miFinca = await _context.Fincas.FirstOrDefaultAsync(f => f.UserId == user.Id);

        // ENFERMEDAD - tu campo es Zona, no Region. Y Fecha, no FechaReporte
        // Filtramos por Zona = Region del usuario, si no hay, traemos las últimas 2
        var alertasQuery = _context.EnfermedadesCafe.AsQueryable();
        if (!string.IsNullOrEmpty(user.Region))
        {
            var porZona = await alertasQuery
                .Where(a => a.Zona == user.Region)
                .OrderByDescending(a => a.Fecha)
                .Take(2).ToListAsync();
            // Si no hay en su zona, mostramos las generales
            alertasQuery = porZona.Any() ? porZona.AsQueryable() : alertasQuery;
        }
        var alertas = await alertasQuery.OrderByDescending(a => a.Fecha).Take(2).ToListAsync();

        // PRODUCTO - tu campo es VendedorId, no UserId
        var productos = await _context.Productos
            .OrderByDescending(p => p.FechaCreacion)
            .Take(3).ToListAsync();

        // PUBLICACION - tu navegación es User, no Autor
        var posts = await _context.Publicaciones
            .Include(p => p.User)
            .Include(p => p.Likes)
            .Include(p => p.Comentarios).ThenInclude(c => c.User)
            .OrderByDescending(p => p.FechaCreacion)
            .Take(2).ToListAsync();

        var model = new HomeDashboardViewModel
        {
            NombreUsuario = user.NombreCompleto ?? user.Email,
            Region = user.Region,
            NombreFinca = miFinca?.NombreFinca,
            CantidadTerreno = miFinca?.CantidadTerreno ?? 0,
            TerrenoSembradoCafe = miFinca?.TerrenoSembradoCafe ?? 0,
            Ubicacion = miFinca?.Ubicacion,
            AlertasActivas = alertas.Count,
            TotalProductos = await _context.Productos.CountAsync(p => p.VendedorId == user.Id),
            NuevosPosts = await _context.Publicaciones.CountAsync(),
            UltimasAlertas = alertas,
            UltimosProductos = productos,
            RecursosRapidos = await _context.Recursos.OrderByDescending(r => r.Fecha).Take(3).ToListAsync(),
            UltimosPosts = posts.Select(p => new PublicacionFeedViewModel
            {
                Id = p.Id,
                Titulo = p.Titulo,
                Descripcion = p.Descripcion,
                Tema = p.Tema,
                ImagenUrl = p.ImagenUrl,
                FechaCreacion = p.FechaCreacion,
                NombreAutor = p.User?.NombreCompleto,
                TotalLikes = p.Likes.Count,
                UltimosComentarios = p.Comentarios.Take(2).Select(c => new ComentarioFeedViewModel
                {
                    NombreAutor = c.User.NombreCompleto,
                    Texto = c.Texto
                }).ToList()
            }).ToList()
        };


        model.PostsRecomendados = await _recomendador.GetPostsRecomendados(user.Id, 3);
        model.ProductosRecomendados = await _recomendador.GetProductosRecomendados(user.Id, 3);
        model.RecursosRecomendados = await _recomendador.GetRecursosRecomendados(user.Id, 3);

        return View(model);
    }
}