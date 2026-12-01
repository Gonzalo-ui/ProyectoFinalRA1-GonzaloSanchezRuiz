using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace Backend.Api.Services
{
    public class McpClientService
    {
        private readonly AppConfigOptions _options;
        private readonly HttpClient _httpClient;

        public McpClientService(IOptions<AppConfigOptions> options)
        {
            _options = options.Value;
            _httpClient = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        }

        public async Task<string> ProcessQueryAsync(string question)
        {
            if (string.IsNullOrWhiteSpace(question))
                return "Escribe una pregunta válida.";

            // 1. Si RouterMode es "Rules", intentamos resolver primero con reglas manuales vía MCP
            if (_options.RouterMode.Equals("Rules", StringComparison.OrdinalIgnoreCase))
            {
                var ruleResult = await TryResolveWithRulesAsync(question);
                if (ruleResult != null)
                {
                    return $"[Enrutador: Reglas MCP]\n{ruleResult}";
                }
            }

            // 2. Si RouterMode es "LLM" o ninguna regla coincidió, usamos el LLM (Ollama) alimentado por MCP
            string catalogContext = await CallMcpToolAsync("get_all_smartphones");
            string llmAnswer = await AskOllamaWithContextAsync(question, catalogContext);
            return $"[Enrutador: LLM Ollama + MCP]\n{llmAnswer}";
        }

        private async Task<string?> TryResolveWithRulesAsync(string question)
        {
            string q = question.ToLowerInvariant();

            if (q.Contains("caro") || q.Contains("mayor precio") || q.Contains("más vale"))
                return await CallMcpToolAsync("get_most_expensive");

            if (q.Contains("barato") || q.Contains("menor precio") || q.Contains("económico") || q.Contains("economico"))
                return await CallMcpToolAsync("get_cheapest");

            if (q.Contains("cuántos") || q.Contains("cuantos") || q.Contains("total") || q.Contains("stock") || q.Contains("inventario"))
                return await CallMcpToolAsync("get_inventory_summary");

            string[] knownBrands = ["samsung", "apple", "xiaomi", "google", "oneplus", "motorola", "sony", "huawei", "oppo", "realme"];
            foreach (var brand in knownBrands)
            {
                if (q.Contains(brand))
                {
                    return await CallMcpToolAsync("search_by_brand", new JsonObject { ["brand"] = brand });
                }
            }

            return null; // No coincide con ninguna regla -> pasa al LLM
        }

        private async Task<string> CallMcpToolAsync(string toolName, JsonObject? arguments = null)
        {
            string serverExe = Path.Combine(AppContext.BaseDirectory, "Backend.McpServer.exe");
            if (!File.Exists(serverExe))
                return $"Error: No se encontró el servidor MCP en {serverExe}.";

            var psi = new ProcessStartInfo
            {
                FileName = serverExe,
                Arguments = $"\"{Directory.GetCurrentDirectory()}\"",
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process == null)
                return "Error al iniciar el proceso MCP Server.";

            // Handshake MCP: initialize
            var initReq = new JsonObject
            {
                ["jsonrpc"] = "2.0",
                ["id"] = 1,
                ["method"] = "initialize",
                ["params"] = new JsonObject
                {
                    ["protocolVersion"] = "2024-11-05",
                    ["clientInfo"] = new JsonObject { ["name"] = "BackendApiMcpClient", ["version"] = "1.0.0" }
                }
            };
            await process.StandardInput.WriteLineAsync(initReq.ToJsonString());
            await process.StandardOutput.ReadLineAsync();

            // Notificación initialized
            var notif = new JsonObject
            {
                ["jsonrpc"] = "2.0",
                ["method"] = "notifications/initialized"
            };
            await process.StandardInput.WriteLineAsync(notif.ToJsonString());

            // Llamada a la herramienta MCP: tools/call
            var callReq = new JsonObject
            {
                ["jsonrpc"] = "2.0",
                ["id"] = 2,
                ["method"] = "tools/call",
                ["params"] = new JsonObject
                {
                    ["name"] = toolName,
                    ["arguments"] = arguments ?? new JsonObject()
                }
            };
            await process.StandardInput.WriteLineAsync(callReq.ToJsonString());
            string? responseLine = await process.StandardOutput.ReadLineAsync();

            process.StandardInput.Close();
            await process.WaitForExitAsync();

            if (string.IsNullOrWhiteSpace(responseLine))
                return "El servidor MCP no devolvió respuesta.";

            var json = JsonNode.Parse(responseLine);
            return json?["result"]?["content"]?[0]?["text"]?.GetValue<string>()
                   ?? "Sin contenido en la respuesta MCP.";
        }

        private async Task<string> AskOllamaWithContextAsync(string question, string catalogContext)
        {
            try
            {
                // Detectamos automáticamente el modelo instalado en Ollama
                string modelName = "llama3.2";
                var tagsRes = await _httpClient.GetAsync("http://localhost:11434/api/tags");
                if (tagsRes.IsSuccessStatusCode)
                {
                    var tagsJson = await tagsRes.Content.ReadFromJsonAsync<JsonElement>();
                    if (tagsJson.TryGetProperty("models", out var modelsArr) && modelsArr.GetArrayLength() > 0)
                    {
                        modelName = modelsArr[0].GetProperty("name").GetString() ?? modelName;
                    }
                }

                string prompt = $"""
                    Eres un asistente experto de una tienda de smartphones. Responde en español de forma clara y directa usando únicamente los siguientes datos reales obtenidos del servidor MCP:

                    {catalogContext}

                    Pregunta del usuario: {question}
                    """;

                var payload = new
                {
                    model = modelName,
                    prompt = prompt,
                    stream = false
                };

                var response = await _httpClient.PostAsJsonAsync("http://localhost:11434/api/generate", payload);
                if (!response.IsSuccessStatusCode)
                    return $"Error al consultar Ollama ({(int)response.StatusCode}).";

                var result = await response.Content.ReadFromJsonAsync<JsonElement>();
                return result.TryGetProperty("response", out var respProp)
                    ? respProp.GetString() ?? "Sin respuesta del modelo."
                    : "Respuesta vacía de Ollama.";
            }
            catch (Exception ex)
            {
                return $"No se pudo conectar con Ollama: {ex.Message}";
            }
        }
    }
}