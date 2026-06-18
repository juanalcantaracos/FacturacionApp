using System.Net.Http.Json;
using FacturacionApp.Models;

namespace FacturacionApp.Services
{
    public class LecturaApiService
    {
        private readonly HttpClient _httpClient;

        public LecturaApiService()
        {
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(10);
        }

        public async Task<bool> RegistrarLecturaAsync(LecturaInsertable lectura)
        {
            if (string.IsNullOrWhiteSpace(ConfiguracionService.ServerIp))
            {
                return false;
            }

            try
            {
                var response = await _httpClient.PostAsJsonAsync(ConfiguracionService.BaseUrl, lectura);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error de API (Post): {ex.Message}");
                return false;
            }
        }

        public async Task<List<LecturaInsertable>> ObtenerLecturasAsync(int? clienteId = null, int? anio = null)
        {
            if (string.IsNullOrWhiteSpace(ConfiguracionService.ServerIp))
            {
                return new List<LecturaInsertable>();
            }

            try
            {
                var url = ConfiguracionService.BaseUrl;
                var queryParams = new List<string>();
                
                if (clienteId.HasValue) queryParams.Add($"clienteId={clienteId.Value}");
                if (anio.HasValue) queryParams.Add($"año={anio.Value}");

                if (queryParams.Any())
                {
                    url += "?" + string.Join("&", queryParams);
                }

                var response = await _httpClient.GetFromJsonAsync<List<LecturaInsertable>>(url);
                return response ?? new List<LecturaInsertable>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error de API (Get): {ex.Message}");
                return new List<LecturaInsertable>();
            }
        }
    }
}
