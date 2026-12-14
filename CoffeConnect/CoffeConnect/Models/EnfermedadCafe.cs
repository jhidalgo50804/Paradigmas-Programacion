namespace CoffeConnect.Models
{
    public class EnfermedadCafe
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = "";
        public string Descripcion { get; set; } = "";
        public string Zona { get; set; } = ""; // Ej: San José, Alajuela, Zona Sur
        public string? ImagenUrl { get; set; }
        public DateTime Fecha { get; set; } = DateTime.Now;
    }
}