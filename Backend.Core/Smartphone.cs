using System.ComponentModel.DataAnnotations;

namespace Backend.Core
{
    public class Smartphone
    {
        public int Id { get; set; }
        public string Marca { get; set; } = string.Empty;
        public string Modelo { get; set; } = string.Empty;
        public decimal Precio { get; set; }
        public int Stock { get; set; }
        public string SistemaOperativo { get; set; } = string.Empty;
        public bool Activo { get; set; }

        // El parámetro extra que acabamos de añadir en el CSV
        public string Estado { get; set; } = string.Empty;
    }
}