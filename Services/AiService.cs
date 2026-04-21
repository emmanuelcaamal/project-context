using System.Text;
using System.Text.Json;
using ProjectContext.Models;

namespace ProjectContext.Services;

public class AiService
{
    private readonly IConfiguration _config;
    private readonly ILogger<AiService> _logger;
    private readonly HttpClient _http;

    // Palabras clave que indican consulta compleja → Claude
    private static readonly string[] ComplexKeywords =
    [
        "arquitectura", "diseña", "refactor", "analiz", "compara", "explica cómo",
        "strategy", "pattern", "microservicio", "implementa", "decisión", "migra",
        "optimiz", "escala", "seguridad", "rendimiento", "debug", "investiga"
    ];

    public AiService(IConfiguration config, ILogger<AiService> logger, IHttpClientFactory httpFactory)
    {
        _config = config;
        _logger = logger;
        _http = httpFactory.CreateClient();
    }

    public string ChooseModel(string prompt, string mode)
    {
        if (mode == "claude") return "claude";
        if (mode == "ollama") return "ollama";

        // Modo auto: detectar complejidad
        var lower = prompt.ToLowerInvariant();
        return ComplexKeywords.Any(k => lower.Contains(k)) ? "claude" : "ollama";
    }

    public async Task<ChatResponse> SendAsync(string systemPrompt, string userMessage, string model)
    {
        return model == "claude"
            ? await SendToClaudeAsync(systemPrompt, userMessage)
            : await SendToOllamaAsync(systemPrompt, userMessage);
    }

    private async Task<ChatResponse> SendToClaudeAsync(string systemPrompt, string userMessage)
    {
        var apiKey = _config["Claude:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
            return new ChatResponse("", "claude", false, "API Key de Claude no configurada.");

        try
        {
            var request = new
            {
                model = _config["Claude:Model"] ?? "claude-haiku-4-5-20251001",
                max_tokens = 2048,
                system = systemPrompt,
                messages = new[] { new { role = "user", content = userMessage } }
            };

            var req = new HttpRequestMessage(HttpMethod.Post, "https://api.anthropic.com/v1/messages");
            req.Headers.Add("x-api-key", apiKey);
            req.Headers.Add("anthropic-version", "2023-06-01");
            req.Content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");

            var res = await _http.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();

            if (!res.IsSuccessStatusCode)
                return new ChatResponse("", "claude", false, $"Error Claude API: {res.StatusCode}");

            using var doc = JsonDocument.Parse(body);
            var text = doc.RootElement
                .GetProperty("content")[0]
                .GetProperty("text")
                .GetString() ?? "";

            return new ChatResponse(text, "claude", true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error llamando a Claude API");
            return new ChatResponse("", "claude", false, ex.Message);
        }
    }

    private async Task<ChatResponse> SendToOllamaAsync(string systemPrompt, string userMessage)
    {
        var ollamaUrl = _config["Ollama:Url"] ?? "http://localhost:11434";
        var ollamaModel = _config["Ollama:Model"] ?? "llama3";

        try
        {
            var request = new
            {
                model = ollamaModel,
                prompt = $"{systemPrompt}\n\nUsuario: {userMessage}",
                stream = false
            };

            var res = await _http.PostAsync(
                $"{ollamaUrl}/api/generate",
                new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json")
            );

            var body = await res.Content.ReadAsStringAsync();

            if (!res.IsSuccessStatusCode)
                return new ChatResponse("", "ollama", false, $"Error Ollama: {res.StatusCode}");

            using var doc = JsonDocument.Parse(body);
            var text = doc.RootElement.GetProperty("response").GetString() ?? "";

            return new ChatResponse(text, "ollama", true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error llamando a Ollama");
            return new ChatResponse("", "ollama", false, $"Ollama no disponible en {ollamaUrl}: {ex.Message}");
        }
    }

    public string BuildSystemPrompt(Project project)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Eres un asistente técnico experto. Proyecto activo: \"{project.Name}\".");
        sb.AppendLine("Responde siempre en español. Sé directo y técnico.");

        if (project.Sources.Count > 0)
        {
            sb.AppendLine("\n## Contexto del proyecto (fuentes cargadas)\n");
            foreach (var source in project.Sources)
            {
                sb.AppendLine($"### {source.Name} ({source.Type.ToUpper()})");
                sb.AppendLine(source.Content);
                sb.AppendLine();
            }
        }
        else
        {
            sb.AppendLine("\nNo hay fuentes cargadas. Responde con conocimiento general sobre .NET y arquitectura de software.");
        }

        return sb.ToString();
    }
}
