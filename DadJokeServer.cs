#:sdk Microsoft.NET.Sdk.Web
#:property TargetFramework=net11.0
#:package ModelContextProtocol.AspNetCore@2.4.0
#:package ModelContextProtocol.Extensions.Skills@2.4.0

using ModelContextProtocol.Extensions.Skills;
using ModelContextProtocol.Protocol;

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
    // Codex and Copilot call tools/list during startup.
    .WithListToolsHandler(static (_, _) => ValueTask.FromResult(new ListToolsResult { Tools = [] }))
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
app.MapMcp("/mcp");
await app.RunAsync();
