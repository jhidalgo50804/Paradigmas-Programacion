using CoffeConnect.Data;
using CoffeConnect.Models;
using Microsoft.EntityFrameworkCore;

namespace CoffeConnect.Services
{
    public class RecomendadorService
    {
        private readonly AppDbContext _context;

        public RecomendadorService(AppDbContext context)
        {
            _context = context;
        }

        // Devuelve posts recomendados para este usuario
        public async Task<List<Publicacion>> GetPostsRecomendados(string userId, int cantidad = 3)
        {
            var finca = await _context.Fincas.FirstOrDefaultAsync(f => f.UserId == userId);
            var todos = await _context.Publicaciones
                .Include(p => p.User)
                .Include(p => p.Likes)
                .OrderByDescending(p => p.FechaCreacion)
                .Take(50).ToListAsync();

            if (finca == null) return todos.Take(cantidad).ToList();

            // Palabras clave del usuario: plagas + variedad + ubicación
            var keywords = GetKeywords(finca);

            var rankeados = todos
                .Select(p => new { Post = p, Score = CalcularScore(p, keywords) })
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.Post.FechaCreacion)
                .Take(cantidad)
                .Select(x => x.Post)
                .ToList();

            return rankeados;
        }

        public async Task<List<Producto>> GetProductosRecomendados(string userId, int cantidad = 3)
        {
            var finca = await _context.Fincas.FirstOrDefaultAsync(f => f.UserId == userId);
            var todos = await _context.Productos
                .OrderByDescending(p => p.FechaCreacion)
                .Take(50).ToListAsync();

            if (finca == null) return todos.Take(cantidad).ToList();

            var keywords = GetKeywords(finca);

            return todos
                .Select(p => new { Prod = p, Score = CalcularScoreProducto(p, keywords) })
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.Prod.FechaCreacion)
                .Take(cantidad)
                .Select(x => x.Prod)
                .ToList();
        }

        public async Task<List<Recurso>> GetRecursosRecomendados(string userId, int cantidad = 3)
        {
            var finca = await _context.Fincas.FirstOrDefaultAsync(f => f.UserId == userId);
            var todos = await _context.Recursos.OrderByDescending(r => r.Fecha).Take(20).ToListAsync();

            if (finca == null) return todos.Take(cantidad).ToList();

            var keywords = GetKeywords(finca);

            return todos
                .Select(r => new { Rec = r, Score = CalcularScoreRecurso(r, keywords) })
                .OrderByDescending(x => x.Score)
                .Take(cantidad)
                .Select(x => x.Rec)
                .ToList();
        }

        // --- LÓGICA DE LA IA (simple pero es IA de contenido) ---
        private List<string> GetKeywords(Finca finca)
        {
            var lista = new List<string>();

            // Plagas: "Roya, Broca" -> ["roya", "broca"]
            if (!string.IsNullOrWhiteSpace(finca.PlagasComunes))
                lista.AddRange(finca.PlagasComunes.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim().ToLower()));

            // Variedad: "Caturra" -> ["caturra"]
            if (!string.IsNullOrWhiteSpace(finca.VariedadCafe))
                lista.Add(finca.VariedadCafe.Trim().ToLower());

            // Ubicación: "Pérez Zeledón" -> ["pérez", "zeledón"]
            if (!string.IsNullOrWhiteSpace(finca.Ubicacion))
                lista.AddRange(finca.Ubicacion.Split(' ', ',', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim().ToLower()));

            return lista.Where(k => k.Length > 2).ToList();
        }

        private int CalcularScore(Publicacion p, List<string> keywords)
        {
            int score = 0;
            var titulo = (p.Titulo ?? "").ToLower();
            var tema = (p.Tema ?? "").ToLower();
            var desc = (p.Descripcion ?? "").ToLower();

            foreach (var k in keywords)
            {
                if (tema.Contains(k)) score += 10; // El tema pesa más
                if (titulo.Contains(k)) score += 7;
                if (desc.Contains(k)) score += 3;
            }

            // Bonus por popularidad
            score += p.Likes.Count * 1;
            return score;
        }

        private int CalcularScoreProducto(Producto p, List<string> keywords)
        {
            int score = 0;
            var nombre = (p.Nombre ?? "").ToLower();
            var desc = (p.Descripcion ?? "").ToLower();
            foreach (var k in keywords)
            {
                if (nombre.Contains(k)) score += 10;
                if (desc.Contains(k)) score += 5;
            }
            return score;
        }

        private int CalcularScoreRecurso(Recurso r, List<string> keywords)
        {
            int score = 0;
            var titulo = (r.Titulo ?? "").ToLower();
            var desc = (r.Descripcion ?? "").ToLower();
            var cat = (r.Categoria ?? "").ToLower();
            foreach (var k in keywords)
            {
                if (titulo.Contains(k)) score += 10;
                if (cat.Contains(k)) score += 7;
                if (desc.Contains(k)) score += 3;
            }
            return score;
        }
    }
}