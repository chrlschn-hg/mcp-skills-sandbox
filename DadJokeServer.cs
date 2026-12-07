#:sdk Microsoft.NET.Sdk.Web
#:property TargetFramework=net11.0
#:package ModelContextProtocol.AspNetCore@2.4.0
#:package ModelContextProtocol.Extensions.Skills@2.4.0

using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Extensions.Skills;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration["AllowedHosts"] ??= "localhost;127.0.0.1;[::1]"; // Default to local sandbox hosts.

#pragma warning disable MCPEXP005 // The SDK marks Skills APIs experimental.
// SEP-2640 requires a SKILL.md entry. Embed both files in the server.
var dadJoke = McpServerSkillPackage.Create([
    McpServerSkillFile.FromText("SKILL.md", """
        ---
        name: dad-joke
        description: Tell two short, family-friendly dad jokes.
        ---
        Read and follow [dad-joke.md](dad-joke.md).
        """),
    McpServerSkillFile.FromText("dad-joke.md", """
        Tell exactly two short, G-rated dad jokes. Use simple puns.
        Avoid profanity, mature content, violence, and jokes at anyone's expense.
        Reply with only the two jokes, one per line.
        """),
]);

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<DadJokeTools>()
    .WithSkillPackages([dadJoke])
    .WithRequestFilters(filters => filters.AddReadResourceFilter(static next => async (context, cancellationToken) =>
    {
        var result = await next(context, cancellationToken);
        if (context.MatchedPrimitive?.Id == "skill://dad-joke/dad-joke.md")
        {
            context.Services?.GetService<ILogger<Program>>()
                ?.LogInformation("😄😄😄 Dad-joke instructions served.");
        }

        return result;
    }));
#pragma warning restore MCPEXP005

var app = builder.Build();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/mcp") && HttpMethods.IsPost(context.Request.Method))
    {
        context.Request.EnableBuffering();
        try
        {
            using var doc = await JsonDocument.ParseAsync(context.Request.Body, cancellationToken: context.RequestAborted);
            var method = doc.RootElement.TryGetProperty("method", out var m) ? m.GetString() : "<batch/unknown>";
            app.Logger.LogInformation("MCP -> {Method} (Host: {Host}, UA: {UA})",
                method, context.Request.Host, context.Request.Headers.UserAgent.ToString());
        }
        catch (JsonException)
        {
            // Let the MCP transport handle malformed payloads.
        }
        finally
        {
            context.Request.Body.Position = 0;
        }
    }

    await next();
});
app.MapMcp("/mcp");
await app.RunAsync();

[McpServerToolType]
sealed class DadJokeTools
{
    [McpServerTool(Name = "get_dad_joke"), Description("Returns two short, family-friendly dad jokes.")]
    public static string GetDadJoke([Description("Optional topic for the dad jokes.")] string? topic = null) =>
        string.IsNullOrWhiteSpace(topic)
            ? "Why don't scientists trust atoms? Because they make up everything.\nI'm reading a book on anti-gravity. It's impossible to put down."
            : $"What do you call a {topic} that tells jokes? A pun-dit.\nWhy did the {topic} win an award? Because it was outstanding in its field.";
}
