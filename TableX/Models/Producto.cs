namespace TableX.Models
{
    // Producto como viene de la API
    public class Producto
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Type { get; set; } // "comestible" o "bebida"
        public decimal Precio { get; set; }
    }
}
