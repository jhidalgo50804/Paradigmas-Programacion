using CoffeConnect.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeConnect.Controllers
{
    public class RecursosController : Controller
    {
        private readonly AppDbContext _context;
        public RecursosController(AppDbContext context) { _context = context; }

        public async Task<IActionResult> Index(string? q, string? categoria)
        {
            var query = _context.Recursos.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(r => r.Titulo.Contains(q) || r.Descripcion.Contains(q));

            if (!string.IsNullOrWhiteSpace(categoria))
                query = query.Where(r => r.Categoria == categoria);

            ViewBag.Query = q;
            ViewBag.Categoria = categoria;
            ViewBag.Categorias = await _context.Recursos
                .Select(r => r.Categoria!).Distinct().ToListAsync();

            var lista = await query.OrderByDescending(r => r.Fecha).ToListAsync();
            return View(lista);
        }
    }
}