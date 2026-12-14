namespace CoffeConnect.Models
{
    public class Recurso
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = "";
        public string Descripcion { get; set; } = "";
        public string Link { get; set; } = ""; // Ej: https://...
        public string? Categoria { get; set; } // Guía, Video, Artículo, PDF
        public DateTime Fecha { get; set; } = DateTime.Now;
    }
}