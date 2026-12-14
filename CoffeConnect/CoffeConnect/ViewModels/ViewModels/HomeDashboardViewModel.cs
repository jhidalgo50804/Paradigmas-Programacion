using CoffeConnect.Models;

namespace CoffeConnect.ViewModels.ViewModels
{
    public class HomeDashboardViewModel
    {
        public string NombreUsuario { get; set; } = "";
        public string? Region { get; set; }

        public int TotalProductos { get; set; }
        public int AlertasActivas { get; set; }
        public int NuevosPosts { get; set; }

        // Finca real
        public string? NombreFinca { get; set; }
        public decimal CantidadTerreno { get; set; }
        public decimal TerrenoSembradoCafe { get; set; }
        public string? Ubicacion { get; set; }

        public List<EnfermedadCafe> UltimasAlertas { get; set; } = new();
        public List<Producto> UltimosProductos { get; set; } = new();
        public List<PublicacionFeedViewModel> UltimosPosts { get; set; } = new();
        public List<Recurso> RecursosRapidos { get; set; } = new();


        public List<Publicacion> PostsRecomendados { get; set; } = new();
        public List<Producto> ProductosRecomendados { get; set; } = new();
        public List<Recurso> RecursosRecomendados { get; set; } = new();
    }
}