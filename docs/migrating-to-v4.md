# Migrating to v4

In v4, unifocl reaches the Unity Editor only through Unity's official CLI (`unity`) and the `com.unity.pipeline` package. The HTTP listener that earlier versions ran inside the Editor is gone.

Commands, JSON envelopes, ExecV2 operations and `[UnifoclCommand]` tools keep their names and shapes. Most projects only need the new prerequisites and one `/init`.

## Requirements

| | v3 | v4 |
| --- | --- | --- |
| Unity | 2020.1 or later | **6000.0 or later** for anything that needs an Editor |
| Unity CLI | not used | **required** (`unity`) |
| `com.unity.pipeline` | not used | **required**; `/init` adds it |

If your project is on an older Unity version, stay on unifocl v3.

## Upgrade steps

1. Install the Unity CLI and check that `unity --version` works. unifocl looks for it in `UNIFOCL_UNITY_CLI`, then on `PATH`, then in `~/.unity/bin`.
2. Update unifocl to v4.
3. Close any Editor that has the project open. An Editor that is already running may not pick up the new packages until it restarts.
4. Run `/init` in the project. It updates the embedded unifocl package and adds `com.unity.pipeline` with `unity pipeline install`.
5. Commit the change to `Packages/manifest.json` and `Packages/packages-lock.json`.
6. Run `/open <project>`, then `/status`.

### Going back to v3

v3 does not remove files that only v4 installs, and they can break the build. Close the Editor, delete `Packages/com.unifocl.cli`, then run `/init` with v3. You can also remove `com.unity.pipeline` from `Packages/manifest.json`.

## What changed

### Opening and closing

- **An Editor that already has the project open is used as it is**, GUI or batchmode.
- **Otherwise `/open` starts a batchmode Editor** with `unity open --batchmode --until-ready`. Its log is `Library/unifocl/editor.log`.
- **`/close` shuts down batchmode Editors only.** A GUI Editor stays open and the session detaches.
- **Closing a batchmode Editor does not save.** Scenes whose unsaved changes were dropped are listed as a warning.
- **Idle batchmode Editors quit** after 600 seconds without a unifocl command. Set `UNIFOCL_EDITOR_IDLE_TIMEOUT_SECONDS` to change this.
- **`--allow-unsafe` no longer passes `-noUpm`**, because Pipeline is itself a UPM package. An Editor with compile errors can now fail to start even with `--allow-unsafe`; run `/validate scripts` first to find them.

### Ports

Nothing listens on the port unifocl shows for a project. It is now an id derived from the project path, so `--attach-port` and `/daemon ps` still work, but an HTTP request to that port gets no answer. `.unifocl/bridge.json` no longer records it.

### Removed

| Removed | Use instead |
| --- | --- |
| HTTP requests to the Editor (`/hierarchy/*`, `/project/*`, `/runtime/*`, …) | `unifocl exec`, the unifocl MCP server, or `unity command unifocl.bridge …` |
| Host mode launch through `-executeMethod` | `/open` |

unifocl's own ExecV2 service (`/agent/*`, over a Unix domain socket) is a separate process and is unchanged.

### New

- **`/preview <group> <command> [argsJson]`** runs any Pipeline command in a sandbox, reports what it changed, then undoes it. See the [Command Reference](command-reference.md#previewing-any-unity-pipeline-command-preview).
- **unifocl's operations are also Pipeline commands**, so `unity command` and `unity mcp` can call them directly. The groups are `unifocl`, `unifocl.bridge`, `unifocl.sandbox` and `unifocl.tool.<prefix>`.

## Unity's Terms of Service

Unity's [Terms of Service](https://unity.com/legal/terms-of-service), as updated on November 16, 2026, restrict how AI agents and other automated callers may use Unity:

- **Section 17.2(ff)** allows automated access only as "Authorized Agentic Access".
- **Section 26** defines that term and names the Unity command line interface as an approved interface. It says that "agents and other automated callers that you operate are authorized for access through the Unity command line interface".
- **Section 17.2(gg)** separately restricts plugins and third-party integrations that Unity has not authorized in writing.

v4 was built around Section 26: unifocl starts, finds, drives and closes the Editor through the Unity CLI. That includes two features that used to start other Unity programs:

- **Test runs without an attached Editor** (`/test run`, always for PlayMode) use `unity test`. `/test list` opens a batchmode Editor with `unity open`.
- **Installing a missing build module** uses `unity install-modules` instead of Unity Hub. unifocl never accepts a license for you: if a module needs one, the install stops and shows the command to run yourself.

unifocl is not affiliated with or endorsed by Unity, and Unity has not reviewed or authorized it. This section is a summary, not legal advice. Read the terms and decide whether your use complies.

## Troubleshooting

| Symptom | What to do |
| --- | --- |
| "The official Unity CLI was not found" | Install it, put `unity` on `PATH`, or set `UNIFOCL_UNITY_CLI` to its full path. |
| The Editor runs but "does not answer unifocl.bridge commands" | Check that the project is on Unity 6000.0 or later, run `/init`, then restart the Editor. |
| `/open` reports compile errors | Fix them, checking with `/validate scripts`. The full log is `Library/unifocl/editor.log`. |
| A batchmode Editor quit by itself | It reached the idle timeout. Run `/open` again or raise `UNIFOCL_EDITOR_IDLE_TIMEOUT_SECONDS`. |
