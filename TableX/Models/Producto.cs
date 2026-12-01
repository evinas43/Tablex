namespace TableX.Models
{
    // Producto tal como lo devuelve la API (ProductoDto): { "id": 1, "name": "Café", "type": "bebida", "precio": 1.50 }
    public class Producto
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Type { get; set; } // "comestible" o "bebida"
        public decimal Precio { get; set; }
    }
}
