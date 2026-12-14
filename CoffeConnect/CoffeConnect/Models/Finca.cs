namespace CoffeConnect.Models
{
    public class Finca
    {
        public int Id { get; set; }

        // Relación con el usuario - 1 usuario = 1 finca
        public string UserId { get; set; } = "";
        public ApplicationUser User { get; set; } = null!;

        // DATOS QUE ME PEDISTE
        public string NombreFinca { get; set; } = "";
        public string Ubicacion { get; set; } = ""; // Ej: Pérez Zeledón, San José
        public decimal CantidadTerreno { get; set; } // Total en manzanas
        public decimal TerrenoSembradoCafe { get; set; } // En manzanas
        public decimal ProduccionPorManzana { get; set; } // En fanegas / quintales por manzana
        public string PlagasComunes { get; set; } = ""; // Ej: Roya, Broca, Ojo de gallo

        // 3 FOTOS
        public string? Foto1Url { get; set; }
        public string? Foto2Url { get; set; }
        public string? Foto3Url { get; set; }

        // DATOS EXTRA QUE TE RECOMIENDO
        public string? VariedadCafe { get; set; } // Caturra, Catuaí, Geisha, etc.
        public int? Altitud { get; set; } // msnm
        public string? TipoSuelo { get; set; } // Arcilloso, Franco, Volcánico
        public string? SistemaRiego { get; set; } // Lluvia, Goteo, Aspersión
        public int? CantidadPlantas { get; set; }
        public int? CantidadTrabajadores { get; set; }
        public DateTime? FechaSiembra { get; set; }
        public string? Certificaciones { get; set; } // Rainforest, Orgánico, etc.
        public string? Notas { get; set; } // Observaciones generales

        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public DateTime FechaActualizacion { get; set; } = DateTime.Now;
    }
}