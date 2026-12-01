namespace TableX.Models
{
    // Usuario como viene de la API
    public class UserInfo
    {
        public int Id { get; set; }
        public string? Username { get; set; }
        public string? Role { get; set; } // "caja" o "camarero"
    }
}
