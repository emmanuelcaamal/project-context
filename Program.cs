using ProjectContext.Services;
using DotNetEnv;

Env.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddControllers();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<ProjectService>();
builder.Services.AddSingleton<AiService>();
builder.Services.AddSingleton<PdfService>();

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();
app.MapRazorPages();
app.MapControllers();
app.MapGet("/", () => Results.Redirect("/Index"));

app.Run();
