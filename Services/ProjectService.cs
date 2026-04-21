using System.Text.Json;
using ProjectContext.Models;

namespace ProjectContext.Services;

public class ProjectService
{
    private readonly string _dataPath;
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public ProjectService(IConfiguration config)
    {
        _dataPath = config["DataPath"] ?? Path.Combine(AppContext.BaseDirectory, "Data", "projects");
        Directory.CreateDirectory(_dataPath);
    }

    public List<Project> GetAll()
    {
        var projects = new List<Project>();
        foreach (var file in Directory.GetFiles(_dataPath, "*.json"))
        {
            try
            {
                var json = File.ReadAllText(file);
                var project = JsonSerializer.Deserialize<Project>(json, _jsonOptions);
                if (project != null) projects.Add(project);
            }
            catch { /* ignorar archivos corruptos */ }
        }
        return projects.OrderBy(p => p.CreatedAt).ToList();
    }

    public Project? GetById(string id)
    {
        var file = FilePath(id);
        if (!File.Exists(file)) return null;
        var json = File.ReadAllText(file);
        return JsonSerializer.Deserialize<Project>(json, _jsonOptions);
    }

    public Project Create(string name, string color)
    {
        var project = new Project { Name = name, Color = color };
        project.Messages.Add(new ChatMessage
        {
            Role = "ai",
            Text = $"Proyecto \"{name}\" creado. Agrega fuentes para darme contexto.",
            Model = "system"
        });
        Save(project);
        return project;
    }

    public bool Delete(string id)
    {
        var file = FilePath(id);
        if (!File.Exists(file)) return false;
        File.Delete(file);
        return true;
    }

    public Source AddSource(string projectId, string name, string type, string content)
    {
        var project = GetById(projectId) ?? throw new Exception("Proyecto no encontrado");
        var source = new Source
        {
            Name = name,
            Type = type,
            Content = content,
            SizeBytes = System.Text.Encoding.UTF8.GetByteCount(content)
        };
        project.Sources.Add(source);
        Save(project);
        return source;
    }

    public bool RemoveSource(string projectId, string sourceId)
    {
        var project = GetById(projectId);
        if (project == null) return false;
        var removed = project.Sources.RemoveAll(s => s.Id == sourceId) > 0;
        if (removed) Save(project);
        return removed;
    }

    public ChatMessage AddMessage(string projectId, ChatMessage message)
    {
        var project = GetById(projectId) ?? throw new Exception("Proyecto no encontrado");
        project.Messages.Add(message);
        // Mantener máximo 100 mensajes por proyecto
        if (project.Messages.Count > 100)
            project.Messages = project.Messages.TakeLast(100).ToList();
        Save(project);
        return message;
    }

    public void Save(Project project)
    {
        var json = JsonSerializer.Serialize(project, _jsonOptions);
        File.WriteAllText(FilePath(project.Id), json);
    }

    private string FilePath(string id) => Path.Combine(_dataPath, $"{id}.json");
}
