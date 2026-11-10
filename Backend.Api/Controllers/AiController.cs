using Backend.Core;
using Backend.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace Backend.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Pide el candado JWT
    public class AiController : ControllerBase
    {
        private readonly IDataRepository<Smartphone> _repository;
        private readonly OllamaService _aiService;

        public AiController(IDataRepository<Smartphone> repository, OllamaService aiService)
        {
            _repository = repository;
            _aiService = aiService;
        }

        public class PreguntaRequest
        {
            public string Pregunta { get; set; } = string.Empty;
        }

        [HttpPost("ask")]
        public async Task<IActionResult> Ask([FromBody] PreguntaRequest request)
        {
            // Coge los móviles de tu memoria
            var catalogo = await _repository.GetAllAsync();
            var catalogoTexto = JsonSerializer.Serialize(catalogo);

            // Crea la orden estricta para la IA
            var promptFinal = $"Eres un asistente de una tienda de móviles. Responde a esta pregunta basándote SOLO en este catálogo de datos: {catalogoTexto}. Pregunta del usuario: {request.Pregunta}";

            // Se lo manda a Ollama y espera respuesta
            var respuesta = await _aiService.AskAsync(promptFinal);

            return Ok(new { respuesta = respuesta });
        }
    }
}