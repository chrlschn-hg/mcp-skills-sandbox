# MCP Skills Sandbox

## Background

This single-file .NET 11 server tests the MCP Skills extension (SEP-2640) and MCP Tools over Streamable HTTP, along with a Microsoft 365 Copilot plugin scaffold (`m365-plugin/dad-joke-mcp/`) for testing in **Excel** and **M365 Copilot Chat**.

It publishes:
- One SEP-2640 MCP skill (`dad-joke`, with `SKILL.md` → `dad-joke.md`)
- One MCP tool (`get_dad_joke`) for hosts that consume `tools/list` + `tools/call`
- Incoming `/mcp` JSON-RPC method logging (`MCP -> <method>`) to observe client protocol behavior

## How to Run Locally

On macOS with Homebrew, run `brew install mise`. For other methods, see the [mise installation guide](https://mise.jdx.dev/installing-mise.html).

From this directory, install the tools and start the server:

```sh
mise trust mise.toml
mise install
mise run server
```

For watch mode, use `mise run watch` or `mise run server:watch`.

In a second terminal, list the skill and verify its file digests:

```sh
mise run inspector -- --cli --protocol-era modern --transport http \
  --server-url http://127.0.0.1:5000/mcp \
  --method skills/list --verify --require-digests
```

## Testing in Microsoft 365 Copilot / Excel

Microsoft 365 Copilot's orchestrator runs in Microsoft's cloud, so local testing requires exposing `127.0.0.1:5000` over HTTPS (e.g., via Microsoft Dev Tunnels) and sideloading the plugin package to your M365 tenant with **Work IQ Dev Tools (`wiqd`)**.

### Prerequisites

- A Microsoft 365 account with a **Microsoft 365 Copilot** license and **Upload custom apps** enabled in Teams admin center.
- [Work IQ Dev Tools (`wiqd`)](https://microsoft.github.io/wiqd/getting-started/installation/) (requires Node.js 24.15+; `mise.toml` pins `24.23.0`).
- [Dev Tunnels CLI (`devtunnel`)](https://learn.microsoft.com/en-us/azure/developer/dev-tunnels/get-started#install).

### Local Dev & Sideload Loop

1. **Start the server with Dev Tunnel hosts allowed:**
   ```sh
   mise run server:tunnel
   ```
2. **Expose port `5000` with a persistent Dev Tunnel:**
   ```sh
   devtunnel user login
   devtunnel create --allow-anonymous
   devtunnel port create --port-number 5000 --protocol http
   devtunnel host
   ```
   *(Update the tunnel URL in `m365-plugin/dad-joke-mcp/appPackage/manifest.json` and `ai-plugin.json` if creating a new tunnel.)*
3. **Validate and sideload the plugin (`local` personal scope, or `dev` shared scope):**
   ```sh
   wiqd auth login --interactive
   cd m365-plugin/dad-joke-mcp
   wiqd plugin validate --mode source --env local
   wiqd plugin provision --env local
   ```
   For a shared deployment:
   ```sh
   wiqd plugin provision --env dev
   wiqd plugin package --env dev
   wiqd plugin share --env dev --scope users --email <you@domain.com>
   ```
4. **Test in Excel Desktop (macOS):**
   Open the **Copilot** side pane → **Plugins** → enable **Dad Joke MCP**, prompt `"Tell me a dad joke"`, and watch `mise run server:tunnel` for `MCP -> server/discover` and `MCP -> tools/call`.

## Research Findings (M365 Copilot & Excel)

- **SEP-2640 remote MCP skills are not yet called by M365 Copilot (`Sydney 1.0.0`):** Copilot only invokes `server/discover`, `tools/list`, and `tools/call` on remote MCP servers — never `skills/list` or `resources/read`.
- **Both a packaged static skill and MCP tools are required for Excel plugin support:**
  - Package `SKILL.md` inside the M365 app package (`agentSkills` in `manifest.json`) so Excel surfaces it under Plugins/Skills and instructs Copilot when to invoke tools.
  - Expose real MCP tools (`tools/list` + `tools/call`) via `agentConnectors` with a static `mcpToolDescription` file (`toolDescription.json`).
  - A `declarativeAgent` component is optional (only needed if you also want a standalone named agent in Copilot Chat).
- **Host parity:** The sideloaded plugin worked end-to-end in **Excel Desktop (macOS)** (`tools/call` → `get_dad_joke`, `IsError = False`), while **Excel for the Web** did not surface the sideloaded plugin.

## References

- Server and embedded skill/tool · [DadJokeServer.cs](DadJokeServer.cs)
- M365 Copilot plugin package · [m365-plugin/dad-joke-mcp/](m365-plugin/dad-joke-mcp/)
- Tool versions and tasks · [mise.toml](mise.toml) and [global.json](global.json)
- Client configs · [Codex](.codex/config.toml) and [VS Code Copilot and Claude Code](.mcp.json)
- Docs · [SEP-2640](https://modelcontextprotocol.io/seps/2640-skills-extension), [C# SDK Skills](https://csharp.sdk.modelcontextprotocol.io/v2/concepts/skills/skills.html), [M365 Copilot Plugins](https://learn.microsoft.com/en-us/plugins/plugin-type-mcp-servers), [Work IQ Dev Tools](https://microsoft.github.io/wiqd/getting-started/build-a-plugin/), and [MCP Inspector CLI](https://modelcontextprotocol.io/docs/2026-07-28/tools/inspector/cli)
