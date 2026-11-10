using System.Text;
using System.Text.Json;

namespace Backend.Api.Services
{
    public class OllamaService
    {
        private readonly HttpClient _httpClient;

        public OllamaService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<string> AskAsync(string prompt)
        {
            var requestBody = new
            {
                model = "llama3",
                prompt = prompt,
                stream = false
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync("http://localhost:11434/api/generate", content);
                if (!response.IsSuccessStatusCode) return "Error: Ollama no respondió bien.";

                var responseString = await response.Content.ReadAsStringAsync();
                using var jsonDocument = JsonDocument.Parse(responseString);
                return jsonDocument.RootElement.GetProperty("response").GetString() ?? "Sin respuesta";
            }
            catch
            {
                return "Error crítico: ¿Seguro que Ollama está abierto?";
            }
        }
    }
}