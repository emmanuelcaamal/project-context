using Microsoft.AspNetCore.Mvc;
using ProjectContext.Models;

namespace ProjectContext.Controllers;

[ApiController]
[Route("api/config")]
public class ConfigController(IConfiguration config) : ControllerBase
{
    [HttpPost]
    public IActionResult Save([FromBody] ApiConfigRequest req)
    {
        // Actualiza en memoria (sin reinicio). Para persistir usa appsettings.json.
        if (!string.IsNullOrWhiteSpace(req.ClaudeApiKey))
            ((IConfigurationRoot)config)["Claude:ApiKey"] = req.ClaudeApiKey;
        if (!string.IsNullOrWhiteSpace(req.OllamaUrl))
            ((IConfigurationRoot)config)["Ollama:Url"] = req.OllamaUrl;
        if (!string.IsNullOrWhiteSpace(req.OllamaModel))
            ((IConfigurationRoot)config)["Ollama:Model"] = req.OllamaModel;
        return Ok();
    }
}
