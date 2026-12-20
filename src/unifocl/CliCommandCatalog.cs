internal static class CliCommandCatalog
{
    public static List<CommandSpec> CreateRootCommands()
    {
        return
        [
            // ── core ──────────────────────────────────────────────────────
            new("/open <path> [--allow-unsafe] [--timeout <seconds>]", "Open project (starts/attaches daemon, loads project)", "/open"),
            new("/o <path>", "Alias for /open", "/o"),
            new("/close", "Detach from current project and stop attached daemon", "/close"),
            new("/c", "Alias for /close", "/c"),
            new("/quit", "Exit CLI client only (daemon keeps running)", "/quit"),
            new("/q", "Alias for /quit", "/q"),
            new("/daemon <stop|ps|attach|detach>", "Manage daemon lifecycle (startup is handled by /open)", "/daemon"),
            new("/d <stop|ps|attach|detach>", "Alias for /daemon", "/d"),
            new("/daemon stop", "Stop daemon", "/daemon stop"),
            new("/daemon ps", "Show instances, ports, uptime, project", "/daemon ps"),
            new("/daemon attach <port>", "Attach CLI to existing daemon", "/daemon attach"),
            new("/daemon detach", "Detach CLI and keep daemon alive", "/daemon detach"),
            new("/config <get|set|list|reset> [theme|recent.staleDays]", "Manage CLI preferences (theme, recent prune stale days)", "/config"),
            new("/cfg <get|set|list|reset> [theme|recent.staleDays]", "Alias for /config", "/cfg"),
            new("/status", "Show daemon/mode/editor/project/session status", "/status"),
            new("/st", "Alias for /status", "/st"),
            new("/help [topic]", "Show help by topic", "/help"),
            new("/?", "Alias for /help", "/?"),
            new("/project", "Switch contextual command router to Project mode", "/project"),
            new("/p", "Alias for /project", "/p"),
            new("/hierarchy", "Switch to Hierarchy mode (interactive TUI)", "/hierarchy"),
            new("/h", "Alias for /hierarchy", "/h"),
            new("/inspect <idx|path>", "Switch to Inspector mode and focus target", "/inspect"),
            new("/i <idx|path>", "Alias for /inspect", "/i"),
            new("/dump <hierarchy|project|inspector> [--format json|yaml] [--compact] [--depth n] [--limit n]", "Dump deterministic mode state for agentic workflows", "/dump"),
            new("/mutate (--dry-run) (--continue-on-error) <json-array>", "Batch scene mutations from a JSON op array. Context (hierarchy/inspector) is inferred per-op — no mode switching needed. Ops: create|rename|remove|move|toggle_active|add_component|remove_component|set_field|toggle_field|toggle_component", "/mutate"),
            new("/version", "Show CLI and protocol version", "/version"),
            new("/protocol", "Show supported JSON schema capabilities", "/protocol"),
            new("/clear", "Clear and redraw boot screen", "/clear"),

            // ── setup ─────────────────────────────────────────────────────
            new("/new <project-name> [unity-version] [--allow-unsafe]", "Bootstrap a new Unity project", "/new", "setup"),
            new("/clone <git-url> [--allow-unsafe]", "Clone repo and set local CLI bridge config", "/clone", "setup"),
            new("/project clone <source-path> <dest-path> [--no-library]", "Clone a Unity project to an isolated path for parallel agent use (PrivilegedExec — requires approval)", "/project", "setup"),
            new("/recent [idx|prune] [--allow-unsafe] [--prune]", "List recent projects, open by index, or prune missing/stale entries", "/recent", "setup"),
            new("/init [path-to-project]", "Generate local bridge config and install editor-side CLI bridge dependencies", "/init", "setup"),
            new("/doctor", "Run diagnostics for environment and tooling", "/doctor", "setup"),
            new("/scan [--root <dir>] [--depth n]", "Find Unity projects under a directory", "/scan", "setup"),
            new("/info <path>", "Read project metadata (Unity version/name/paths)", "/info", "setup"),
            new("/unity detect", "List installed Unity editors", "/unity detect", "setup"),
            new("/unity set <path>", "Set default Unity editor path", "/unity set", "setup"),
            new("/install-hook", "Install/validate Bridge mode integration", "/install-hook", "setup"),
            new("/agent install <codex|claude> [--workspace <path>] [--server-name <name>] [--config-root <path>] [--dry-run]", "Install/update agent MCP integration for Codex or Claude", "/agent install", "setup"),
            new("/agent setup [path-to-unity-project] [--dry-run]", "Auto-detect installed agent tools (claude, codex) and configure MCP integration for a Unity project. Defaults to current directory.", "/agent setup", "setup"),
            new("/examples", "Show common next-step flows", "/examples", "setup"),
            new("/keybinds", "Show modal keybinds/shortcuts", "/keybinds", "setup"),
            new("/shortcuts", "Alias for keybinds", "/shortcuts", "setup"),
            new("/update", "Download/install latest CLI binary for current platform", "/update", "setup"),
            new("/logs [daemon|unity] [-f]", "Tail or follow daemon/unity logs", "/logs", "setup"),

            // ── build ─────────────────────────────────────────────────────
            new("/build <run|exec|scenes|addressables|cancel|targets>", "Build pipeline commands", "/build", "build"),
            new("/build run [target] [--dev] [--debug] [--clean] [--path <output-path>]", "Run Unity build for target (prompts when omitted)", "/build run", "build"),
            new("/build exec <Method>", "Execute static build method (e.g., CI.Builder.BuildAndroidProd)", "/build exec", "build"),
            new("/build scenes", "Open interactive scene build-settings TUI", "/build scenes", "build"),
            new("/build addressables [--clean] [--update]", "Build Addressables content", "/build addressables", "build"),
            new("/build cancel", "Request cancellation of an ongoing build", "/build cancel", "build"),
            new("/build targets", "List installed Unity build support targets", "/build targets", "build"),
            new("/build logs", "Open restartable build log tail viewer", "/build logs", "build"),
            new("/b [target] [--dev] [--debug] [--clean] [--path <output-path>]", "Alias for /build run", "/b", "build"),
            new("/bx <Method>", "Alias for /build exec", "/bx", "build"),
            new("/ba [--clean] [--update]", "Alias for /build addressables", "/ba", "build"),
            new("/build snapshot-packages", "Snapshot current package manifest to .unifocl-runtime/snapshots/", "/build snapshot-packages", "build"),
            new("/build preflight", "Run preflight validation (scene-list, build-settings, packages)", "/build preflight", "build"),
            new("/build artifact-metadata", "Read last build artifact metadata from cached build report", "/build artifact-metadata", "build"),
            new("/build failure-classify", "Classify failures from last build report", "/build failure-classify", "build"),
            new("/build report", "Full build report: preflight + artifacts + failure classification", "/build report", "build"),
            new("/build scenes set <json-array>", "Replace the build scene list with a JSON array of scene paths, all enabled (SafeWrite)", "/build scenes set", "build"),

            // ── validate ──────────────────────────────────────────────────
            new("/validate <scene-list|missing-scripts|packages|build-settings|asmdef|asset-refs|addressables|scripts|all>", "Run project validation checks", "/validate", "validate"),
            new("/validate scene-list", "Check that all build-settings scene paths exist", "/validate scene-list", "validate"),
            new("/validate missing-scripts", "Scan scenes and prefabs for missing MonoBehaviour scripts", "/validate missing-scripts", "validate"),
            new("/validate packages", "Validate manifest.json vs packages-lock.json consistency", "/validate packages", "validate"),
            new("/validate build-settings", "Check PlayerSettings/build configuration sanity", "/validate build-settings", "validate"),
            new("/validate asmdef", "Validate .asmdef files for duplicates, undefined refs, and cycles", "/validate asmdef", "validate"),
            new("/validate asset-refs", "Scan asset files for broken GUID references", "/validate asset-refs", "validate"),
            new("/validate addressables", "Validate Addressables configuration if installed", "/validate addressables", "validate"),
            new("/validate scripts", "Offline Roslyn compile check for project C# scripts (no running editor required)", "/validate scripts", "validate"),
            new("/validate all", "Run all validators", "/validate all", "validate"),
            new("/val <subcommand>", "Alias for /validate", "/val", "validate"),

            // ── diag ──────────────────────────────────────────────────────
            new("/diag <script-defines|compile-errors|assembly-graph|scene-deps|prefab-deps|asset-size|import-hotspots|all>", "Run project diagnostics", "/diag", "diag"),
            new("/diag script-defines", "Show scripting define symbols per build target group", "/diag script-defines", "diag"),
            new("/diag compile-errors", "Show compiler messages from last compilation pass", "/diag compile-errors", "diag"),
            new("/diag assembly-graph", "Show assembly dependency graph (asmdef references)", "/diag assembly-graph", "diag"),
            new("/diag scene-deps", "Show asset dependencies per enabled scene", "/diag scene-deps", "diag"),
            new("/diag prefab-deps", "Show asset dependencies per prefab (capped at 100)", "/diag prefab-deps", "diag"),
            new("/diag all", "Run all diagnostics", "/diag all", "diag"),
            new("/diag asset-size", "List all project assets sorted by file size, with dependency counts", "/diag asset-size", "diag"),
            new("/diag import-hotspots", "Show most-frequently-re-imported assets from recorded import history", "/diag import-hotspots", "diag"),

            // ── test ──────────────────────────────────────────────────────
            new("/test <list|run|flaky-report> [editmode|playmode] [--timeout <seconds>]", "Test orchestration commands (attached Editor, or the official Unity CLI)", "/test", "test"),
            new("/test list", "List all tests (EditMode); opens a batchmode Editor if none is open", "/test list", "test"),
            new("/test run editmode [--timeout <seconds>]", "Run EditMode tests, capture NUnit XML results", "/test run editmode", "test"),
            new("/test run playmode [--timeout <seconds>]", "Run PlayMode tests, capture NUnit XML results", "/test run playmode", "test"),
            new("/test flaky-report", "Show tests with mixed Pass/Fail outcomes across run history", "/test flaky-report", "test"),

            // ── upm ───────────────────────────────────────────────────────
            new("/upm", "Unity Package Manager commands", "/upm", "upm"),
            new("/upm list [--outdated] [--builtin] [--git]", "List installed Unity packages (UPM)", "/upm list", "upm"),
            new("/upm ls [--outdated] [--builtin] [--git]", "Alias for /upm list", "/upm ls", "upm"),
            new("/upm install <target>", "Install Unity package by registry ID, Git URL, or file: path", "/upm install", "upm"),
            new("/upm add <target>", "Alias for /upm install", "/upm add", "upm"),
            new("/upm i <target>", "Alias for /upm install", "/upm i", "upm"),
            new("/upm remove <id>", "Remove Unity package by package ID", "/upm remove", "upm"),
            new("/upm rm <id>", "Alias for /upm remove", "/upm rm", "upm"),
            new("/upm uninstall <id>", "Alias for /upm remove", "/upm uninstall", "upm"),
            new("/upm update <id> [version]", "Update package to latest or specified version", "/upm update", "upm"),
            new("/upm u <id> [version]", "Alias for /upm update", "/upm u", "upm"),

            // ── addressable ───────────────────────────────────────────────
            new("/addressable init", "Create Addressables settings and default groups if missing", "/addressable init", "addressable"),
            new("/addressable profile list", "List Addressables profiles with evaluated variables", "/addressable profile list", "addressable"),
            new("/addressable profile set <name>", "Set active Addressables profile", "/addressable profile set", "addressable"),
            new("/addressable group list", "List Addressables groups, packing mode, and compression", "/addressable group list", "addressable"),
            new("/addressable group create <name> [--default]", "Create an Addressables group", "/addressable group create", "addressable"),
            new("/addressable group remove <name>", "Remove an Addressables group and unmark entries", "/addressable group remove", "addressable"),
            new("/addressable entry add <asset-path> <group-name>", "Mark asset as Addressable and assign group", "/addressable entry add", "addressable"),
            new("/addressable entry remove <asset-path>", "Unmark an Addressable asset entry", "/addressable entry remove", "addressable"),
            new("/addressable entry rename <asset-path> <new-address>", "Set Addressable key for asset entry", "/addressable entry rename", "addressable"),
            new("/addressable entry label <asset-path> <label> [--remove]", "Add/remove Addressables label on entry", "/addressable entry label", "addressable"),
            new("/addressable bulk add --folder <path> --group <name> [--type <T>]", "Bulk add folder assets to an Addressables group", "/addressable bulk add", "addressable"),
            new("/addressable bulk label --folder <path> --label <name> [--type <T>] [--remove]", "Bulk apply/remove Addressables label over folder assets", "/addressable bulk label", "addressable"),
            new("/addressable analyze [--duplicate]", "Analyze Addressables layout or duplicate dependencies", "/addressable analyze", "addressable"),

            // ── tag ───────────────────────────────────────────────────────
            new("/tag <list|add|remove>", "Manage Unity project tags (built-in and custom)", "/tag", "tag"),
            new("/tag list", "List all tags (built-in and custom)", "/tag list", "tag"),
            new("/tag ls", "Alias for /tag list", "/tag ls", "tag"),
            new("/tag add <name>", "Add a new custom tag. Fails if it already exists", "/tag add", "tag"),
            new("/tag a <name>", "Alias for /tag add", "/tag a", "tag"),
            new("/tag remove <name>", "Remove a custom tag. Fails if the tag is built-in", "/tag remove", "tag"),
            new("/tag rm <name>", "Alias for /tag remove", "/tag rm", "tag"),

            // ── layer ─────────────────────────────────────────────────────
            new("/layer <list|add|rename|remove>", "Manage Unity project layers (indices 0-31)", "/layer", "layer"),
            new("/layer list", "List all layers showing index and name", "/layer list", "layer"),
            new("/layer ls", "Alias for /layer list", "/layer ls", "layer"),
            new("/layer add <name> [--index <idx>]", "Add a layer. Finds first empty user slot (8-31) unless --index is given", "/layer add", "layer"),
            new("/layer a <name> [--index <idx>]", "Alias for /layer add", "/layer a", "layer"),
            new("/layer rename <old-name|index> <new-name>", "Rename a user layer. Fails for built-in layers (0-7)", "/layer rename", "layer"),
            new("/layer rn <old-name|index> <new-name>", "Alias for /layer rename", "/layer rn", "layer"),
            new("/layer remove <name|index>", "Clear a user layer slot. Fails for built-in layers (0-7)", "/layer remove", "layer"),
            new("/layer rm <name|index>", "Alias for /layer remove", "/layer rm", "layer"),

            // ── asset ─────────────────────────────────────────────────────
            new("/asset rename <path> <new-name>", "Rename an asset at the given path (DestructiveWrite, requires approval)", "/asset rename", "asset"),
            new("/asset remove <path>", "Delete an asset at the given path (DestructiveWrite, requires approval)", "/asset remove", "asset"),
            new("/asset create-script <name> <path>", "Create a C# script; path is a folder under Assets or the target .cs file, quote paths with spaces (SafeWrite)", "/asset create-script", "asset"),
            new("/asset describe <path> [--engine blip|clip]", "Describe asset visually using local BLIP/CLIP model (SafeRead)", "/asset describe", "asset"),
            new("/asset get <path> [<field>]", "Read serialized fields from a ScriptableObject or asset importer; quote paths with spaces (SafeRead)", "/asset get", "asset"),
            new("/asset set <path> <field> <value>", "Write a serialized field on a ScriptableObject or asset importer; quote paths with spaces (SafeWrite)", "/asset set", "asset"),
            new("/asset refresh [<path>]", "Trigger AssetDatabase.Refresh or targeted reimport of a single asset (SafeWrite)", "/asset refresh", "asset"),

            // ── animator ──────────────────────────────────────────────────
            new("/animator param add <asset-path> <name> <type>", "Add a parameter to an AnimatorController (type: float|int|bool|trigger)", "/animator param add", "animation"),
            new("/animator param remove <asset-path> <name>", "Remove a parameter from an AnimatorController by name", "/animator param remove", "animation"),
            new("/animator state add <asset-path> <name> [--layer <n>]", "Add a new state to the target layer's root state machine (layer 0 by default)", "/animator state add", "animation"),
            new("/animator transition add <asset-path> <from-state> <to-state> [--layer <n>]", "Create a transition between two states; use AnyState as <from-state> to route from the Any state", "/animator transition add", "animation"),

            // ── clip ──────────────────────────────────────────────────────
            new("/clip config <asset-path> [--loop-time <bool>] [--loop-pose <bool>]", "Modify loop settings of an AnimationClip", "/clip config", "animation"),
            new("/clip event add <asset-path> <time> <function-name> [--string <val>|--float <val>|--int <val>]", "Insert an AnimationEvent at the specified time (seconds)", "/clip event add", "animation"),
            new("/clip event clear <asset-path>", "Remove all animation events from a clip (DestructiveWrite)", "/clip event clear", "animation"),
            new("/clip curve clear <asset-path>", "Remove all property curves/keyframes from a clip (DestructiveWrite)", "/clip curve clear", "animation"),

            // ── scene ─────────────────────────────────────────────────────
            new("/scene load <path>", "Load a scene by path (replaces current)", "/scene load", "scene"),
            new("/scene add <path>", "Additively load a scene by path", "/scene add", "scene"),
            new("/scene unload <path>", "Unload an additively-loaded scene", "/scene unload", "scene"),
            new("/scene remove <path>", "Remove a scene from the loaded set", "/scene remove", "scene"),
            new("/hierarchy snapshot", "Dump the current scene hierarchy as structured data (same as /dump hierarchy)", "/hierarchy snapshot", "scene"),

            // ── time ─────────────────────────────────────────────────────
            new("/time scale <float>", "Set Time.timeScale (e.g., 0.1 for slow motion, 2.0 for fast-forward)", "/time scale", "time"),

            // ── compile ───────────────────────────────────────────────────
            new("/compile request", "Trigger a Unity script recompilation (Bridge mode only — returns unsupported route in Host/batch mode)", "/compile request", "compile"),
            new("/compile status", "Check the result of the last compilation pass (Bridge mode only — returns unsupported route in Host/batch mode)", "/compile status", "compile"),

            // ── console ──────────────────────────────────────────────────
            new("/console <dump|tail|clear>", "Unity console log commands", "/console", "console"),
            new("/console dump [--type <type>] [--limit <n>]", "Dump Unity logs as structured JSON (type: error|warning|log)", "/console dump", "console"),
            new("/console tail [--follow]", "Stream console log output (TUI)", "/console tail", "console"),
            new("/console clear", "Clear the Unity console log", "/console clear", "console"),

            // ── playmode ─────────────────────────────────────────────────
            new("/playmode <start|stop|pause|resume|step>", "Control Unity Editor Play Mode", "/playmode", "playmode"),
            new("/playmode start", "Enter Play Mode and wait until the Editor is in it", "/playmode start", "playmode"),
            new("/playmode stop", "Exit Play Mode, restore edit-time state and wait until the Editor is back in Edit Mode", "/playmode stop", "playmode"),
            new("/playmode pause", "Pause the active Play Mode session", "/playmode pause", "playmode"),
            new("/playmode resume", "Resume a paused Play Mode session", "/playmode resume", "playmode"),
            new("/playmode step", "Advance the game by exactly one frame (must be paused)", "/playmode step", "playmode"),

            // ── eval ──────────────────────────────────────────────────────
            new("/eval '<code>' [--declarations '<decl>'] [--timeout <ms>] [--dry-run] [--json]", "Evaluate a C# statement body in the Unity Editor context — snippet is taken verbatim (quotes/spaces safe); a bare expression is auto-returned (PrivilegedExec)", "/eval", "eval"),
            new("/ev '<code>'", "Alias for /eval", "/ev", "eval"),

            // ── timeline ─────────────────────────────────────────────
            new("/timeline <track|clip|bind> ...", "Unity Timeline authoring commands (requires com.unity.timeline package)", "/timeline", "timeline"),
            new("/timeline track add --asset <path> --type <animation|audio|activation|control|group> [--name <n>]", "Add a track to a TimelineAsset (SafeWrite)", "/timeline track add", "timeline"),
            new("/timeline clip add --asset <path> --track <n> --name <n> [--placement <directive>] [--ref <n>] [--at <t>] [--duration <s>]", "Add a clip with semantic placement — no raw time needed (SafeWrite)", "/timeline clip add", "timeline"),
            new("/timeline clip ease --asset <path> --track <n> --clip <n> [--mix-in <easing>] [--mix-out <easing>]", "Apply CSS-style easing to clip blend curves (SafeWrite)", "/timeline clip ease", "timeline"),
            new("/timeline clip preset --asset <path> --track <n> --clip <n> --preset <name>", "Assign a procedural motion preset AnimationClip (SafeWrite)", "/timeline clip preset", "timeline"),
            new("/timeline bind --director <path> --track <n> --target <path>", "Bind a track on a PlayableDirector to a scene object (SafeWrite)", "/timeline bind", "timeline"),
            new("/timeline marker add --asset <path> --time <t> [--signal <path>]", "Add a SignalEmitter marker to a TimelineAsset's marker track (SafeWrite)", "/timeline marker add", "timeline"),

            // ── probuilder ───────────────────────────────────────────
            new("/probuilder <shape|mesh|face|edge> ...", "ProBuilder level-geometry commands (optional: requires com.unity.probuilder 5.0+; agents can also use_category('probuilder'))", "/probuilder", "probuilder"),
            new("/probuilder shape create <shape> [--name <n>] [--parent <path>] [--position x,y,z] [--rotation x,y,z] [--size x,y,z] [--pivot center|bottom] [--material <path>] [--segments <n>] [--steps <n>] [--no-collider]", "Create a ProBuilder primitive: cube|stair|curved_stair|prism|cylinder|plane|door|pipe|cone|arch|sphere|torus (SafeWrite)", "/probuilder shape create", "probuilder"),
            new("/probuilder mesh info <target> [--max-faces <n>] [--no-include-faces]", "Mesh stats plus per-face index, normal, center and facing direction (SafeRead)", "/probuilder mesh info", "probuilder"),
            new("/probuilder mesh merge <target> <other>... [--name <n>]", "Merge ProBuilder meshes into the first target and delete the others (DestructiveWrite)", "/probuilder mesh merge", "probuilder"),
            new("/probuilder mesh probuilderize <target> [--no-quads] [--no-smoothing] [--smoothing-angle <deg>]", "Convert a regular MeshFilter object into an editable ProBuilder mesh (SafeWrite)", "/probuilder mesh probuilderize", "probuilder"),
            new("/probuilder mesh export <target> <Assets/.../Name.asset> [--overwrite]", "Save the compiled mesh as a Mesh asset (SafeWrite)", "/probuilder mesh export", "probuilder"),
            new("/probuilder face extrude <target> --faces <selector> [--distance <m>] [--method face_normal|vertex_normal|individual]", "Extrude faces; selector = all | indices | up|down|left|right|forward|back (SafeWrite)", "/probuilder face extrude", "probuilder"),
            new("/probuilder face move <target> --faces <selector> --offset x,y,z [--space world|local]", "Translate faces (connected geometry stretches) (SafeWrite)", "/probuilder face move", "probuilder"),
            new("/probuilder face material <target> <material-path> [--faces <selector>]", "Assign a material to faces (SafeWrite)", "/probuilder face material", "probuilder"),
            new("/probuilder face delete <target> --faces <selector>", "Delete faces, leaving an opening (DestructiveWrite)", "/probuilder face delete", "probuilder"),
            new("/probuilder face flip <target> [--faces <selector>]", "Flip face normals, e.g. to turn a box into a room (SafeWrite)", "/probuilder face flip", "probuilder"),
            new("/probuilder face subdivide <target> [--faces <selector>]", "Subdivide faces through their centers (SafeWrite)", "/probuilder face subdivide", "probuilder"),
            new("/probuilder edge bevel <target> [--faces <selector>] [--amount <0-1>]", "Bevel the edges of the selected faces (SafeWrite)", "/probuilder edge bevel", "probuilder"),

            // ── recorder ─────────────────────────────────────────────
            new("/recorder <start|stop|status|config|switch|snapshot>", "Unity Recorder capture commands (requires com.unity.recorder package, except snapshot)", "/recorder", "recorder"),
            new("/recorder start [--profile <name>]", "Start a Recorder capture session under the named profile (default: current). Errors if none configured (PrivilegedExec)", "/recorder start", "recorder"),
            new("/recorder stop", "Stop recording and flush output to disk (PrivilegedExec)", "/recorder stop", "recorder"),
            new("/recorder status", "Show current Recorder state, active profile, and all configured profiles (SafeRead)", "/recorder status", "recorder"),
            new("/recorder config <profile-name> [--output <path>] [--fps <n>] [--cap-frame-rate] [--width <n>] [--height <n>]", "Configure a recorder profile's output, frame rate, and resolution (SafeWrite)", "/recorder config", "recorder"),
            new("/recorder switch <profile-name>", "Switch the active recorder profile (enables named profile, disables all others) (SafeWrite)", "/recorder switch", "recorder"),
            new("/recorder snapshot [--output <path>] [--super-size <n>]", "Capture a single screenshot frame via ScreenCapture. No Unity Recorder package required (PrivilegedExec)", "/recorder snapshot", "recorder"),
            new("/recorder sceneview [--output <path>] [--width <n>] [--height <n>] [--frame <path|selection>]", "Capture the Scene View camera to a PNG in Edit or Play mode; --frame fits an object without moving the user's view (SafeWrite)", "/recorder sceneview", "recorder"),

            // ── debug-artifact ──────────────────────────────────────────
            new("/debug-artifact prep [--tier 0|1|2|3]", "Prepare for debug artifact collection: clears console, starts profiler (T2+), starts recorder (T3). Run before playmode.", "/debug-artifact prep", "diag"),
            new("/debug-artifact collect [--tier 0|1|2|3]", "Collect tiered debug artifact (environment, logs, validation, profiling) as structured JSON", "/debug-artifact collect", "diag"),
            new("/debug-artifact", "Debug artifact commands (prep, collect)", "/debug-artifact", "diag"),

            // ── profiling ─────────────────────────────────────────────────
            new("/profiler inspect", "Show profiler state: enabled, deep profiling, frame range, memory stats", "/profiler inspect", "profiling"),
            new("/profiler start [--deep] [--editor] [--keep-frames]", "Start profiler recording", "/profiler start", "profiling"),
            new("/profiler stop", "Stop profiler recording, return frame range summary", "/profiler stop", "profiling"),
            new("/profiler load <path> [--keep-existing]", "Load a profiler capture (.data) into the editor session", "/profiler load", "profiling"),
            new("/profiler save <path>", "Save current editor profiler session to disk", "/profiler save", "profiling"),
            new("/profiler snapshot <path>", "Take a memory snapshot (.snap)", "/profiler snapshot", "profiling"),
            new("/profiler frames --from <a> --to <b>", "Frame range statistics (CPU/GPU/FPS avg/p50/p95/max)", "/profiler frames", "profiling"),
            new("/profiler counters --from <a> --to <b> [--names <list>]", "Extract counter series for a frame range", "/profiler counters", "profiling"),
            new("/profiler threads --frame <n>", "Enumerate profiler threads for a frame", "/profiler threads", "profiling"),
            new("/profiler markers --frame <n>", "Top markers by time for a single frame", "/profiler markers", "profiling"),
            new("/profiler markers --from <a> --to <b>", "Aggregated marker hotspot table for a frame range", "/profiler markers", "profiling"),
            new("/profiler sample --frame <n> --thread <idx>", "Raw sample details for a frame/thread", "/profiler sample", "profiling"),
            new("/profiler gc-alloc --from <a> --to <b>", "GC allocation analysis for a frame range", "/profiler gc-alloc", "profiling"),
            new("/profiler compare <baseline> <candidate>", "Compare two captures or frame ranges", "/profiler compare", "profiling"),
            new("/profiler budget-check <expressions...>", "Check performance budgets (CI-friendly pass/fail)", "/profiler budget-check", "profiling"),
            new("/profiler export-summary <path>", "Export analysis summary to file", "/profiler export-summary", "profiling"),
            new("/profiler live start [--counters <list>] [--duration <seconds>]", "Start low-overhead live counter recording", "/profiler live start", "profiling"),
            new("/profiler live stop", "Stop live counter recording and return stats", "/profiler live stop", "profiling"),
            new("/profiler recorders", "List available profiler recorders/counters", "/profiler recorders", "profiling"),
            new("/profiler frame-timing", "CPU/GPU frame timing from FrameTimingManager", "/profiler frame-timing", "profiling"),
            new("/profiler binary-log start <path>", "Start raw binary log (.raw) via Profiler.logFile", "/profiler binary-log start", "profiling"),
            new("/profiler binary-log stop", "Stop raw binary logging", "/profiler binary-log stop", "profiling"),
            new("/profiler annotate session <json>", "Emit session metadata into the profiler stream", "/profiler annotate session", "profiling"),
            new("/profiler annotate frame <json>", "Emit frame metadata into the profiler stream", "/profiler annotate frame", "profiling"),

            // ── runtime ──────────────────────────────────────────────────────
            new("/preview <group> <command> [argsJson]", "Run any Unity Pipeline command in a sandbox: report what it changes, then undo it (e.g. /preview gameobject create {\"name\":\"Probe\"})", "/preview", "preview"),
            new("/runtime target list", "List available runtime targets (Editor PlayMode, devices, standalone builds)", "/runtime target list", "runtime"),
            new("/runtime attach <target>", "Attach to a runtime target by address (e.g. editor:playmode, android:pixel-7)", "/runtime attach", "runtime"),
            new("/runtime status", "Show connection status of the attached runtime target", "/runtime status", "runtime"),
            new("/runtime detach", "Disconnect from the current runtime target", "/runtime detach", "runtime"),
            new("/runtime manifest", "Request and display the runtime command manifest from the attached player", "/runtime manifest", "runtime"),
            new("/runtime query <command> [argsJson]", "Execute a read-only query on the attached runtime target", "/runtime query", "runtime"),
            new("/runtime exec <command> [argsJson]", "Execute a command on the attached runtime target", "/runtime exec", "runtime"),
            new("/runtime job submit <command> [argsJson]", "Submit a long-running job to the attached runtime target", "/runtime job submit", "runtime"),
            new("/runtime job status <jobId>", "Check the status of a durable runtime job", "/runtime job status", "runtime"),
            new("/runtime job cancel <jobId>", "Cancel a running runtime job", "/runtime job cancel", "runtime"),
            new("/runtime job list", "List all runtime jobs (active and completed)", "/runtime job list", "runtime"),
            new("/runtime stream subscribe <channel> [filterJson]", "Subscribe to a live event stream from the runtime", "/runtime stream subscribe", "runtime"),
            new("/runtime stream unsubscribe <subscriptionId>", "Unsubscribe from a runtime event stream", "/runtime stream unsubscribe", "runtime"),
            new("/runtime watch add <expression> [target] [intervalMs]", "Add a variable watch on the runtime target", "/runtime watch add", "runtime"),
            new("/runtime watch remove <watchId>", "Remove a variable watch", "/runtime watch remove", "runtime"),
            new("/runtime watch list", "List all active variable watches", "/runtime watch list", "runtime"),
            new("/runtime watch poll", "Poll all active watches and return current values", "/runtime watch poll", "runtime"),
            new("/runtime scenario run <path>", "Run a YAML scenario file against the attached runtime", "/runtime scenario run", "runtime"),
            new("/runtime scenario list", "List available scenario files in .unifocl/scenarios/", "/runtime scenario list", "runtime"),
            new("/runtime scenario validate <path>", "Validate a scenario file without executing it", "/runtime scenario validate", "runtime"),
            new("/runtime", "Runtime operations: target, attach, status, manifest, query, exec, job, stream, watch, scenario", "/runtime", "runtime")
        ];
    }

    public static List<CommandSpec> CreateProjectCommands()
    {
        return
        [
            // ── core (navigation / basic operations) ──────────────────────
            new("list", "List entries in active mode", "list"),
            new("ls", "Alias for list", "ls"),
            new("enter <idx>", "Enter selected node/folder/component", "enter"),
            new("cd <idx>", "Alias for enter", "cd"),
            new("up", "Navigate up one level in active mode", "up"),
            new("..", "Alias for up", ".."),
            new("make --type <type> [--count <count>] [--name <name>] [--parent <idx|name>]", "Create typed asset(s) in project mode", "make"),
            new("mk <type> [count] [--name <name>|-n <name>] [--parent <idx|name>]", "Alias for make", "mk"),
            new("load <idx|name>", "Load/open scene, prefab, or script in project mode", "load"),
            new("remove <idx>", "Remove selected item in active mode", "remove"),
            new("rm <idx>", "Alias for remove", "rm"),
            new("rename <idx> <new-name>", "Rename selected item (mode dependent)", "rename"),
            new("rn <idx> <new-name>", "Alias for rename", "rn"),
            new("set <field> <value...>", "Set field/property in active mode", "set"),
            new("s <field> <value...>", "Alias for set", "s"),
            new("toggle <target>", "Toggle bool/active/enabled in active mode", "toggle"),
            new("t <target>", "Alias for toggle", "t"),
            new("f [--type <type>|t:<type>] <query>", "Fuzzy find in active mode", "f"),
            new("ff [--type <type>|t:<type>] <query>", "Alias for fuzzy find", "ff"),
            new("move <...>", "Move/reorder item in active mode", "move"),
            new("mv <...>", "Alias for move", "mv"),
            new("inspect", "Enter inspector for focused object", "inspect"),
            new("asset find <query>", "Fuzzy find assets in project mode", "asset find"),
            new("asset duplicate <idx|name> [new-path]", "Duplicate an asset in project mode", "asset duplicate"),

            // ── build ─────────────────────────────────────────────────────
            new("project clone <source-path> <dest-path> [--no-library]", "Clone a Unity project to an isolated path for parallel agent use (PrivilegedExec — requires approval)", "project clone", "build"),
            new("build run [target] [--dev] [--debug] [--clean] [--path <output-path>]", "Run Unity build for target", "build run", "build"),
            new("build exec <Method>", "Execute static build method", "build exec", "build"),
            new("build scenes", "Open interactive scene build-settings TUI", "build scenes", "build"),
            new("build addressables [--clean] [--update]", "Build Addressables content", "build addressables", "build"),
            new("build cancel", "Request cancellation of an ongoing build", "build cancel", "build"),
            new("build targets", "List installed Unity build support targets", "build targets", "build"),
            new("build logs", "Open restartable build log tail viewer", "build logs", "build"),
            new("build snapshot-packages", "Snapshot current package manifest", "build snapshot-packages", "build"),
            new("build preflight", "Run preflight validation checks", "build preflight", "build"),
            new("build artifact-metadata", "Read last build artifact metadata", "build artifact-metadata", "build"),
            new("build failure-classify", "Classify failures from last build report", "build failure-classify", "build"),
            new("build report", "Full build report: preflight + artifacts + failures", "build report", "build"),
            new("b [target] [--dev] [--debug] [--clean] [--path <output-path>]", "Alias for build run", "b", "build"),
            new("bx <Method>", "Alias for build exec", "bx", "build"),
            new("ba [--clean] [--update]", "Alias for build addressables", "ba", "build"),

            // ── test ──────────────────────────────────────────────────────
            new("test list", "List all tests (EditMode); opens a batchmode Editor if none is open", "test list", "test"),
            new("test run editmode [--timeout <seconds>]", "Run EditMode tests, capture NUnit XML results", "test run editmode", "test"),
            new("test run playmode [--timeout <seconds>]", "Run PlayMode tests (may trigger player build)", "test run playmode", "test"),

            // ── upm ───────────────────────────────────────────────────────
            new("upm list [--outdated] [--builtin] [--git]", "List installed Unity packages (UPM)", "upm list", "upm"),
            new("upm ls [--outdated] [--builtin] [--git]", "Alias for upm list", "upm ls", "upm"),
            new("upm install <target>", "Install Unity package by registry ID, Git URL, or file: path", "upm install", "upm"),
            new("upm add <target>", "Alias for upm install", "upm add", "upm"),
            new("upm i <target>", "Alias for upm install", "upm i", "upm"),
            new("upm remove <id>", "Remove Unity package by package ID", "upm remove", "upm"),
            new("upm rm <id>", "Alias for upm remove", "upm rm", "upm"),
            new("upm uninstall <id>", "Alias for upm remove", "upm uninstall", "upm"),
            new("upm update <id> [version]", "Update package to latest or specified version", "upm update", "upm"),
            new("upm u <id> [version]", "Alias for upm update", "upm u", "upm"),

            // ── addressable ───────────────────────────────────────────────
            new("addressable init", "Create Addressables settings and default groups if missing", "addressable init", "addressable"),
            new("addressable profile list", "List Addressables profiles with evaluated variables", "addressable profile list", "addressable"),
            new("addressable profile set <name>", "Set active Addressables profile", "addressable profile set", "addressable"),
            new("addressable group list", "List Addressables groups, packing mode, and compression", "addressable group list", "addressable"),
            new("addressable group create <name> [--default]", "Create an Addressables group", "addressable group create", "addressable"),
            new("addressable group remove <name>", "Remove an Addressables group and unmark entries", "addressable group remove", "addressable"),
            new("addressable entry add <asset-path> <group-name>", "Mark asset as Addressable and assign group", "addressable entry add", "addressable"),
            new("addressable entry remove <asset-path>", "Unmark an Addressable asset entry", "addressable entry remove", "addressable"),
            new("addressable entry rename <asset-path> <new-address>", "Set Addressable key for asset entry", "addressable entry rename", "addressable"),
            new("addressable entry label <asset-path> <label> [--remove]", "Add/remove Addressables label on entry", "addressable entry label", "addressable"),
            new("addressable bulk add --folder <path> --group <name> [--type <T>]", "Bulk add folder assets to an Addressables group", "addressable bulk add", "addressable"),
            new("addressable bulk label --folder <path> --label <name> [--type <T>] [--remove]", "Bulk apply/remove Addressables label over folder assets", "addressable bulk label", "addressable"),
            new("addressable analyze [--duplicate]", "Analyze Addressables layout or duplicate dependencies", "addressable analyze", "addressable"),

            // ── tag ───────────────────────────────────────────────────────
            new("tag list", "List all tags (built-in and custom)", "tag list", "tag"),
            new("tag ls", "Alias for tag list", "tag ls", "tag"),
            new("tag add <name>", "Add a new custom tag", "tag add", "tag"),
            new("tag a <name>", "Alias for tag add", "tag a", "tag"),
            new("tag remove <name>", "Remove a custom tag", "tag remove", "tag"),
            new("tag rm <name>", "Alias for tag remove", "tag rm", "tag"),

            // ── layer ─────────────────────────────────────────────────────
            new("layer list", "List all layers showing index and name", "layer list", "layer"),
            new("layer ls", "Alias for layer list", "layer ls", "layer"),
            new("layer add <name> [--index <idx>]", "Add a layer at first empty user slot (8-31) or specified index", "layer add", "layer"),
            new("layer a <name> [--index <idx>]", "Alias for layer add", "layer a", "layer"),
            new("layer rename <old-name|index> <new-name>", "Rename a user layer (fails for built-in layers 0-7)", "layer rename", "layer"),
            new("layer rn <old-name|index> <new-name>", "Alias for layer rename", "layer rn", "layer"),
            new("layer remove <name|index>", "Clear a user layer slot (fails for built-in layers 0-7)", "layer remove", "layer"),
            new("layer rm <name|index>", "Alias for layer remove", "layer rm", "layer"),

            // ── asset ─────────────────────────────────────────────────────
            new("asset rename <path> <new-name>", "Rename an asset at the given path (quote paths with spaces)", "asset rename", "asset"),
            new("asset remove <path>", "Delete an asset at the given path (quote paths with spaces)", "asset remove", "asset"),
            new("asset create-script <name> <path>", "Create a C# script; path is a folder under Assets or the target .cs file, quote paths with spaces", "asset create-script", "asset"),
            new("asset get <path> [<field>]", "Read serialized fields from a ScriptableObject or asset importer; quote paths with spaces", "asset get", "asset"),
            new("asset set <path> <field> <value>", "Write a serialized field on a ScriptableObject or asset importer; quote paths with spaces", "asset set", "asset"),
            new("asset refresh [<path>]", "Trigger AssetDatabase.Refresh or targeted reimport of a single asset", "asset refresh", "asset"),

            // ── time ─────────────────────────────────────────────────────
            new("time scale <float>", "Set Time.timeScale (e.g., 0.1 for slow motion)", "time scale", "time"),

            // ── timeline ─────────────────────────────────────────────────
            new("timeline track add --asset <path> --type <animation|audio|activation|control|group> [--name <n>]", "Add a track to a TimelineAsset (SafeWrite)", "timeline track add", "timeline"),
            new("timeline clip add --asset <path> --track <n> --name <n> [--placement <directive>] [--ref <n>] [--at <t>] [--duration <s>]", "Add a clip with semantic placement (SafeWrite)", "timeline clip add", "timeline"),
            new("timeline clip ease --asset <path> --track <n> --clip <n> [--mix-in <easing>] [--mix-out <easing>]", "Apply CSS-style easing to clip blend curves (SafeWrite)", "timeline clip ease", "timeline"),
            new("timeline clip preset --asset <path> --track <n> --clip <n> --preset <name>", "Assign a procedural motion preset AnimationClip (SafeWrite)", "timeline clip preset", "timeline"),
            new("timeline bind --director <path> --track <n> --target <path>", "Bind a track on a PlayableDirector to a scene object (SafeWrite)", "timeline bind", "timeline"),
            new("timeline marker add --asset <path> --time <t> [--signal <path>]", "Add a SignalEmitter marker to a TimelineAsset's marker track (SafeWrite)", "timeline marker add", "timeline"),

            // ── recorder ─────────────────────────────────────────────────
            new("recorder start [--profile <name>]", "Start a Recorder capture session (default: current profile)", "recorder start", "recorder"),
            new("recorder stop", "Stop recording and flush output to disk", "recorder stop", "recorder"),
            new("recorder status", "Show Recorder state, active profile, and all profiles", "recorder status", "recorder"),
            new("recorder config <profile-name> [--output <path>] [--fps <n>] [--cap-frame-rate] [--width <n>] [--height <n>]", "Configure a recorder profile", "recorder config", "recorder"),
            new("recorder switch <profile-name>", "Switch the active recorder profile", "recorder switch", "recorder"),
            new("recorder snapshot [--output <path>] [--super-size <n>]", "Capture a single screenshot frame via ScreenCapture (no Unity Recorder package required)", "recorder snapshot", "recorder"),
            new("recorder sceneview [--output <path>] [--width <n>] [--height <n>] [--frame <path|selection>]", "Capture the Scene View camera to a PNG in Edit or Play mode (no Unity Recorder package required)", "recorder sceneview", "recorder"),

            // ── compile ───────────────────────────────────────────────────
            new("compile request", "Trigger a Unity script recompilation (Bridge mode only — returns unsupported route in Host/batch mode)", "compile request", "compile"),
            new("compile status", "Check the result of the last compilation pass (Bridge mode only — returns unsupported route in Host/batch mode)", "compile status", "compile"),

            // ── console ──────────────────────────────────────────────────
            new("console dump [--type <type>] [--limit <n>]", "Dump Unity logs as structured JSON (type: error|warning|log)", "console dump", "console"),
            new("console tail [--follow]", "Stream console log output", "console tail", "console"),
            new("console clear", "Clear the Unity console log", "console clear", "console"),

            // ── playmode ─────────────────────────────────────────────────
            new("playmode start", "Enter Play Mode and wait until the Editor is in it", "playmode start", "playmode"),
            new("playmode stop", "Exit Play Mode, restore edit-time state and wait until the Editor is back in Edit Mode", "playmode stop", "playmode"),
            new("playmode pause", "Pause the active Play Mode session", "playmode pause", "playmode"),
            new("playmode resume", "Resume a paused Play Mode session", "playmode resume", "playmode"),
            new("playmode step", "Advance the game by exactly one frame (must be paused)", "playmode step", "playmode"),

            // ── scene ─────────────────────────────────────────────────────
            new("scene load <path>", "Load a scene by path (replaces current)", "scene load", "scene"),
            new("scene add <path>", "Additively load a scene by path", "scene add", "scene"),
            new("scene unload <path>", "Unload an additively-loaded scene", "scene unload", "scene"),
            new("scene remove <path>", "Remove a scene from the loaded set", "scene remove", "scene"),
            new("hierarchy snapshot", "Dump the current scene hierarchy as structured data", "hierarchy snapshot", "scene"),

            // ── animator ──────────────────────────────────────────────────
            new("animator param add <asset-path> <name> <type>", "Add a parameter to an AnimatorController (type: float|int|bool|trigger)", "animator param add", "animation"),
            new("animator param remove <asset-path> <name>", "Remove a parameter from an AnimatorController by name", "animator param remove", "animation"),
            new("animator state add <asset-path> <name> [--layer <n>]", "Add a new state to the target layer's root state machine (layer 0 by default)", "animator state add", "animation"),
            new("animator transition add <asset-path> <from-state> <to-state> [--layer <n>]", "Create a transition between two states; use AnyState as <from-state> to route from the Any state", "animator transition add", "animation"),

            // ── clip ──────────────────────────────────────────────────────
            new("clip config <asset-path> [--loop-time <bool>] [--loop-pose <bool>]", "Modify loop settings of an AnimationClip", "clip config", "animation"),
            new("clip event add <asset-path> <time> <function-name> [--string <val>|--float <val>|--int <val>]", "Insert an AnimationEvent at the specified time (seconds)", "clip event add", "animation"),
            new("clip event clear <asset-path>", "Remove all animation events from a clip", "clip event clear", "animation"),
            new("clip curve clear <asset-path>", "Remove all property curves/keyframes from a clip", "clip curve clear", "animation"),

            // ── prefab ────────────────────────────────────────────────────
            new("prefab create <idx|name> <asset-path>", "Convert scene GameObject to new Prefab Asset on disk", "prefab create", "prefab"),
            new("prefab apply <idx>", "Push instance overrides back to source Prefab Asset", "prefab apply", "prefab"),
            new("prefab revert <idx>", "Discard local overrides, revert to source Prefab Asset", "prefab revert", "prefab"),
            new("prefab unpack <idx> [--completely]", "Break prefab connection, turn into regular GameObject", "prefab unpack", "prefab"),
            new("prefab variant <source-path> <new-path>", "Create Prefab Variant inheriting from base prefab", "prefab variant", "prefab"),

            // ── runtime ──────────────────────────────────────────────────────
            new("runtime target list", "List available runtime targets (devices, builds, editor playmode)", "runtime target list", "runtime"),
            new("runtime attach <target>", "Attach to a runtime target (e.g. editor:playmode, android:pixel-7)", "runtime attach", "runtime"),
            new("runtime status", "Show runtime connection status", "runtime status", "runtime"),
            new("runtime detach", "Disconnect from runtime target", "runtime detach", "runtime"),
            new("runtime manifest", "Request runtime command manifest from attached player", "runtime manifest", "runtime"),
            new("runtime query <command> [argsJson]", "Execute a read-only query on the runtime target", "runtime query", "runtime"),
            new("runtime exec <command> [argsJson]", "Execute a command on the runtime target", "runtime exec", "runtime"),
            new("runtime job submit <command> [argsJson]", "Submit a long-running runtime job", "runtime job submit", "runtime"),
            new("runtime job status <jobId>", "Check durable job status", "runtime job status", "runtime"),
            new("runtime job cancel <jobId>", "Cancel a running job", "runtime job cancel", "runtime"),
            new("runtime job list", "List all runtime jobs", "runtime job list", "runtime"),
            new("runtime stream subscribe <channel>", "Subscribe to a live event stream", "runtime stream subscribe", "runtime"),
            new("runtime stream unsubscribe <id>", "Unsubscribe from a stream", "runtime stream unsubscribe", "runtime"),
            new("runtime watch add <expression>", "Add a variable watch", "runtime watch add", "runtime"),
            new("runtime watch remove <watchId>", "Remove a variable watch", "runtime watch remove", "runtime"),
            new("runtime watch list", "List active watches", "runtime watch list", "runtime"),
            new("runtime watch poll", "Poll all watches for current values", "runtime watch poll", "runtime"),
            new("runtime scenario run <path>", "Run a YAML scenario file", "runtime scenario run", "runtime"),
            new("runtime scenario list", "List scenario files", "runtime scenario list", "runtime"),
            new("runtime scenario validate <path>", "Validate a scenario file", "runtime scenario validate", "runtime")
        ];
    }

    public static List<CommandSpec> CreateInspectorCommands()
    {
        return
        [
            new("inspect [idx|path]", "Enter inspector root target (default: current focus path)", "inspect"),
            new("list", "Refresh and list inspector items at current depth", "list"),
            new("ls", "Alias for list", "ls"),
            new("enter <idx>", "Inspect component by index", "enter"),
            new("cd <idx>", "Alias for enter", "cd"),
            new("up", "Step up (fields -> components, components -> project)", "up"),
            new("..", "Alias for up", ".."),
            new(":i", "Alias for up", ":i"),
            new("set <field> <value...>", "Set selected component field in inspector", "set"),
            new("set <field> --search <query> [--scene|--project]", "Search and list ObjectReference candidates for indexed assignment", "set"),
            new("s <field> <value...>", "Alias for set", "s"),
            new("set <Component>.<field> <value...>", "Set a field directly from inspector root", "set"),
            new("edit <field> <value...>", "Edit serialized field value for selected component", "edit"),
            new("e <field> <value...>", "Alias for edit", "e"),
            new("toggle <component-index|field>", "Toggle component enabled state or bool field", "toggle"),
            new("t <component-index|field>", "Alias for toggle", "t"),
            new("component add <type>", "Add a component from catalog to inspected target", "component add"),
            new("component find <query>", "Find components on inspected target", "component find"),
            new("component duplicate <index|name>", "Duplicate a component on inspected target", "component duplicate"),
            new("component remove <index|name>", "Remove a component from inspected target", "component remove"),
            new("comp <add|remove> <...>", "Alias for component", "comp"),
            new("f <query>", "Fuzzy find in inspector context", "f"),
            new("ff <query>", "Alias for fuzzy find", "ff"),
            new("scroll [body|stream] <up|down> [count]", "Scroll inspector body or command stream", "scroll"),
            new("make --type <type> [--count <count>]", "Create typed object(s) under inspected target", "make"),
            new("mk <type> [count] [--name <name>|-n <name>]", "Create typed object(s) under inspected target", "mk"),
            new("remove|rm", "Remove inspected target object", "remove"),
            new("rename|rn <new-name>", "Rename inspected target object", "rename"),
            new("move|mv </path|..|/>", "Move inspected target under another parent path", "move")
        ];
    }
}
