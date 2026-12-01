using Backend.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers
{
    public class AiQuestionRequest
    {
        public string Pregunta { get; set; } = string.Empty;
    }

    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AiController : ControllerBase
    {
        private readonly McpClientService _mcpClient;

        public AiController(McpClientService mcpClient)
        {
            _mcpClient = mcpClient;
        }

        [HttpPost("ask")]
        public async Task<IActionResult> Ask([FromBody] AiQuestionRequest request)
        {
            var answer = await _mcpClient.ProcessQueryAsync(request.Pregunta);
            return Ok(new { respuesta = answer });
        }
    }
}