using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using TableX.Models;

namespace TableX.Services
{
    public class MesaService
    {
        private readonly HttpClient _client;

        public MesaService(HttpClient client)
        {
            _client = client;
        }

        // GET api/mesas -> todas las mesas (necesita el token).
        
        public async Task<List<Mesa>> GetAllAsync()
        {
            var response = await _client.GetAsync("api/mesas");

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<List<Mesa>>() ?? new List<Mesa>();
        }

        // POST api/mesas -> crea una mesa con el primer número libre y la devuelve (necesita token de caja).
 
        public async Task<Mesa> CreateAsync()
        {
            var mesas = await GetAllAsync();
            var numero = PrimerNumeroLibre(mesas);

            var response = await _client.PostAsJsonAsync("api/mesas", new { numero });

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<Mesa>() ?? new Mesa { Numero = numero };
        }

        public static int PrimerNumeroLibre(IEnumerable<Mesa> mesas)
        {
            var usados = new HashSet<int>(mesas.Select(m => m.Numero));

            var numero = 1;
            while (usados.Contains(numero))
                numero++;

            return numero;
        }
    }
}
