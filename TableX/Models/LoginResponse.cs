using System;

namespace TableX.Models
{
    // Lo que devuelve la API al hacer login
    public class LoginResponse
    {
        public string? Token { get; set; }
        public DateTime ExpiresAt { get; set; }
        public UserInfo? User { get; set; }
    }
}
