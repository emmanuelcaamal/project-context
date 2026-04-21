namespace ProjectContext.Models;

public class Project
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "";
    public string Color { get; set; } = "#534AB7";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<Source> Sources { get; set; } = new();
    public List<ChatMessage> Messages { get; set; } = new();
}

public class Source
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "";
    public string Type { get; set; } = "txt"; // md, cs, pdf, txt
    public string Content { get; set; } = "";
    public long SizeBytes { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}

public class ChatMessage
{
    public string Role { get; set; } = "user"; // user | ai
    public string Text { get; set; } = "";
    public string Model { get; set; } = "claude"; // claude | ollama
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// DTOs para la API
public record SendMessageRequest(string ProjectId, string Text, string Mode);
public record AddSourceRequest(string ProjectId, string Name, string Type, string Content);
public record CreateProjectRequest(string Name, string Color);
public record ApiConfigRequest(string ClaudeApiKey, string OllamaUrl, string OllamaModel);
public record ChatResponse(string Text, string Model, bool Success, string? Error = null);
