using CoffeConnect.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeConnect.Controllers
{
    public class EnfermedadesController : Controller
    {
        private readonly AppDbContext _context;
        public EnfermedadesController(AppDbContext context) { _context = context; }

        public async Task<IActionResult> Index(string? zona, string? q)
        {
            var query = _context.EnfermedadesCafe.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(zona))
                query = query.Where(e => e.Zona.Contains(zona));

            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(e => e.Titulo.Contains(q) || e.Descripcion.Contains(q));

            var lista = await query.OrderByDescending(e => e.Fecha).ToListAsync();
            ViewBag.Zona = zona;
            ViewBag.Query = q;
            // Para el filtro de zonas
            ViewBag.Zonas = await _context.EnfermedadesCafe
                .Select(e => e.Zona).Distinct().ToListAsync();
            return View(lista);
        }
    }
}