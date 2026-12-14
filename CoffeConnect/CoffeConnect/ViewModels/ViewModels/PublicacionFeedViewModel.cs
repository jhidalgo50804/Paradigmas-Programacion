namespace CoffeConnect.Models
{
    public class PublicacionFeedViewModel
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = "";
        public string Tema { get; set; } = "";
        public string Descripcion { get; set; } = "";
        public string? ImagenUrl { get; set; }
        public DateTime FechaCreacion { get; set; }
        public string NombreAutor { get; set; } = "";
        public string? RegionAutor { get; set; }
        public int TotalLikes { get; set; }
        public int TotalComentarios { get; set; }
        public bool YoLeDiLike { get; set; }
        public List<ComentarioFeedViewModel> UltimosComentarios { get; set; } = new();
    }

    public class ComentarioFeedViewModel
    {
        public string Texto { get; set; } = "";
        public DateTime Fecha { get; set; }
        public string NombreAutor { get; set; } = "";
    }

    public class UsuarioSugeridoViewModel
    {
        public string Id { get; set; } = "";
        public string NombreCompleto { get; set; } = "";
        public string? Region { get; set; }
    }
}