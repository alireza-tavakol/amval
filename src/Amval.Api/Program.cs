using System.Xml.Linq;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddPolicy("WebShell", policy =>
    {
        policy.WithOrigins(
                "http://localhost:5198",
                "https://localhost:7202",
                "http://127.0.0.1:5198",
                "https://127.0.0.1:7202")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var connectionString = ReadConnectionStringFromWebConfig("Amval");
builder.Services.AddSingleton(new AmvalDb(connectionString));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("WebShell");

app.MapGet("/api/messages", async (AmvalDb db, CancellationToken cancellationToken) =>
{
    var messages = await db.GetMessagesAsync(cancellationToken);
    return Results.Ok(messages);
})
.WithName("GetMessages");

app.Run();

static string ReadConnectionStringFromWebConfig(string name)
{
    var candidates = new[]
    {
        Path.Combine(AppContext.BaseDirectory, "web.config"),
        Path.Combine(Directory.GetCurrentDirectory(), "web.config")
    };

    var configPath = candidates.FirstOrDefault(File.Exists)
        ?? throw new FileNotFoundException("web.config was not found.");

    var document = XDocument.Load(configPath);
    var connectionString = document
        .Root?
        .Element("connectionStrings")?
        .Elements("add")
        .FirstOrDefault(element => string.Equals((string?)element.Attribute("name"), name, StringComparison.OrdinalIgnoreCase))
        ?.Attribute("connectionString")?
        .Value;

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException($"Connection string '{name}' was not found in web.config.");
    }

    return connectionString;
}

internal sealed record MessageDto(int Id, string Title);

internal sealed class AmvalDb(string connectionString)
{
    public async Task<IReadOnlyList<MessageDto>> GetMessagesAsync(CancellationToken cancellationToken)
    {
        var messages = new List<MessageDto>();

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand("SELECT id, Title FROM dbo.message ORDER BY id;", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            messages.Add(new MessageDto(reader.GetInt32(0), reader.GetString(1)));
        }

        return messages;
    }
}
