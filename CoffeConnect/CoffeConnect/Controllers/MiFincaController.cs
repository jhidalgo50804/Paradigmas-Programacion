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
    public class MiFincaController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;
        private readonly OptimizadorGeneticoService _optimizador;

        public MiFincaController(AppDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment env, OptimizadorGeneticoService optimizador)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
            _optimizador = optimizador;
        }

        [HttpGet]
        public async Task<IActionResult> Optimizar()
        {
            var user = await _userManager.GetUserAsync(User);
            var resultado = await _optimizador.Optimizar(user.Id, generaciones: 50, poblacionSize: 40);
            return View(resultado);
        }

        // PÁGINA PRINCIPAL - Muestra la finca o manda a crearla
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User)!;
            var finca = await _context.Fincas
                .AsNoTracking()
                .FirstOrDefaultAsync(f => f.UserId == userId);

            if (finca == null)
                return RedirectToAction("Crear");

            return View(finca);
        }

        // FORMULARIO CREAR
        [HttpGet]
        public async Task<IActionResult> Crear()
        {
            var userId = _userManager.GetUserId(User)!;
            // Si ya tiene, lo mandamos a editar
            if (await _context.Fincas.AnyAsync(f => f.UserId == userId))
                return RedirectToAction("Editar");

            return View("Formulario", new Finca());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(Finca model, IFormFile? Foto1, IFormFile? Foto2, IFormFile? Foto3)
        {
            var userId = _userManager.GetUserId(User)!;
            if (await _context.Fincas.AnyAsync(f => f.UserId == userId))
                return RedirectToAction("Index");

            model.UserId = userId;
            model.Foto1Url = await GuardarFoto(Foto1);
            model.Foto2Url = await GuardarFoto(Foto2);
            model.Foto3Url = await GuardarFoto(Foto3);
            model.FechaCreacion = DateTime.Now;
            model.FechaActualizacion = DateTime.Now;

            _context.Fincas.Add(model);
            await _context.SaveChangesAsync();
            TempData["Ok"] = "¡Tu finca fue registrada!";
            return RedirectToAction("Index");
        }

        // FORMULARIO EDITAR - Es el mismo formulario
        [HttpGet]
        public async Task<IActionResult> Editar()
        {
            var userId = _userManager.GetUserId(User)!;
            var finca = await _context.Fincas.FirstOrDefaultAsync(f => f.UserId == userId);
            if (finca == null) return RedirectToAction("Crear");
            return View("Formulario", finca);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(Finca model, IFormFile? Foto1, IFormFile? Foto2, IFormFile? Foto3)
        {
            var userId = _userManager.GetUserId(User)!;
            var finca = await _context.Fincas.FirstOrDefaultAsync(f => f.UserId == userId);
            if (finca == null) return RedirectToAction("Crear");

            // Actualizamos campo por campo
            finca.NombreFinca = model.NombreFinca;
            finca.Ubicacion = model.Ubicacion;
            finca.CantidadTerreno = model.CantidadTerreno;
            finca.TerrenoSembradoCafe = model.TerrenoSembradoCafe;
            finca.ProduccionPorManzana = model.ProduccionPorManzana;
            finca.PlagasComunes = model.PlagasComunes;
            finca.VariedadCafe = model.VariedadCafe;
            finca.Altitud = model.Altitud;
            finca.TipoSuelo = model.TipoSuelo;
            finca.SistemaRiego = model.SistemaRiego;
            finca.CantidadPlantas = model.CantidadPlantas;
            finca.CantidadTrabajadores = model.CantidadTrabajadores;
            finca.FechaSiembra = model.FechaSiembra;
            finca.Certificaciones = model.Certificaciones;
            finca.Notas = model.Notas;
            finca.FechaActualizacion = DateTime.Now;

            // Solo cambiamos la foto si subió una nueva, si no dejamos la vieja
            if (Foto1 != null) finca.Foto1Url = await GuardarFoto(Foto1);
            if (Foto2 != null) finca.Foto2Url = await GuardarFoto(Foto2);
            if (Foto3 != null) finca.Foto3Url = await GuardarFoto(Foto3);

            await _context.SaveChangesAsync();
            TempData["Ok"] = "¡Finca actualizada!";
            return RedirectToAction("Index");
        }

        private async Task<string?> GuardarFoto(IFormFile? archivo)
        {
            if (archivo == null || archivo.Length == 0) return null;
            var fileName = Guid.NewGuid() + Path.GetExtension(archivo.FileName);
            var uploads = Path.Combine(_env.WebRootPath, "uploads", "fincas");
            Directory.CreateDirectory(uploads);
            var path = Path.Combine(uploads, fileName);
            using (var stream = new FileStream(path, FileMode.Create))
            {
                await archivo.CopyToAsync(stream);
            }
            return "/uploads/fincas/" + fileName;
        }
    }
}