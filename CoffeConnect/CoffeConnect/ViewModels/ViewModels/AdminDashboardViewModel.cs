namespace CoffeConnect.Models
{
    public class AdminDashboardViewModel
    {
        public int TotalUsuarios { get; set; }
        public int TotalPublicaciones { get; set; }
        public int TotalLikes { get; set; }
        public int TotalComentarios { get; set; }

        // MERCADO
        public int TotalProductosMercado { get; set; }
        public int ProductosAgotados { get; set; }
        public int ProductosDisponibles { get; set; }
        public int StockTotal { get; set; }
        public decimal ValorTotalInventario { get; set; }

        public int PublicacionesHoy { get; set; }
        public int UsuariosNuevosHoy { get; set; }

        public List<PublicacionFeedViewModel> UltimasPublicaciones { get; set; } = new();
        public List<UsuarioTopViewModel> TopUsuarios { get; set; } = new();
        public List<ProductoAdminViewModel> UltimosProductos { get; set; } = new();
    }

    public class UsuarioTopViewModel
    {
        public string Nombre { get; set; } = "";
        public string Email { get; set; } = "";
        public string? Region { get; set; }
        public int TotalPublicaciones { get; set; }
        public DateTime FechaRegistro { get; set; }
    }

    public class ProductoAdminViewModel
    {
        public string Nombre { get; set; } = "";
        public decimal Precio { get; set; }
        public int Cantidad { get; set; }
        public string Vendedor { get; set; } = "";
        public bool Agotado { get; set; }
    }
}