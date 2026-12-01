using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using TableX.Models;

namespace TableX.Services
{
    public class UserService
    {
        private readonly HttpClient _client;

        public UserService(HttpClient client)
        {
            _client = client;
        }

        // Ahora no se usa: el login ya trae el usuario
        public async Task<UserInfo?> GetMeAsync()
        {
            var response = await _client.GetAsync("api/auth/Me");

            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<UserInfo>();
        }

        public async Task<List<UserInfo>> GetAllAsync()
        {
            var response = await _client.GetAsync("api/users/all");

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<List<UserInfo>>() ?? new List<UserInfo>();
        }

        public async Task DeleteAsync(int id)
        {
            var response = await _client.DeleteAsync($"api/users/{id}");

            response.EnsureSuccessStatusCode();
        }

        // No envía la contraseña, así que se queda la que tenía
        public async Task<UserInfo> UpdateAsync(int id, string username, string role)
        {
            var response = await _client.PutAsJsonAsync($"api/users/{id}", new { username, role });

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<UserInfo>()
                ?? new UserInfo { Id = id, Username = username, Role = role };
        }

        public async Task<UserInfo> CreateAsync(string username, string password, string role)
        {
            var response = await _client.PostAsJsonAsync("api/users/register", new { username, password, role });

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<UserInfo>()
                ?? new UserInfo { Username = username, Role = role };
        }
    }
}
