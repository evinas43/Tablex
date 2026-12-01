using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using TableX.Models;

namespace TableX.Services
{
    public class ProductoService
    {
        private readonly HttpClient _client;

        public ProductoService(HttpClient client)
        {
            _client = client;
        }

        // GET api/productos -> todos los productos (necesita el token).
        public async Task<List<Producto>> GetAllAsync()
        {
            var response = await _client.GetAsync("api/productos");

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<List<Producto>>() ?? new List<Producto>();
        }

        // POST api/productos -> crea el producto y lo devuelve (necesita token de caja).
        // type: "comestible" o "bebida". Si la API responde con error (400, 401, 403...) lanza HttpRequestException.
        public async Task<Producto> CreateAsync(string name, string type, decimal precio)
        {
            var response = await _client.PostAsJsonAsync("api/productos", new { name, type, precio });

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<Producto>()
                ?? new Producto { Name = name, Type = type, Precio = precio };
        }
    }
}
