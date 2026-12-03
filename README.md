# MCP Skills Sandbox

## Background

This single-file .NET 11 server tests the MCP Skills extension over Streamable HTTP. It publishes one skill, `dad-joke`. Its `SKILL.md` links to `dad-joke.md`, which asks the client for two short, G-rated dad jokes.

## How to Run

On macOS with Homebrew, run `brew install mise`. For other methods, see the [mise installation guide](https://mise.jdx.dev/installing-mise.html).

From this directory, install the tools and start the server.

```sh
mise trust mise.toml
mise install
mise run server
```

For watch mode, use `mise run watch` or `mise run server:watch`.

In a second terminal, list the skill and verify its file digests.

```sh
mise run inspector -- --cli --protocol-era modern --transport http \
  --server-url http://127.0.0.1:5000/mcp \
  --method skills/list --verify --require-digests
```

## References

- Server and embedded skill files · [DadJokeServer.cs](DadJokeServer.cs)
- Tool versions and tasks · [mise.toml](mise.toml) and [global.json](global.json)
- Client configs · [Codex](.codex/config.toml) and [VS Code Copilot and Claude Code](.mcp.json)
- Docs · [SEP-2640](https://modelcontextprotocol.io/seps/2640-skills-extension), [C# SDK Skills](https://csharp.sdk.modelcontextprotocol.io/v2/concepts/skills/skills.html), and [MCP Inspector CLI](https://modelcontextprotocol.io/docs/2026-07-28/tools/inspector/cli)
