# unifocl Built-in MCP Server Architecture

This document explains how `unifocl --mcp-server` is structured, what it is for, and how to connect agent clients by editing their JSON config files.

## Purpose

The built-in MCP server is designed to reduce prompt/token overhead for automation agents by exposing compact command lookup tools instead of requiring agents to read `README.md` or run broad `/help` exploration first.

- Transport: stdio
- Server process: `unifocl --mcp-server`
- SDK: .NET MCP C# SDK (`ModelContextProtocol` + `Microsoft.Extensions.Hosting`)
- Mutation logic: runs in the Unity Editor as `unifocl.bridge` Pipeline commands, which unifocl calls through the official Unity CLI

## Runtime Architecture

```mermaid
flowchart LR
    A["Agent Client (MCP-capable)"] -->|stdio MCP| B["unifocl --mcp-server"]
    B --> C["Command Lookup Tools"]
    C --> D["CliCommandCatalog (root/project/inspector)"]
    A -->|exec /open /dump /...| E["unifocl CLI / agentic mode"]
    E --> F["Unity CLI (unity mcp)"]
    F --> G["Unity Editor (com.unity.pipeline + unifocl commands)"]
```

Architecture boundary:

1. MCP server scope:
   - command discovery and lookup (`ListCommands`, `LookupCommand`)
   - low-token context hydration for agents
2. Editor scope, reached through the Unity CLI:
   - project/hierarchy/inspector/build mutation execution
   - durable mutation lifecycle (`submit -> status -> result`)

## MCP Tools

Current tools exposed by the server:

1. `ListCommands(scope, query, limit)`
   - returns command list from `CliCommandCatalog`
   - use for discovery and filtered browsing
2. `LookupCommand(command, scope)`
   - returns best command matches with signature and description
   - use for exact/near-exact lookup before execution planning

Scopes:

- `root`
- `project`
- `inspector`
- `all` (default)

## Long-Running Commands (`exec`)

A single `exec` call waits **30 seconds** for the underlying CLI process. A command that is
still running at that point is **detached, not cancelled** — the `unifocl` process keeps
running and the work it dispatched keeps going inside the Editor. The call returns a
progress report instead of an error:

| **Status** | **Meaning** |
| --- | --- |
| `booting` | A project lifecycle command (`/open`, `/o`, `/new`, `/clone`, `/recent`) is still starting Unity. |
| `running` | Any other command is still working — `/build addressables`, a bulk `/asset refresh`, `/test run` on a large suite. |

```json
{
  "ok": false,
  "status": "running",
  "data": {
    "message": "Command is still running after 30s and was detached, not cancelled. The work is still in progress.",
    "port": 51873,
    "projectPath": "/path/to/project",
    "elapsedSeconds": 74,
    "inFlight": ["/asset refresh"],
    "hint": "Poll by calling exec again — ..."
  }
}
```

`ok` is `false` only because the result is not in yet. Nothing has gone wrong.

Polling contract:

- **At most one detached run exists at a time.** While one is in flight, every `exec` call
  reports its progress instead of starting anything new — so polling can never duplicate the
  work, and a second CLI process is never spawned alongside it. `exec` calls on a connection
  are serialized to keep this invariant true: they share one session seed, one remembered
  project, and one pending-run slot.
- The real agentic envelope is returned automatically by the first `exec` call made after the
  run finishes.
- `/close` aborts the detached run and executes normally. This is the escape hatch.
- A detached run is force-terminated only after **10 minutes** (lifecycle) or **30 minutes**
  (everything else). That termination is reported explicitly as an error — it is never
  silently swallowed into the result of a later command.

Agents can retrieve the same contract at runtime via
`get_agent_workflow_guide(section='long_running')`.

## Agent JSON Config

Most MCP-capable clients use a JSON object where each MCP server entry defines:

- executable `command`
- launch `args`
- optional `cwd`
- optional `env`

Use this baseline:

```json
{
  "mcpServers": {
    "unifocl": {
      "command": "unifocl",
      "args": ["--mcp-server"],
      "cwd": "/absolute/path/to/your/workspace",
      "env": {
        "UNIFOCL_CONFIG_ROOT": "/absolute/path/to/your/workspace/.local/unifocl-config"
      }
    }
  }
}
```

If `unifocl` is not on PATH, use an absolute binary path:

```json
{
  "mcpServers": {
    "unifocl": {
      "command": "/absolute/path/to/unifocl",
      "args": ["--mcp-server"]
    }
  }
}
```

## Automation Script

To speed up setup across multiple agent clients, use:

`scripts/setup-mcp-agents.sh`

Examples:

```bash
# 1) Configure Codex only
scripts/setup-mcp-agents.sh --workspace . --codex

# 2) Configure Cursor + Claude Code JSON configs in one run
scripts/setup-mcp-agents.sh \
  --workspace . \
  --cursor-config ~/.cursor/mcp.json \
  --claude-config ~/.claude/mcp.json

# 3) Preview changes without writing
scripts/setup-mcp-agents.sh --workspace . --codex --cursor-config ~/.cursor/mcp.json --dry-run
```

Script behavior:

1. Creates workspace-local `UNIFOCL_CONFIG_ROOT` (default: `<workspace>/.local/unifocl-config`).
2. Registers or updates `mcpServers.unifocl` idempotently.
3. Uses `unifocl --mcp-server` if `unifocl` is on PATH; otherwise falls back to:
   - `dotnet run --project <workspace>/src/unifocl/unifocl.csproj -- --mcp-server`
4. For JSON targets, writes a `.bak` backup before updating.

## Per-Agent Notes

Different agent apps store config in different JSON files and may add extra fields (for example, per-server enable flags, startup timeouts, or tool allowlists). The critical part is always the same:

1. register an MCP server named `unifocl`
2. run `unifocl --mcp-server` over stdio
3. keep `cwd` and `env` aligned with the workspace where the agent executes commands

## Verification

After updating agent config:

1. Restart the agent app/session.
2. Confirm tools include `ListCommands` and `LookupCommand`.
3. Run:
   - `LookupCommand("/open", "root")`
   - `ListCommands("project", "build", 20)`

If tools do not appear, re-check:

1. `command` path is valid
2. `args` includes `--mcp-server`
3. client actually supports stdio MCP servers
