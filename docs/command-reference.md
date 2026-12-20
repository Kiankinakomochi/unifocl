# Command & TUI Reference

Full reference of all unifocl commands, keybindings, dry-run mechanics, and dynamic C# eval.

unifocl operates through a unified command set. Humans can launch the interactive shell (boot screen) to use **slash commands** (e.g., `/open`) for lifecycle operations and **standard commands** (e.g., `ls`, `cd`) for contextual actions. AI agents access these exact same commands via the stateless `exec` pathway or the built-in MCP server.

## 1. System & Lifecycle Commands

These commands manage your session, project loading, and configuration. In the interactive shell, they are prefixed with a slash (`/`).

| **Command** | **Alias** | **Description** |
| --- | --- | --- |
| `/open <path> [--allow-unsafe]` | `/o` | Open a Unity project. Attaches to the Editor that has it open, or starts one in batchmode, and loads metadata. |
| `/close` | `/c` | Detach from the current project. A batchmode Editor is shut down without saving; a GUI Editor stays open. |
| `/quit` | `/q`, `/exit` | Exit the CLI client (leaves the Editor running). |
| `/daemon <start\|stop\|restart\|ps\|attach\|detach>` | `/d` | Manage the Editors unifocl is attached to. |
| `/new <name> [version]` |  | Bootstrap a new Unity project. |
| `/clone <git-url>` |  | Clone a repository and set up its local unifocl config. |
| `/recent [idx]` |  | List recent projects or open one by index. |
| `/config <get/set/list/reset>` | `/cfg` | Manage CLI preferences (e.g., themes). |
| `/status` | `/st` | Show daemon, mode, editor, project, and session status summary. |
| `/doctor` |  | Run environment and tooling diagnostics. |
| `/scan [--root <dir>] [--depth <n>]` |  | Scan directories for Unity projects. |
| `/info <path?>` |  | Inspect Unity project metadata and protocol details. |
| `/logs [daemon\|unity] [-f]` |  | Show daemon runtime summary or follow logs. |
| `/examples` |  | Show common operational command flows. |
| `/update` |  | Show installed CLI version and update guidance. |
| `/install-hook` |  | Run the Editor dependency install flow (`/init`) against current/open project. |
| `/agent install <codex\|claude> [--workspace <path>] [--server-name <name>] [--config-root <path>] [--dry-run]` |  | Install/update MCP integration for Codex or Claude. |
| `/unity detect` |  | List installed Unity editors. |
| `/unity set <path>` |  | Set default Unity editor path. |
| `/build run [target] [--dev] [--debug] [--clean] [--path <output-path>]` | `/b` | Trigger a Unity player build. If target is omitted, choose from an interactive target selector. |
| `/build exec <Method>` | `/bx` | Execute a static build method (e.g., `CI.Builder.BuildAndroidProd`). |
| `/build scenes` |  | Open an interactive TUI to view, toggle, and reorder build scenes. Needs an interactive terminal. |
| `/build addressables [--clean] [--update]` | `/ba` | Trigger an Addressables content build (full or update mode). |
| `/build cancel` |  | Request cancellation for the active build process via daemon. |
| `/build targets` |  | List platform build support currently available in this Unity Editor. |
| `/build logs` |  | Reopen live build log tail (restartable, with error filtering). Without an interactive terminal, print the last 200 lines and return. |
| `/build snapshot-packages` |  | Snapshot `Packages/manifest.json` to a timestamped file under `.unifocl-runtime/snapshots/`. |
| `/build preflight` |  | Run scene-list + build-settings + packages validators sequentially and report aggregated pass/fail before a build. |
| `/build artifact-metadata` |  | Show file list, sizes, and target from the last captured build report. |
| `/build failure-classify` |  | Classify errors from the last build into CompileError / LinkerError / MissingAsset / ScriptError / Timeout categories. |
| `/build report` |  | Render a consolidated build summary: preflight + artifacts + classified failures. |
| `/upm` |  | Show Unity Package Manager command usage and options. |
| `/upm list [--outdated] [--builtin] [--git]` | `/upm ls` | List installed Unity packages (with optional outdated/builtin/git filters). |
| `/upm install <target>` | `/upm add`, `/upm i` | Install a package by package ID, Git URL, or `file:` target. |
| `/upm remove <id>` | `/upm rm`, `/upm uninstall` | Remove a package by package ID. |
| `/upm update <id> [version]` | `/upm u` | Update a package to latest or a specified version. |
| `/prefab create <idx\|name> <asset-path>` |  | Convert a scene GameObject into a new Prefab Asset on disk. |
| `/prefab apply <idx>` |  | Push instance overrides back to the source Prefab Asset. |
| `/prefab revert <idx>` |  | Discard local overrides, revert to the source Prefab Asset. |
| `/prefab unpack <idx> [--completely]` |  | Break the prefab connection, turning the instance into a regular GameObject. |
| `/prefab variant <source-path> <new-path>` |  | Create a Prefab Variant inheriting from a base prefab. |
| `/animator param add <asset-path> <name> <type>` |  | Add a parameter to an AnimatorController. `<type>` must be `float`, `int`, `bool`, or `trigger`. (SafeWrite) |
| `/animator param remove <asset-path> <name>` |  | Remove an existing parameter from an AnimatorController by name. (DestructiveWrite) |
| `/animator state add <asset-path> <name> [--layer <n>]` |  | Add a new state to the target layer's root state machine (layer 0 by default). (SafeWrite) |
| `/animator transition add <asset-path> <from-state> <to-state> [--layer <n>]` |  | Create a transition between two states in the specified layer. Use `AnyState` as `<from-state>` to route from the Any State. (SafeWrite) |
| `/clip config <asset-path> [--loop-time <bool>] [--loop-pose <bool>]` |  | Modify loop settings of an AnimationClip (`loopTime` / `loopPose`). At least one flag required. (SafeWrite) |
| `/clip event add <asset-path> <time> <function-name> [--string <val>\|--float <val>\|--int <val>]` |  | Insert an `AnimationEvent` at the specified time (seconds). Optionally set one parameter value. (SafeWrite) |
| `/clip event clear <asset-path>` |  | Remove all animation events from a clip. (DestructiveWrite) |
| `/clip curve clear <asset-path>` |  | Remove all property curves and keyframes from a clip. (DestructiveWrite) |
| `/tag <list\|add\|remove>` |  | Manage Unity project tags (built-in and custom). |
| `/tag list` | `/tag ls` | List all tags (built-in and custom). |
| `/tag add <name>` | `/tag a` | Add a new custom tag. Fails if it already exists. |
| `/tag remove <name>` | `/tag rm` | Remove a custom tag. Fails if the tag is a built-in (e.g., Untagged, Player). |
| `/layer <list\|add\|rename\|remove>` |  | Manage Unity project layers (indices 0–31). |
| `/layer list` | `/layer ls` | List all layers with their index and name. |
| `/layer add <name> [--index <idx>]` | `/layer a` | Add a layer. Finds the first empty user slot (8–31) unless `--index` is specified. |
| `/layer rename <old-name\|index> <new-name>` | `/layer rn` | Rename a user layer. Fails for built-in layers 0–7. |
| `/layer remove <name\|index>` | `/layer rm` | Clear a user layer slot. Fails for built-in layers 0–7. |
| `/asset rename <path> <new-name>` |  | Rename an asset at the given path. (DestructiveWrite) |
| `/asset remove <path>` |  | Delete an asset at the given path. (DestructiveWrite) |
| `/asset create <type> <path>` |  | Create a new asset of the given type at path. |
| `/asset create-script <name> <path> [--dry-run]` |  | Create `<name>.cs` from the project script template. `<path>` is a folder under `Assets` or the full target path ending in `<name>.cs`; missing folders are created. Quote paths with spaces. Fails if `<name>` is not a valid C# class name or the file exists. (SafeWrite) |
| `/asset describe <path> [--engine blip\|clip]` |  | Describe asset visually using a local BLIP/CLIP model. (SafeRead) See [§7](#7-asset-describe-local-vision). |
| `/asset get <path> [<field>]` |  | Dump all visible serialized fields (name, type, value) on a ScriptableObject or asset importer. Omit `<field>` for all fields; supply `<field>` to read a single one. (SafeRead) |
| `/asset set <path> <field> <value>` |  | Write a serialized field on a ScriptableObject or asset importer. Supported types: `bool`, `int`, `float`, `string`, `Vector2/3/4`, `Color`, `Enum`. Saves via `AssetDatabase.SaveAssets()` (`.asset`) or `ImportAsset(...ForceUpdate)` (importers). (SafeWrite) |
| `/console <dump\|tail\|clear>` |  | Unity console log commands. |
| `/console dump [--type <type>] [--limit <n>]` |  | Dump Unity log entries as structured JSON. Filter by `type` (`error`, `warning`, `log`). Default limit 100. (SafeRead) |
| `/console tail [--follow]` |  | Stream recent console log output. Primarily for TUI usage. (SafeRead) |
| `/console clear` |  | Clear the Unity console log. (SafeWrite) |
| `/build scenes set <json-array> [--dry-run]` |  | Replace the build scene list with a JSON array of `.unity` paths under `Assets`, in order and all enabled, e.g. `/build scenes set ["Assets/Main.unity","Assets/My Scenes/Level 1.unity"]`. Fails without changes if the JSON is invalid or a scene is missing. (SafeWrite) |
| `/init [path]` |  | Write the unifocl config, install the unifocl Editor package and add `com.unity.pipeline`. |
| `/keybinds` | `/shortcuts` | Show modal keybinds and shortcuts. |
| `/version` |  | Show CLI and protocol version. |
| `/protocol` |  | Show supported JSON schema capabilities. |
| `/dump <hierarchy\|project\|inspector> [--format json\|yaml] [--compact] [--depth n] [--limit n]` |  | Dump deterministic mode state for agentic workflows. |
| `/time scale <float>` |  | Set `Time.timeScale` to speed up or slow down execution (e.g., `0.1` for slow motion, `2.0` for fast-forward). (SafeWrite) |
| `/eval '<code>' [--declarations '<decl>'] [--timeout <ms>] [--dry-run]` | `/ev` | Evaluate a C# statement body in the Unity Editor context — snippet is taken verbatim (quotes/spaces safe); a bare expression is auto-returned (PrivilegedExec). |
| `/validate <sub>` | `/val` | Run project validation checks (`scene-list`, `missing-scripts`, `packages`, `build-settings`, `asmdef`, `asset-refs`, `addressables`, `scripts`, `all`). |
| `/test <sub>` |  | Run Unity tests (`list`, `run editmode`, `run playmode`, `flaky-report`), in the attached Editor or through `unity test`. |
| `/diag <sub>` |  | Run project diagnostics (`script-defines`, `compile-errors`, `assembly-graph`, `scene-deps`, `prefab-deps`, `asset-size`, `import-hotspots`, `all`). All ops are read-only and require the daemon. See [`project-diagnostics.md`](project-diagnostics.md). |
| `/playmode <start\|stop\|pause\|resume\|step>` |  | Control Unity Editor Play Mode. |
| `/playmode start` |  | Enter Play Mode. Reports success once the Editor is in Play Mode; a refused start (compile errors, a script that cancels it) or a transition that does not finish within 120s fails with the reason. (PrivilegedExec) |
| `/playmode stop` |  | Exit Play Mode and restore edit-time state. Reports success once the Editor is back in Edit Mode. (PrivilegedExec) |
| `/playmode pause` |  | Pause the active Play Mode session. (SafeWrite) |
| `/playmode resume` |  | Resume a paused Play Mode session. (SafeWrite) |
| `/playmode step` |  | Advance the game by exactly one frame. Only valid while paused. (SafeWrite) |
| `/clear` |  | Clear and redraw the boot screen and log. |
| `/help [topic]` | `/?` | Show help by topic (`root`, `project`, `inspector`, `build`, `upm`, `daemon`). |

**Behavior Notes & Protocol Hardening:**

- `/daemon` without a subcommand returns usage plus process summary.
- Unsupported slash-command routes return explicit `unsupported route` messaging.
- **Host-mode hierarchy fallback** is available when no GUI bridge is attached:
    - `HIERARCHY_GET` returns an `Assets` root snapshot.
    - `HIERARCHY_FIND` fuzzy-searches node names/paths.
    - `HIERARCHY_CMD` supports `mk`, `rm`, `rename`, `mv`, `toggle` with guardrails.
    - *Host-mode fallback safety constraints:* All mutations are constrained within `Assets`; move/rename path-escape is rejected; moving a directory into itself/descendants is rejected; `mk` validates names and supports typed placeholders (`Empty`, `EmptyChild`, `EmptyParent`, `Text/TMP`, `Sprite`, default prefab).
- Durable project mutations are supported (`submit -> status -> result`) so mutation outcomes remain queryable even if Unity refresh/compile/domain reload interrupts an in-flight response.
- All Editor requests, durable mutations included, go through the official Unity CLI. The Editor has no HTTP endpoints of its own.
- A command sent while Unity reloads scripts waits for the Editor to come back, for up to two minutes. Without a running Editor it fails right away. If the connection breaks while a change is being applied, the command is not sent again, and the error says that it may have taken effect.
- Built-in MCP server mode is available for automation tooling: start with `unifocl --mcp-server` (stdio transport, .NET MCP SDK).
- MCP command lookup tools are exposed by the built-in server so agents can discover usage without reading full docs:
    - `ListCommands(scope, query, limit)`
    - `LookupCommand(command, scope)`
- **Custom tool category tools** allow agents to discover and load user-defined `[UnifoclCommand]` methods on demand:
    - `get_categories()` — list available tool categories from the project manifest
    - `load_category(name)` — register a category's tools as live MCP tools (`tools/list_changed` is fired)
    - `unload_category(name)` — remove a category's tools from the active list
    - Full guide: [`custom-commands.md`](custom-commands.md)
- MCP server architecture + agent JSON configuration guide:
    - [`mcp-server-architecture.md`](mcp-server-architecture.md)
    - Quick multi-client setup helper: `scripts/setup-mcp-agents.sh`

## 2. Daemon Management

In v4 the "daemon" is the Unity Editor a session is attached to. unifocl finds, starts and stops it through the official Unity CLI. The port shown for it is an id derived from the project path; nothing listens on it.

| **Subcommand** | **Description** |
| --- | --- |
| `start` | Attach to the project's Editor, or start one in batchmode. Accepts `--project <path>` and `--allow-unsafe` (ignore compile errors). |
| `stop` | Detach, and shut the Editor down if it runs in batchmode. A GUI Editor stays open. |
| `restart` | Stop, then start again. |
| `ps` | List known batchmode Editors with their port ids, uptimes and projects. |
| `attach <port>` | Attach the CLI to a listed Editor by its port id. |
| `detach` | Detach the CLI and leave the Editor running. |

**Concurrent Autonomous Agents Notes:** For concurrent autonomous agents, provision isolated git worktrees. Each worktree's project gets its own Editor. See [`agentic-workflow.md`](agentic-workflow.md) for full details.

## 3. Context & Mode Switching

Switch the active operational context for your session or agent execution.

| **Command** | **Alias** | **Description** |
| --- | --- | --- |
| `/project` | `/p` | Switch to Project mode (asset structure navigation). |
| `/hierarchy` | `/h` | Switch to Hierarchy mode (scene structure TUI/tree). |
| `/inspect <idx/path>` | `/i` | Switch to Inspector mode and focus a target. |

## 4. Contextual Operations (Non-Slash Commands)

Interact directly with the active environment. Mutating operations run in the attached Editor, GUI ("Bridge mode") or batchmode ("Host mode").

| **Command** | **Alias** | **Description** |
| --- | --- | --- |
| `list` | `ls` | List entries in the current active context. |
| `enter <idx>` | `cd` | Enter the selected node, folder, or component by index. |
| `up` | `..` | Navigate up one level to the parent. |
| `make <type> <name>` | `mk` | Create an item (e.g., `mk script Player`, `mk gameobject`). |
| `load <idx/name>` |  | Load/open a scene, prefab, or script. |
| `remove <idx>` | `rm` | Remove the selected item. |
| `rename <idx> <new>` | `rn` | Rename the selected item. |
| `set <field> <val>` | `s` | Set a field or property value. |
| `toggle <target>` | `t` | Toggle boolean/active/enabled flags. |
| `move <...>` | `mv` | Move, reparent, or reorder an item. |
| `f [--type <type>\|t:<type>] <query>` | `ff` | Run fuzzy find in the active mode. |
| `go find <query>` |  | Hierarchy-mode fuzzy find alias for `f`. |
| `go duplicate <idx> [name]` |  | Duplicate a hierarchy GameObject. |
| `asset find <query>` |  | Project-mode fuzzy find alias for `f`. |
| `asset duplicate <idx\|name> [new-path]` |  | Duplicate an asset in project mode. |
| `asset get <path> [<field>]` |  | Read serialized fields from a ScriptableObject or asset importer. (SafeRead) |
| `asset set <path> <field> <value>` |  | Write a serialized field on a ScriptableObject or asset importer. (SafeWrite) |
| `inspect [idx\|path]` |  | Enter inspector root target from inspector context. |
| `edit <field> <value...>` | `e` | Edit serialized field value for the selected component (inspector). |
| `component add <type>` | `comp add <type>` | Add a component to the inspected object. |
| `component find <query>` |  | Find components on the inspected object. |
| `component duplicate <index\|name>` |  | Duplicate a component on the inspected object. |
| `component remove <index\|name>` | `comp remove <index\|name>` | Remove a component from the inspected object. |
| `scroll [body\|stream] <up\|down> [count]` |  | Scroll inspector body or command stream. |
| `upm list [--outdated] [--builtin] [--git]` | `upm ls` | List installed Unity packages in project mode. |
| `upm install <target>` | `upm add`, `upm i` | Install package by ID, Git URL, or `file:` target in project mode. |
| `upm remove <id>` | `upm rm`, `upm uninstall` | Remove package by package ID in project mode. |
| `upm update <id> [version]` | `upm u` | Update package to latest or specified version in project mode. |
| `build run [target] [--dev] [--debug] [--clean] [--path <output-path>]` | `b` | Run Unity build in project mode. |
| `build exec <Method>` | `bx` | Execute static build method in project mode. |
| `build scenes` |  | Open scene build-settings TUI in project mode. |
| `build addressables [--clean] [--update]` | `ba` | Build Addressables content in project mode. |
| `build cancel` |  | Request cancellation for active build in project mode. |
| `build targets` |  | List Unity build support targets in project mode. |
| `build logs` |  | Open restartable build log tail in project mode. |
| `build snapshot-packages` |  | Snapshot package manifest to `.unifocl-runtime/snapshots/` in project mode. |
| `build preflight` |  | Run pre-build validation suite in project mode. |
| `build artifact-metadata` |  | Show last build artifact files and sizes in project mode. |
| `build failure-classify` |  | Classify last build errors by category in project mode. |
| `build report` |  | Consolidated build report in project mode. |
| `addressable init` |  | Create Addressables settings and default groups if missing. |
| `addressable profile list` |  | List all profiles and evaluated variables. |
| `addressable profile set <name>` |  | Set active Addressables profile. |
| `addressable group list` |  | List groups with packing/compression details. |
| `addressable group create <name> [--default]` |  | Create a group and optionally set it as default for new entries. |
| `addressable group remove <name>` |  | Remove a group and unmark contained entries safely. |
| `addressable entry add <asset-path> <group-name>` |  | Mark an asset as Addressable and place it in a group. |
| `addressable entry remove <asset-path>` |  | Remove Addressable flag from an asset entry. |
| `addressable entry rename <asset-path> <new-address>` |  | Change an entry's address key. |
| `addressable entry label <asset-path> <label> [--remove]` |  | Add/remove a label on a specific Addressable entry. |
| `addressable bulk add --folder <path> --group <name> [--type <T>]` |  | Add all matching assets in a folder to a group in one operation. |
| `addressable bulk label --folder <path> --label <name> [--type <T>] [--remove]` |  | Add/remove labels for matching folder assets in one operation. |
| `addressable analyze [--duplicate]` |  | Output structured Addressables analysis or duplicate dependency report. |
| `test list` |  | List all available edit-mode tests (name + assembly). Uses the attached editor when open, otherwise opens a batchmode Editor for the listing and closes it again. |
| `test run editmode [--timeout <s>]` |  | Run all EditMode tests; uses the attached editor when open, otherwise `unity test`. Returns structured JSON results. Default timeout 600s. |
| `test run playmode [--timeout <s>]` |  | Run all PlayMode tests with `unity test`. May trigger player build. Default timeout 1800s. |
| `diag script-defines` |  | Show scripting define symbols per build target group in project mode. |
| `diag compile-errors` |  | Show compiler messages from last compilation pass in project mode. |
| `diag assembly-graph` |  | Show asmdef-level assembly dependency graph in project mode. |
| `diag scene-deps` |  | Show transitive asset dependencies per enabled build scene in project mode. |
| `diag prefab-deps` |  | Show transitive asset dependencies per prefab (capped at 100) in project mode. |
| `prefab create <idx\|name> <asset-path>` |  | Convert scene GameObject to new Prefab Asset on disk in project mode. |
| `prefab apply <idx>` |  | Push instance overrides back to source Prefab Asset in project mode. |
| `prefab revert <idx>` |  | Discard local overrides, revert to source Prefab Asset in project mode. |
| `prefab unpack <idx> [--completely]` |  | Break prefab connection in project mode. |
| `prefab variant <source-path> <new-path>` |  | Create Prefab Variant from base prefab in project mode. |
| `animator param add <asset-path> <name> <type>` |  | Add a parameter to an AnimatorController. `<type>`: `float`, `int`, `bool`, or `trigger`. |
| `animator param remove <asset-path> <name>` |  | Remove a parameter from an AnimatorController by name. |
| `animator state add <asset-path> <name> [--layer <n>]` |  | Add a new state to the target layer's root state machine (layer 0 by default). |
| `animator transition add <asset-path> <from-state> <to-state> [--layer <n>]` |  | Create a transition between two states. Use `AnyState` as `<from-state>` for Any State transitions. |
| `clip config <asset-path> [--loop-time <bool>] [--loop-pose <bool>]` |  | Modify loop settings of an AnimationClip. At least one of `loopTime` / `loopPose` required. |
| `clip event add <asset-path> <time> <function-name> [--string <val>\|--float <val>\|--int <val>]` |  | Insert an `AnimationEvent` at the specified time (seconds). |
| `clip event clear <asset-path>` |  | Remove all animation events from a clip. |
| `clip curve clear <asset-path>` |  | Remove all property curves and keyframes from a clip. |
| `tag list` | `tag ls` | List all tags (built-in and custom). |
| `tag add <name>` | `tag a` | Add a new custom tag. |
| `tag remove <name>` | `tag rm` | Remove a custom tag. Fails for built-in tags. |
| `layer list` | `layer ls` | List all layers with index and name. |
| `layer add <name> [--index <idx>]` | `layer a` | Add a layer at first empty user slot (8–31) or specified index. |
| `layer rename <old-name\|index> <new-name>` | `layer rn` | Rename a user layer. Fails for built-in layers 0–7. |
| `layer remove <name\|index>` | `layer rm` | Clear a user layer slot. Fails for built-in layers 0–7. |
| `scene load <path>` |  | Load a scene by path, replacing the current scene. |
| `scene add <path>` |  | Additively load a scene by path. |
| `scene unload <path>` |  | Unload an additively-loaded scene. |
| `scene remove <path>` |  | Remove a scene from the loaded set. |
| `hierarchy snapshot` |  | Dump the current scene hierarchy as structured data (same as `/dump hierarchy`). |
| `asset rename <path> <new-name>` |  | Rename an asset at the given path. (DestructiveWrite) |
| `asset remove <path>` |  | Delete an asset at the given path. (DestructiveWrite) |
| `asset create <type> <path>` |  | Create a new asset of the given type at path. |
| `asset create-script <name> <path> [--dry-run]` |  | Create `<name>.cs` from the project script template. `<path>` is a folder under `Assets` or the full target path ending in `<name>.cs`; missing folders are created. Quote paths with spaces. Fails if `<name>` is not a valid C# class name or the file exists. (SafeWrite) |
| `asset describe <path> [--engine blip\|clip]` |  | Describe asset visually using a local BLIP/CLIP model. (SafeRead) |
| `time scale <float>` |  | Set `Time.timeScale` (e.g., `0.1` for slow motion). (SafeWrite) |
| `compile request` |  | Trigger a Unity script recompilation (Bridge mode only). |
| `compile status` |  | Check the result of the last compilation pass (Bridge mode only). |
| `console dump [--type <type>] [--limit <n>]` |  | Dump Unity log entries as structured JSON (type: error\|warning\|log). (SafeRead) |
| `console tail [--follow]` |  | Stream recent console output. (SafeRead) |
| `console clear` |  | Clear the Unity console log. |
| `playmode start` |  | Enter Play Mode, and wait until the Editor is in it. (PrivilegedExec) |
| `playmode stop` |  | Exit Play Mode, and wait until the Editor is back in Edit Mode. (PrivilegedExec) |
| `playmode pause` |  | Pause Play Mode. (SafeWrite) |
| `playmode resume` |  | Resume paused Play Mode. (SafeWrite) |
| `playmode step` |  | Advance one frame while paused. (SafeWrite) |

## 5. Profiling (Lazy-Loaded Category)

The `profiling` category provides capture, analysis, and live telemetry tools backed by Unity's Profiler, MemoryProfiler, ProfilerRecorder, and FrameTimingManager APIs. It is **lazy-loaded** — call `load_category('profiling')` to register the tools as live MCP tools.

**CLI commands:**

```
/profiler inspect
/profiler start [--deep] [--editor] [--keep-frames]
/profiler stop
/profiler save <path>
/profiler load <path> [--keep-existing]
/profiler snapshot <path>
/profiler frames --from <a> --to <b>
/profiler counters --from <a> --to <b> [--names <list>]
/profiler threads --frame <n>
/profiler markers --frame <n>
/profiler markers --from <a> --to <b>
/profiler sample --frame <n> --thread <idx>
/profiler gc-alloc --from <a> --to <b>
/profiler compare <baseline> <candidate>
/profiler budget-check <expressions...>
/profiler export-summary <path>
/profiler live start [--counters <list>] [--duration <seconds>]
/profiler live stop
/profiler recorders
/profiler frame-timing
/profiler binary-log start <path>
/profiler binary-log stop
/profiler annotate session <json>
/profiler annotate frame <json>
```

**Agent / MCP operations (after `load_category('profiling')`):**

| Operation | Risk | Description |
| --- | --- | --- |
| `profiling.capabilities` | SafeRead | Feature probe for current editor/runtime context |
| `profiling.inspect` | SafeRead | Profiler state, frame range, memory stats |
| `profiling.start_recording` | PrivilegedExec | Start profiler recording (deep, editor, keepFrames) |
| `profiling.stop_recording` | PrivilegedExec | Stop recording, return frame range summary |
| `profiling.save_profile` | SafeWrite | Save editor profiler session as `.data` capture |
| `profiling.load_profile` | SafeWrite | Load `.data` capture into editor session |
| `profiling.take_snapshot` | SafeWrite | Take memory snapshot (`.snap`) |
| `profiling.frames` | SafeRead | Frame range stats: CPU/GPU/FPS avg/p50/p95/max |
| `profiling.counters` | SafeRead | Counter series extraction for a frame range |
| `profiling.threads` | SafeRead | Thread enumeration for a given frame |
| `profiling.markers` | SafeRead | Top markers by total/self time |
| `profiling.sample` | SafeRead | Raw per-sample timing, metadata, callstacks |
| `profiling.gc_alloc` | SafeRead | GC allocation tracking by marker and frame |
| `profiling.compare` | SafeRead | Baseline vs candidate frame range deltas |
| `profiling.budget_check` | SafeRead | CI-friendly pass/fail budget rules |
| `profiling.export_summary` | SafeRead | Write stats JSON summary to disk |
| `profiling.live_start` | PrivilegedExec | Start ProfilerRecorder counter collection |
| `profiling.live_stop` | PrivilegedExec | Stop live collection, return stats + samples |
| `profiling.recorders_list` | SafeRead | Enumerate available ProfilerRecorder counters |
| `profiling.frame_timing` | SafeRead | FrameTimingManager CPU/GPU timing |
| `profiling.binary_log_start` | PrivilegedExec | Start raw binary log (`.raw`) streaming |
| `profiling.binary_log_stop` | PrivilegedExec | Stop binary logging, return file path and size |
| `profiling.annotate_session` | SafeWrite | Emit session-level metadata into profiler stream |
| `profiling.annotate_frame` | SafeWrite | Emit frame-level metadata into profiler stream |
| `profiling.gpu_capture_begin` | PrivilegedExec | Begin external GPU capture (RenderDoc/PIX) |
| `profiling.gpu_capture_end` | PrivilegedExec | End external GPU capture |

**Important:** Editor capture save/load (`.data` via `ProfilerDriver`) and runtime binary logging (`.raw` via `Profiler.logFile`) are separate flows — do not confuse them.

## 6. Recorder (Lazy-Loaded Category)

The `recorder` category provides capture control for the Unity Recorder package (`com.unity.recorder`). It is **lazy-loaded** — call `load_category('recorder')` to register the tools as live MCP tools.

**CLI commands:**

```
/recorder start [--profile <name>]
/recorder stop
/recorder status
/recorder config <profile-name> [--output <path>] [--fps <n>] [--cap-frame-rate] [--width <n>] [--height <n>]
/recorder switch <profile-name>
/recorder snapshot [--output <path>] [--super-size <n>]
/recorder sceneview [--output <path>] [--width <n>] [--height <n>] [--frame <path|selection>]
```

**Agent / MCP operations (after `load_category('recorder')`):**

| Operation | Risk | Description |
| --- | --- | --- |
| `recorder.start` | PrivilegedExec | Start a capture session. Pass `{"profile":"<name>"}` to select a profile; defaults to the currently active one. Returns error if no profiles are configured. |
| `recorder.stop` | PrivilegedExec | Stop the active recording and flush output to disk |
| `recorder.status` | SafeRead | Return current state (recording/idle), active profile name, and list of all configured profiles |
| `recorder.config` | SafeWrite | Configure a recorder profile. Pass `{"profile":"<name>", "outputFile":"path", "captureFrameRate":30, "capFrameRate":true, "imageWidth":1920, "imageHeight":1080}`. Only provided fields are updated. |
| `recorder.switch` | SafeWrite | Switch the active profile by name — enables the named profile and disables all others. Pass `{"profile":"<name>"}`. |
| `recorder.snapshot` | PrivilegedExec | Capture a Game View frame via `ScreenCapture` (Play mode only). Pass `{"outputPath":"path", "superSize":2}`. |
| `recorder.sceneview` | SafeWrite | Capture the Scene View camera to a PNG in Edit or Play mode. Pass `{"outputPath":"path", "width":1280, "height":720, "frame":"/Root/Child"}` (all optional). `frame` accepts a hierarchy path or `selection` and fits that object using a hidden clone of the Scene View camera (same viewing angle; geometry in front of the target's bounds is clipped away), so the user's view is never moved. Output defaults to `Captures/sceneview_<timestamp>.png`; size defaults to the current Scene View. Renders scene content only — no gizmos, grid, or overlays. |

**Important:** `recorder.start/stop/status/config/switch` require the `com.unity.recorder` package to be installed in the Unity project; if it is not present, they return an error message. `recorder.snapshot` and `recorder.sceneview` work without it.

## 7. Timeline (Lazy-Loaded Category)

The `timeline` category provides semantic Timeline authoring for `TimelineAsset` files and `PlayableDirector` scene bindings. It is **lazy-loaded** — call `load_category('timeline')` (or `use_category('timeline')`) to register the tools as live MCP tools. Requires the `com.unity.timeline` package.

**CLI commands:**

```
/timeline track add --asset <path> --type <animation|audio|activation|control|group> [--name <name>]
/timeline clip add --asset <path> --track <name> --name <clip> [--placement <directive>] [--ref <clip>] [--at <time>] [--duration <s>]
/timeline clip ease --asset <path> --track <name> --clip <name> [--mix-in <easing>] [--mix-out <easing>]
/timeline clip preset --asset <path> --track <name> --clip <name> --preset <name>
/timeline bind --director <path> --track <name> --target <path>
```

**Agent / MCP operations (after `use_category('timeline')`):**

| Operation | Risk | Description |
| --- | --- | --- |
| `timeline.track.add` | SafeWrite | Add a track to a `.playable` asset. Pass `{"assetPath":"...","type":"animation","name":"My Track"}`. Types: `animation\|audio\|activation\|control\|group`. |
| `timeline.clip.add` | SafeWrite | Add a clip with semantic placement. Pass `{"assetPath":"...","trackName":"...","clipName":"...","duration":1.0,"placement":{"directive":"end"}}`. Directives: `start\|end\|after\|with\|at`. For `after`/`with` add `"ref":"OtherClip"`; for `at` add `"time":1.5`. |
| `timeline.clip.ease` | SafeWrite | Apply CSS-style easing to mix-in/mix-out blend curves. Pass `{"assetPath":"...","trackName":"...","clipName":"...","mixIn":"ease-out","mixOut":"ease-in"}`. Values: `linear\|ease-in\|ease-out\|ease-in-out\|step`. |
| `timeline.clip.preset` | SafeWrite | Generate and assign a procedural `AnimationClip` preset. Pass `{"assetPath":"...","trackName":"...","clipName":"...","preset":"scale-in"}`. Presets: `scale-in\|scale-out\|fade-in\|fade-out\|bounce-in`. Clips cached at `Assets/.unifocl/Presets/`. |
| `timeline.bind` | SafeWrite | Bind a track to a scene object via `PlayableDirector.SetGenericBinding`. Pass `{"directorPath":"Director","trackName":"My Track","targetScenePath":"Player"}`. AnimationTracks auto-resolve to the `Animator` component when present. |

**Placement directives for `timeline.clip.add`:**

| Directive | Meaning |
| --- | --- |
| `start` | Position clip at time 0 on the track |
| `end` | Append after the last existing clip (default) |
| `after` | Start immediately after the clip named in `"ref"` |
| `with` | Start at the same time as the clip named in `"ref"` |
| `at` | Use the absolute time (seconds) given in `"time"` |

**Important:** Requires `com.unity.timeline` to be installed. Operations return a descriptive error if the package is absent.

## 8. Asset Describe (Local Vision)

The `asset.describe` command lets agents "see" Unity assets without burning tokens on multimodal vision. It exports a thumbnail from the Unity Editor and runs a local BLIP or CLIP model to produce a compact text description.

**Architecture:** Two-phase composite command —
1. The Unity Editor exports a preview PNG via `AssetPreview` API
2. CLI runs a Python captioning script locally via `uv run --script`
3. Thumbnail is deleted after captioning; only the text description is returned

**CLI usage:**

```
/asset describe Assets/Sprites/hero.png
/asset describe Assets/Sprites/hero.png --engine clip
```

**Agentic exec usage:**

```json
{
  "operation": "asset.describe",
  "requestId": "req-042",
  "args": {
    "assetPath": "Assets/Sprites/hero.png",
    "engine": "blip"
  }
}
```

**Parameters:**

| Arg | Required | Default | Description |
| --- | --- | --- | --- |
| `assetPath` | Yes | — | Unity asset path (e.g., `Assets/Textures/Tile.png`) |
| `engine` | No | `blip` | Captioning engine: `blip` (open-ended captions) or `clip` (zero-shot classification against game-asset labels) |

**Response (agentic):**

```json
{
  "status": "Completed",
  "result": {
    "assetPath": "Assets/Sprites/hero.png",
    "assetType": "Texture2D",
    "fileSizeBytes": 24576,
    "description": "a cartoon character with a blue hat",
    "engine": "blip",
    "model": "Salesforce/blip-image-captioning-base@82a37760"
  }
}
```

**Prerequisites:**

- `python3` (>= 3.10) and `uv` — run `unifocl init` to install if missing
- Script dependencies are hash-locked via requirements (`uv run --with-requirements`): `transformers==5.5.0`, `torch==2.11.0`, `Pillow==12.2.0`
- First invocation downloads the model (~990 MB for BLIP, ~600 MB for CLIP); subsequent runs use the HuggingFace cache at `~/.cache/huggingface/`
- Non-image assets (meshes, materials, prefabs) work if Unity can generate an `AssetPreview`; falls back to mini-thumbnail icon, then metadata-only

**Security hardening:**

- Model revisions are **pinned to exact commit SHAs** — a compromised HuggingFace account cannot silently swap model weights
- Thumbnail paths are GUID-based (generated server-side), not influenced by agent input
- The `engine` argument is validated to `blip|clip` by the Python script's argparse
- Thumbnails are deleted immediately after captioning completes

**Dry-run:** Returns a pre-flight check (asset existence, `uv`/`python3` availability, model cache status, estimated download size) without exporting a thumbnail or running inference.

## 9. Safe Mutation: Dry-Run Previews

Both human operators and AI agents can validate mutations safely before execution. `--dry-run` is supported for mutation commands in all interactive and agentic modes:

- `Hierarchy` mutations (`mk`, `toggle`, `rm`, `rename`, `mv`, `go duplicate`)
- `Inspector` mutations (`set`, `toggle`, `component add/duplicate/remove`, `make`, `remove`, `rename`, `move`)
- `Project` filesystem mutations (`mk-script`, `rename-asset`, `duplicate-asset`, `remove-asset`, `prefab-create`, `prefab-apply`, `prefab-revert`, `prefab-unpack`, `prefab-variant`)
- `Addressables` mutations (`addressable init`, `profile set`, `group create/remove`, `entry add/remove/rename/label`, `bulk add`, `bulk label`)
- **Custom `[UnifoclCommand]` tools** — pass `dryRun: true` in the tool arguments; unifocl wraps the call in a Unity Undo group and reverts all in-memory and AssetDatabase changes automatically (see [`custom-commands.md`](custom-commands.md))
- **`/eval` dynamic C# execution** — pass `--dry-run` to execute code inside the Undo sandbox; all Unity-tracked changes are reverted after execution completes

**Behavior:**

- **Hierarchy / Inspector (memory layer):** unifocl captures pre/post state snapshots, executes inside an Undo group, immediately reverts, and returns a structured diff preview.
- **Project (filesystem layer):** unifocl returns proposed path/meta changes without performing file I/O.
- **TUI/Agentic rendering:** When `dry-run` is appended, unified diff lines are shown in the transcript output for humans, or nested in the `diff` payload for agents.

**Examples:**

```
# hierarchy mode
mk Cube --dry-run
rename 12 NewName --dry-run

# inspector mode
set speed 5 --dry-run
component add Rigidbody --dry-run

# project mode
rename 3 PlayerController --dry-run
rm 7 --dry-run
```

### Previewing any Unity Pipeline command: `/preview`

`--dry-run` covers unifocl's own commands. `/preview` covers every other command the Editor offers through the Unity CLI: Unity's built-in Pipeline commands (`gameobject`, `asset`, `scene`, `script`, `component`, `prefab`, …) and Pipeline commands from third-party packages. Most of these have no dry-run of their own.

```
/preview <group> <command> [argsJson]

/preview gameobject create {"name":"Probe","primitive":"cube"}
/preview asset create_folder {"path":"Gameplay/Enemies"}
/preview script create {"name":"PlayerController"}
```

The command runs for real inside a **sandbox session** in the Editor. Ending the session undoes it, and unifocl reports what it did:

- **What changed:** scene objects added, removed or modified (by component), plus files created.
- **Writes refused:** while the session is open, AssetDatabase saves, moves and deletes are refused, so a command that saves a scene or deletes an asset reports it instead of doing it.
- **What was undone:** Unity's Undo comes first. Next, a scene that was saved before the session but still differs is reloaded from disk; this catches changes made without Undo. Then files the command created are deleted, and `ProjectSettings/` and the package manifests are restored from a backup.
- **What is still in place:** any change these layers could not take back, for example a file edited on disk outside those folders, is listed as not reverted. The preview then ends with a warning.

A command that asks for `confirm` before changing anything gets `confirm: true`, so the preview shows the real change; pass `confirm` or `dry-run` yourself to override that. The exit code follows the previewed command, so a command that would fail fails its preview.

Some groups are refused because their work outlives the session or leaves the project: `build`, `build.target`, `package`, `editor`, `editor.playmode`, `test`, `job`, `lighting`, `navmesh`, `occlusion`, `multiplayer.role`, and the write commands of `settings.*`, which the Editor saves on quit.

The session lives in `Library/unifocl/sandbox/`, so it survives a domain reload (for example, after a command adds a script). If it is never ended, it ends by itself after five minutes and logs a warning. Agents can drive it in steps, which lets them preview a sequence of commands as one unit:

```
unity command unifocl.sandbox begin --command "gameobject create"
unity command gameobject create --name Root
unity command gameobject create --name Probe --parent /Root
unity command unifocl.sandbox end          # undo both, and report
```

Over ExecV2, the operation is `preview.run`, with `args: {"command": "gameobject create", "args": {...}, "ttl": 300}`.

## 10. Dynamic C# Eval

The `/eval` command compiles and executes arbitrary C# code directly in the Unity Editor context. It provides a fast, interactive way for both developers and agents to run queries, introspect scene state, and execute one-off editor utilities — all without creating script files.

```
/eval '<code>' [--declarations '<decl>'] [--timeout <ms>] [--dry-run] [--json]
```

**Snippet semantics:**

- The snippet is extracted **verbatim** from the command — interior string literals, double quotes and spaces are preserved as typed. Flags must come before or after the snippet, not inside it.
- One symmetric pair of outer quotes (single or double) wrapping the whole snippet is stripped, so `/eval 'return 1+1;'` and `/eval return 1+1;` are equivalent.
- The snippet compiles as a **statement body**: multiple statements, variable declarations and `return` all work. Use `return` to produce a value.
- A bare expression with no top-level `;` (e.g. `/eval 1+1` or `/eval Directory.Exists("/tmp")`) is automatically wrapped in `return (...);`.
- A `--declarations` value containing spaces must be wrapped in double quotes; for complex declarations prefer the `eval.run` ExecV2 operation, which takes the code as a JSON argument with no quoting rules at all.

**Flags:**

| Flag | Description |
| --- | --- |
| `--declarations '<decl>'` | Additional C# declarations (classes, using directives) injected before the entry point. |
| `--timeout <ms>` | Maximum execution time in milliseconds (default: 10000). |
| `--dry-run` | Execute inside a Unity Undo sandbox; all Undo-tracked changes are reverted after execution. |
| `--json` | Request JSON-formatted output. |

**Examples:**

```sh
# Simple read query
unifocl eval 'return Application.productName;'

# Void side-effect
unifocl eval 'Debug.Log("hello from eval");'

# Async code with cancellation support
unifocl eval 'await Task.Delay(10, cancellationToken); return "done";'

# Timeout protection
unifocl eval 'while(true){}' --timeout 200

# Dry-run: execute and revert all Unity Undo-tracked changes
unifocl eval 'Undo.RecordObject(Camera.main, "t"); Camera.main.name = "CHANGED";' --dry-run

# Custom declarations
unifocl eval 'return new Msg().text;' --declarations 'public class Msg { public string text = "hi"; }'

# Return a UnityEngine.Object (serialized via EditorJsonUtility)
unifocl eval 'return Camera.main;'
```

**Compilation:**

Eval uses a dual-compiler strategy that selects the best backend for the current environment:

| Mode | Compiler | Detail |
| --- | --- | --- |
| Bridge (GUI editor) | Unity `AssemblyBuilder` | Async — yields to the editor update loop while `buildFinished` fires on the next tick. Same C# language version as the project. |
| Host (batchmode) | Unity-bundled Roslyn `csc` | Out-of-process via `Process.Start` using the `dotnet` and `csc.dll` shipped inside the Unity editor install. No dependency on the editor update loop. |

Both paths resolve assembly references from `AppDomain.CurrentDomain.GetAssemblies()`, so project scripts, packages, and plugins are available. Temporary eval DLLs are self-filtered to avoid stale references.

- The entry point is always `async Task<object>`, so `await` works naturally without special flags or detection heuristics.
- A `CancellationToken cancellationToken` parameter is available inside eval code, wired to the `--timeout` value.
- Default usings cover the most common scenarios: `System`, `System.IO`, `System.Linq`, `System.Collections.Generic`, `System.Text.RegularExpressions`, `System.Threading.Tasks`, `UnityEngine`, and `UnityEditor`.

**Execution model:**

Eval is dispatched through the same durable mutation protocol as all other project-mutating commands (submit -> poll -> result). This avoids blocking the main thread during compilation and allows the editor update loop to continue processing internal callbacks.

The `SynchronizationContext` is temporarily cleared before invoking user code, so `await` expressions inside eval do not deadlock by posting continuations back to the occupied main thread — they resume on the thread pool instead.

**Result serialization:**

unifocl uses a multi-tier serialization strategy to produce the most informative output for each return type:

| Return type | Serialization strategy |
| --- | --- |
| `null` / void | `"null"` |
| `string` | Raw string value |
| Primitives (`int`, `float`, `bool`, ...) | Literal value with full numeric precision (`float` G9, `double` G17) |
| `IDictionary` | JSON object with string keys |
| `IEnumerable` (arrays, lists, sets, ...) | JSON array |
| `UnityEngine.Object` | Full editor serialization via `EditorJsonUtility.ToJson` |
| `[Serializable]` types | Unity's fast `JsonUtility.ToJson` path |
| Structured objects | Depth-limited reflection walk over public fields and readable properties |
| Other | `obj.ToString()` |

The reflection serializer is depth-limited (max 8 levels) to safely handle cyclic or deeply nested object graphs without risking stack overflows.

**Safety and approval:**

- `eval.run` is classified as `PrivilegedExec` in the ExecV2 API. Like `build.run` and `build.exec`, it requires two-step approval before execution — agents cannot silently evaluate code without explicit confirmation.
- `--dry-run` wraps execution in the same Undo-group sandbox used by custom `[UnifoclCommand]` tools. All Unity Undo-tracked changes (component edits, hierarchy modifications, scene state) are captured in an Undo group and reverted immediately after execution. `System.IO` writes are **not** reverted — this is a documented and intentional limitation shared with all dry-run paths in unifocl.
- The `--timeout` flag provides a hard cancellation boundary. If eval code exceeds the timeout, the `CancellationToken` is triggered and execution is interrupted.

## 11. Human Interface: TUI & Keybindings

For developers using the interactive CLI, unifocl features a composer with Intellisense and keyboard-driven navigation.

- Type `/` to open the slash-command suggestion palette.
- Type any standard text to receive project-mode suggestions.
- **Fuzzy Finding:** Use the `f` or `ff` command to trigger fuzzy search (e.g., `f --type script PlayerController`).

**Global Keybinds**

- **`F7`**: Toggle focus for Hierarchy TUI, Project navigator, Recent projects list, and Inspector.
- **`Esc`**: Dismiss Intellisense, or clear input if already dismissed.
- **`Up` / `Down`**: Navigate fuzzy/Intellisense candidates.
- **`Enter`**: Insert selected suggestion or commit input.

**Context-Specific Focus Navigation**

Once focused (`F7`), the arrow keys and tab behave contextually:

| **Action** | **Hierarchy Focus** | **Project Focus** | **Inspector Focus** |
| --- | --- | --- | --- |
| **`Up` / `Down`** | Move highlighted GameObject | Move highlighted file/folder | Move highlighted component/field |
| **`Tab`** | Expand selected node | Reveal/open selected entry | Inspect selected component |
| **`Shift+Tab`** | Collapse selected node | Move to parent folder | Back to component list |
| **Exit Focus** | `Esc` or `F7` | `Esc` or `F7` | `Esc` or `F7` |

## 12. Project Validation

The `/validate` command family runs project health checks and produces structured diagnostics. Each validator returns a uniform `ValidateResult` envelope with severity-tagged findings (`Error`, `Warning`, `Info`), error codes, and fixability hints.

```
/validate <subcommand>
```

| Subcommand | Requires Daemon | Description |
| --- | --- | --- |
| `scene-list` | Yes | Checks that all `EditorBuildSettings.scenes` paths exist on disk. Flags disabled and empty entries. |
| `missing-scripts` | Yes | Scans loaded scenes and all prefab assets for null `MonoBehaviour` components (missing script references). |
| `packages` | No | Compares `manifest.json` vs `packages-lock.json` — detects missing lock entries, version mismatches, and missing files. |
| `build-settings` | Yes | Checks `PlayerSettings` sanity — bundle ID, product/company name, version format, active build target, enabled scenes, scripting backend. |
| `asmdef` | No | Parses all `.asmdef` files under `Assets/`, builds a dependency graph, and checks for duplicate assembly names, undefined references, and circular dependencies. |
| `asset-refs` | Yes | Scans `.unity`, `.prefab`, `.asset`, `.mat`, and `.controller` files for GUID references that do not resolve to any known asset in `AssetDatabase`. Caps output at 500 findings. |
| `addressables` | Yes | Checks whether the Addressables package is installed, then validates the settings asset, groups directory, and basic settings structure. |
| `scripts` | No | Offline Roslyn compile check for all project C# scripts. Generates a temporary `.csproj` referencing Unity managed DLLs and runs `dotnet build` locally — no running editor required. Returns CS#### error codes with file/line locations. |
| `all` | Mixed | Runs all validators sequentially. |

Every diagnostic carries: `severity` (Error/Warning/Info), `errorCode` (e.g. `VSC003`, `VASD004`, `VAR001`), `message`, optional `assetPath`/`objectPath`, and a `fixable` flag.

**Agentic usage:**

```sh
unifocl exec "/validate packages" --agentic --format json --project ./my-project --session-seed my-seed
unifocl exec "/validate asmdef" --agentic --format json --project ./my-project --session-seed my-seed
unifocl exec "/validate asset-refs" --agentic --format json --project ./my-project --session-seed my-seed
```

ExecV2 operations (all `SafeRead` — no approval required):
`validate.scene-list`, `validate.missing-scripts`, `validate.packages`, `validate.build-settings`, `validate.asmdef`, `validate.asset-refs`, `validate.addressables`, `validate.scripts`

Full reference: [`validate-build-workflow.md`](validate-build-workflow.md)

## 13. Build Workflow

The build workflow commands extend `/build` with pre-build validation, post-build introspection, and a unified report surface. Build reports are automatically captured after every build via a `IPostprocessBuildWithReport` hook and stored at `Library/unifocl-last-build-report.json`.

```
/build <snapshot-packages|preflight|artifact-metadata|failure-classify|report>
```

| Subcommand | Requires Daemon | Description |
| --- | --- | --- |
| `snapshot-packages` | No | Reads `Packages/manifest.json` and writes a timestamped snapshot to `.unifocl-runtime/snapshots/packages-{timestamp}.json`. |
| `preflight` | Yes | Orchestrates `validate scene-list` + `validate build-settings` + `validate packages` sequentially and reports aggregated pass/fail. |
| `artifact-metadata` | Yes | Returns the file list, roles, sizes, output path, build target, and duration from the last captured build report. |
| `failure-classify` | Yes | Reads the last build report and classifies each error message into one of five categories: `CompileError`, `LinkerError`, `MissingAsset`, `ScriptError`, `Timeout`. |
| `report` | Yes | Runs preflight, then reads artifact-metadata and failure-classify, and renders a consolidated summary. |

**Agentic usage:**

```sh
unifocl exec "/build preflight" --agentic --format json --project ./my-project --session-seed my-seed
unifocl exec "/build artifact-metadata" --agentic --format json --project ./my-project --session-seed my-seed
unifocl exec "/build report" --agentic --format json --project ./my-project --session-seed my-seed
```

ExecV2 operations (all `SafeRead` — no approval required):
`build.snapshot-packages`, `build.preflight`, `build.artifact-metadata`, `build.failure-classify`, `build.report`

Full reference: [`validate-build-workflow.md`](validate-build-workflow.md)

## 14. Test Orchestration

The `test` commands run Unity's built-in test runner, in the attached Editor or through the official Unity CLI — no running editor required. This makes them usable from CI or any headless environment.

```
/test list
/test run <editmode|playmode> [--timeout <seconds>]
/test flaky-report
```

| Subcommand | Platform flag | Default timeout | Description |
| --- | --- | --- | --- |
| `list` | EditMode | 5 min | Lists all available tests. Output: `[{ testName, assembly }]`. |
| `run editmode` | EditMode | 10 min | Runs all EditMode tests. |
| `run playmode` | PlayMode | 30 min | Runs all PlayMode tests. May trigger a player build. |
| `flaky-report` | — | — | Shows tests with mixed Pass/Fail outcomes across run history (requires prior test runs). |

**Output contract (`test run`):**

```json
{
  "total": 42,
  "passed": 40,
  "failed": 2,
  "skipped": 0,
  "durationMs": 8340,
  "artifactsPath": "<project>/Logs/unifocl-test",
  "failures": [
    { "testName": "MyTests.SomeTest", "message": "Expected 1 but was 2", "stackTrace": "...", "durationMs": 12 }
  ]
}
```

Results come from the NUnit v3 XML file Unity writes to `Logs/unifocl-test/`. If Unity crashes before writing results, the envelope still returns with all counters at zero and an empty failures array.

**Agentic usage:**

```sh
# List tests (opens and closes a batchmode Editor if none is open)
unifocl exec "test list" --agentic --format json --project ./my-project

# Run EditMode suite
unifocl exec "test run editmode" --agentic --format json --project ./my-project --session-seed my-seed

# Run PlayMode suite with extended timeout
unifocl exec "test run playmode --timeout 3600" --agentic --format json --project ./my-project
```

ExecV2 operations: `test.list` (`SafeRead`), `test.run` (`PrivilegedExec` — requires approval on first call), `test.flaky-report` (`SafeRead`).

**Execution paths:** with a project open, EditMode tests run **inside the attached editor** via `TestRunnerApi` — no second Unity, no lock conflict (requires `com.unity.test-framework`). With nothing attached, the official Unity CLI runs them (`unity test`). `test list` then opens a batchmode Editor through the Unity CLI and closes it afterwards, so it needs a project set up with `/init`.

**Unity project lock:** `unity test` starts its own Unity, and Unity refuses to open a project that is already open. This affects PlayMode always, and EditMode only when no daemon is attached. Quit the editor first (in host mode `/close` is enough; in bridge mode it is not — it leaves your GUI editor running), or target a separate clone or git worktree. unifocl detects a held lock up front and fails with a resolution hint instead of running.

Full reference: [`test-orchestration.md`](test-orchestration.md)

## 15. Project Diagnostics

The `diag` command family provides read-only structural introspection of the project — assembly topology, define symbols, and asset dependency trees. Unlike `/validate`, `diag` commands are data dumps rather than pass/fail checks.

```
/diag <script-defines|compile-errors|assembly-graph|scene-deps|prefab-deps|asset-size|import-hotspots|all>
```

| Subcommand | Description |
| --- | --- |
| `script-defines` | Scripting define symbols per build target group (`PlayerSettings.GetScriptingDefineSymbolsForGroup`). |
| `compile-errors` | Compiler messages from the last compilation pass, cross-checked against `EditorUtility.scriptCompilationFailed` and expected-vs-actual assembly output in `Library/ScriptAssemblies`. Reports a non-success status (`ok: false`) when the project does not compile. |
| `assembly-graph` | Asmdef-level assembly dependency graph (`assemblyReferences` per assembly). |
| `scene-deps` | Transitive `AssetDatabase.GetDependencies` per enabled build scene. |
| `prefab-deps` | Transitive `AssetDatabase.GetDependencies` per prefab under `Assets/` (capped at 100). |
| `asset-size` | Lists all project assets sorted by file size, with dependency counts. |
| `import-hotspots` | Shows the most frequently re-imported assets from recorded import history. |

All operations require the daemon. All are `SafeRead` — no approval gating.

**Agentic usage:**

```sh
unifocl exec "/diag assembly-graph" --agentic --format json --project ./my-project --session-seed my-seed
unifocl exec "/diag script-defines" --agentic --format json --project ./my-project --session-seed my-seed
unifocl exec "/diag scene-deps" --agentic --format json --project ./my-project --session-seed my-seed
```

ExecV2 operations (all `SafeRead` — no approval required):
`diag.script-defines`, `diag.compile-errors`, `diag.assembly-graph`, `diag.scene-deps`, `diag.prefab-deps`, `diag.asset-size`, `diag.import-hotspots`

Full reference: [`project-diagnostics.md`](project-diagnostics.md)

## Development & Contributing

### Local Compatcheck Bootstrap

When you need to run Unity editor compatibility checks locally (especially after bridge/editor code changes), use:

```
./scripts/setup-compatcheck-local.sh
```

What this command does:

- Detects a local Unity editor install.
- Creates/bootstraps a benchmark Unity project under `.local/compatcheck-benchmark`.
- Writes local path settings to `local.config.json`.
- Runs: `dotnet build src/unifocl.unity.compatcheck/unifocl.unity.compatcheck.csproj --disable-build-servers -v minimal`

Local artifacts are intentionally uncommitted (`local.config.json`, `.local/`).

## 16. Runtime Operations

Runtime operations allow you to control, query, and observe running Unity player instances (Editor PlayMode, standalone builds, device builds) through the same CLI/MCP interface used for editor operations.

### Target Management
| **Operation** | **Risk** | **Description** |
| --- | --- | --- |
| `runtime.target.list` | SafeRead | List available runtime targets (Editor PlayMode, devices, standalone builds) |
| `runtime.attach` | SafeWrite | Attach to a runtime target by address (e.g. `editor:playmode`, `android:pixel-7`) |
| `runtime.status` | SafeRead | Show connection status of the attached runtime target |
| `runtime.detach` | SafeWrite | Disconnect from the current runtime target |

**Target addressing** uses the format `<platform>:<name>`:
- `editor:playmode` — Unity Editor in Play Mode
- `android:pixel-7` — Android device by name
- `ios:*` — first available iOS device
- `windows:standalone` — local Windows standalone build

### Manifest Discovery
| **Operation** | **Risk** | **Description** |
| --- | --- | --- |
| `runtime.manifest` | SafeRead | Request the runtime command manifest from the attached player |

The manifest describes all `[UnifoclRuntimeCommand]` methods available on the player, grouped by category, with JSON Schema for args and result.

### Query + Command Execution
| **Operation** | **Risk** | **Description** |
| --- | --- | --- |
| `runtime.query` | SafeRead | Execute a read-only query on the attached target |
| `runtime.exec` | PrivilegedExec | Execute a mutating command on the attached target |

Both accept `{ "command": "...", "args": { ... } }`. `runtime.query` is for SafeRead operations; `runtime.exec` is for mutations requiring approval.

### Durable Jobs + Fan-out
| **Operation** | **Risk** | **Description** |
| --- | --- | --- |
| `runtime.job.submit` | PrivilegedExec | Submit a long-running job; returns `jobId` for polling |
| `runtime.job.status` | SafeRead | Poll job state (pending/running/completed/failed/cancelled) |
| `runtime.job.cancel` | SafeWrite | Cancel a running job |
| `runtime.job.list` | SafeRead | List all jobs and their states |

Jobs wrap `runtime.exec` with durable lifecycle tracking. Submit returns immediately with a `jobId`; poll `runtime.job.status` for completion.

### Streams + Watches
| **Operation** | **Risk** | **Description** |
| --- | --- | --- |
| `runtime.stream.subscribe` | SafeWrite | Subscribe to a named event channel |
| `runtime.stream.unsubscribe` | SafeWrite | Unsubscribe by subscription ID |
| `runtime.watch.add` | SafeWrite | Add a variable watch expression |
| `runtime.watch.remove` | SafeWrite | Remove a watch |
| `runtime.watch.list` | SafeRead | List active watches |
| `runtime.watch.poll` | SafeRead | Poll all watches for current values |

Watches evaluate expressions on the attached player and cache results editor-side. Streams provide push-based event channels.

### Scenario Files
| **Operation** | **Risk** | **Description** |
| --- | --- | --- |
| `runtime.scenario.run` | PrivilegedExec | Execute a YAML scenario file step-by-step |
| `runtime.scenario.list` | SafeRead | List `.unifocl/scenarios/*.yaml` files |
| `runtime.scenario.validate` | SafeRead | Validate a scenario file without executing |

Scenario files define scripted repro flows with assertions. See `docs/runtime-operations.md` for the format.

### CLI Commands

| **Command** | **Description** |
| --- | --- |
| `/runtime target list` | List available runtime targets |
| `/runtime attach <target>` | Attach to a target (e.g. `/runtime attach editor:playmode`) |
| `/runtime status` | Show runtime connection status |
| `/runtime detach` | Disconnect from runtime target |
| `/runtime manifest` | Request and display the runtime manifest |
| `/runtime query <cmd> [args]` | Execute a read-only query |
| `/runtime exec <cmd> [args]` | Execute a mutating command |
| `/runtime job submit <cmd> [args]` | Submit a long-running job |
| `/runtime job status <jobId>` | Check job status |
| `/runtime job cancel <jobId>` | Cancel a job |
| `/runtime job list` | List all jobs |
| `/runtime stream subscribe <ch>` | Subscribe to a stream |
| `/runtime stream unsubscribe <id>` | Unsubscribe from a stream |
| `/runtime watch add <expr>` | Add a variable watch |
| `/runtime watch remove <id>` | Remove a watch |
| `/runtime watch list` | List active watches |
| `/runtime watch poll` | Poll watch values |
| `/runtime scenario run <path>` | Run a YAML scenario |
| `/runtime scenario list` | List scenario files |
| `/runtime scenario validate <path>` | Validate a scenario |

### Architecture

The runtime system uses Unity's `EditorConnection` / `PlayerConnection` APIs for transport between the editor and player builds. Messages are JSON envelopes chunked into 16 KB segments with correlation-based request/response matching.

**Player-side extensibility** uses `[UnifoclRuntimeCommand]` attributes:

```csharp
using UniFocl.Runtime;

public static class GameplayCommands
{
    [UnifoclRuntimeCommand("economy.grant", "Grant currency to player",
        category: "liveops", kind: RuntimeCommandKind.Command,
        risk: RuntimeRiskLevel.PrivilegedExec)]
    public static object SpawnEnemy(string argsJson)
    {
        // project-specific logic
        return new { success = true };
    }
}
```

Custom runtime commands are discovered at player startup via reflection, packaged into categories, and exposed through the same lazy-loading manifest system used for editor tools.

## 17. ProBuilder (Optional Lazy-Loaded Category)

The `probuilder` category drives [ProBuilder](https://docs.unity3d.com/Packages/com.unity.probuilder@latest) for level blockout and simple geometry. It is **optional**: the tools compile into their own editor assembly (`UniFocl.EditorBridge.ProBuilder`) that Unity only builds when `com.unity.probuilder` 5.0 or newer is installed. Without the package the category is simply absent from `get_categories`, and nothing else in the bridge changes.

**Enable it:**

1. Install the package: `/upm install com.unity.probuilder` (skip if the project already has it).
2. Re-run `/init` (or `/open`, which re-syncs the bridge) so the ProBuilder tool files are installed, and let the editor finish recompiling.
3. Agents call `use_category('probuilder')` (call `reload_manifest` first if the category was just enabled mid-session). If the package is missing, `use_category` says so and explains how to fix it.

**Addressing:**

- `target` / `parent` are hierarchy paths such as `/Level/Floor`. A unique suffix (`Floor`, `Level/Floor`) also resolves; an ambiguous one is rejected with the matching paths listed. Paths resolve inside the open prefab when one is being edited.
- `faces` selects faces: `all`, face indices from `probuilder.mesh.info` (`0,3,5`), or world directions `up|down|left|right|forward|back` (aliases `top|bottom|front|backward`) matching faces whose normal is less than 45° from that direction (a face at exactly 45°, like a bevel chamfer, matches neither neighbour). A comma list is the union.
- Vectors are `x,y,z` strings (a JSON array or `{"x":..,"y":..,"z":..}` object also works).

**CLI commands:**

```
/probuilder shape create <shape> [--name <n>] [--parent <path>] [--position x,y,z] [--rotation x,y,z] [--size x,y,z] [--pivot center|bottom] [--material <path>] [--segments <n>] [--steps <n>] [--no-collider]
/probuilder mesh info <target> [--max-faces <n>] [--no-include-faces]
/probuilder mesh merge <target> <other>... [--name <n>]
/probuilder mesh probuilderize <target> [--no-quads] [--no-smoothing] [--smoothing-angle <deg>]
/probuilder mesh export <target> <Assets/.../Name.asset> [--overwrite]
/probuilder face extrude <target> --faces <selector> [--distance <m>] [--method face_normal|vertex_normal|individual]
/probuilder face move <target> --faces <selector> --offset x,y,z [--space world|local]
/probuilder face material <target> <material-path> [--faces <selector>]
/probuilder face delete <target> --faces <selector>
/probuilder face flip <target> [--faces <selector>]
/probuilder face subdivide <target> [--faces <selector>]
/probuilder edge bevel <target> [--faces <selector>] [--amount <0-1>]
```

Every subcommand accepts `--dry-run`, which validates the request and returns a preview without touching the scene.

**Agent / MCP operations (after `use_category('probuilder')`):**

| Operation | Risk | Description |
| --- | --- | --- |
| `probuilder.shape.create` | SafeWrite | Create a primitive: `cube\|stair\|curved_stair\|prism\|cylinder\|plane\|door\|pipe\|cone\|arch\|sphere\|torus`. `size` is the bounding box in meters (one number = uniform); `position`/`rotation` are local to `parent`; `pivot: bottom` puts the pivot at the bottom center for floor placement; `segments`/`steps` control topology. Adds a `MeshCollider` unless `collider: false`. Names are made unique among siblings. |
| `probuilder.mesh.info` | SafeRead | Vertex/face/edge/triangle counts, world bounds, materials, and per-face index, world normal, world center, facing direction, material, and smoothing group. |
| `probuilder.face.extrude` | SafeWrite | Extrude selected faces by `distance` (negative = inward) using `face_normal` (default), `vertex_normal`, or `individual`. Returns the cap face indices. |
| `probuilder.face.move` | SafeWrite | Translate selected faces by `offset` in `world` (default) or `local` space; connected geometry stretches. |
| `probuilder.face.set_material` | SafeWrite | Assign a Material asset to selected faces (default all). |
| `probuilder.face.flip_normals` | SafeWrite | Reverse face winding, e.g. to turn a box into a room viewed from inside. |
| `probuilder.face.subdivide` | SafeWrite | Split selected faces through their centers. Returns the new face indices. |
| `probuilder.edge.bevel` | SafeWrite | Bevel every edge of the selected faces; `amount` is a fraction (0–1] of the adjacent faces. |
| `probuilder.face.delete` | DestructiveWrite | Delete selected faces (refuses to delete every face). Face indices shift afterwards. |
| `probuilder.mesh.merge` | DestructiveWrite | Merge meshes into the first path of `targets` (`;`-separated or a JSON array) and delete the other source objects. |
| `probuilder.mesh.probuilderize` | SafeWrite | Convert a regular `MeshFilter` object into an editable ProBuilder mesh; the source mesh asset is untouched. |
| `probuilder.mesh.export` | SafeWrite | Save the compiled mesh as a `.asset` in an existing folder (`overwrite` to replace). |

Mutations register Undo and save the owning scene like other unifocl hierarchy mutations. Under `dryRun: true` the ProBuilder tools never modify the mesh; they validate and return a preview instead, because reverting a ProBuilder edit through Undo would leave the compiled mesh out of sync with the ProBuilder data.

**Example blockout (MCP):**

```json
{"shape": "plane", "name": "Floor", "size": "20,0,20"}
{"shape": "cube", "name": "Wall", "size": "20,3,0.2", "position": "0,0,10", "pivot": "bottom"}
{"target": "/Wall", "faces": "up", "offset": "0,1,0"}
{"target": "/Floor", "material": "Assets/Materials/Concrete.mat"}
```
