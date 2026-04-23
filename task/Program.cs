using System.Reflection;
using Microsoft.EntityFrameworkCore;
using task;
using task.Data;
using task.Options;
using task.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    options.IncludeXmlComments(xmlPath);
});

builder.Services.Configure<TerminalImportOptions>(
    builder.Configuration.GetSection(TerminalImportOptions.SectionName));

var connectionString = builder.Configuration.GetConnectionString("DellinDictionary")
    ?? throw new InvalidOperationException("Connection string 'DellinDictionary' is not configured.");

builder.Services.AddDbContext<DellinDictionaryDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddSingleton<ITerminalImportService, TerminalImportService>();
builder.Services.AddHostedService<TerminalImportWorker>();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Terminals API v1");
        options.RoutePrefix = string.Empty;
    });
}

app.UseRouting();
app.MapControllers();
app.Run();
