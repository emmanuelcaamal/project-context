using Microsoft.AspNetCore.Mvc;
using ProjectContext.Models;
using ProjectContext.Services;

namespace ProjectContext.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProjectsController(ProjectService projects, AiService ai, PdfService pdf) : ControllerBase
{
    [HttpGet]
    public IActionResult GetAll() => Ok(projects.GetAll());

    [HttpPost]
    public IActionResult Create([FromBody] CreateProjectRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name)) return BadRequest("Nombre requerido.");
        return Ok(projects.Create(req.Name, req.Color));
    }

    [HttpDelete("{id}")]
    public IActionResult Delete(string id) =>
        projects.Delete(id) ? Ok() : NotFound();

    [HttpGet("{id}/sources")]
    public IActionResult GetSources(string id)
    {
        var project = projects.GetById(id);
        return project == null ? NotFound() : Ok(project.Sources);
    }

    [HttpPost("{id}/sources")]
    public IActionResult AddSource(string id, [FromBody] AddSourceRequest req)
    {
        try
        {
            var source = projects.AddSource(id, req.Name, req.Type, req.Content);
            return Ok(source);
        }
        catch (Exception ex) { return BadRequest(ex.Message); }
    }

    [HttpPost("{id}/sources/upload")]
    public async Task<IActionResult> UploadFile(string id, IFormFile file)
    {
        if (file == null || file.Length == 0) return BadRequest("Archivo vacío.");
        var ext = Path.GetExtension(file.FileName).TrimStart('.').ToLower();
        string content;

        if (ext == "pdf")
        {
            using var stream = file.OpenReadStream();
            content = pdf.ExtractText(stream);
        }
        else
        {
            using var reader = new System.IO.StreamReader(file.OpenReadStream());
            content = await reader.ReadToEndAsync();
        }

        var type = ext is "cs" or "js" or "ts" ? "cs" : ext is "pdf" ? "pdf" : ext is "md" ? "md" : "txt";
        var source = projects.AddSource(id, file.FileName, type, content);
        return Ok(source);
    }

    [HttpDelete("{id}/sources/{sourceId}")]
    public IActionResult RemoveSource(string id, string sourceId) =>
        projects.RemoveSource(id, sourceId) ? Ok() : NotFound();

    [HttpPost("{id}/chat")]
    public async Task<IActionResult> Chat(string id, [FromBody] SendMessageRequest req)
    {
        var project = projects.GetById(id);
        if (project == null) return NotFound();

        // Guardar mensaje del usuario
        projects.AddMessage(id, new ChatMessage { Role = "user", Text = req.Text, Model = "user" });

        // Elegir modelo y enviar
        var model = ai.ChooseModel(req.Text, req.Mode);
        var systemPrompt = ai.BuildSystemPrompt(project);
        var response = await ai.SendAsync(systemPrompt, req.Text, model);

        // Guardar respuesta
        var aiMsg = new ChatMessage
        {
            Role = "ai",
            Text = response.Success ? response.Text : $"Error: {response.Error}",
            Model = model
        };
        projects.AddMessage(id, aiMsg);

        return Ok(new { aiMsg, chosenModel = model, response.Success, response.Error });
    }

    [HttpGet("{id}/messages")]
    public IActionResult GetMessages(string id)
    {
        var project = projects.GetById(id);
        return project == null ? NotFound() : Ok(project.Messages);
    }
}
