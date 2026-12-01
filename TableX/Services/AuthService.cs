using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using TableX.Models;

namespace TableX.Services
{
    public class AuthService
    {
        private readonly HttpClient _client;

        public AuthService(HttpClient client)
        {
            _client = client;
        }

        // Devuelve null si el usuario o el PIN están mal
        public async Task<LoginResponse?> LoginAsync(string username, string pin)
        {
            var response = await _client.PostAsJsonAsync(
                "api/auth/login",
                new { username, password = pin });

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return null;

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<LoginResponse>();
        }
    }
}
