# Changelog

## 3.20.5 - 2026-12-20
### Fixed
- The prompt and the Project, Hierarchy and Inspector TUI headers now read `unifocl` instead of the legacy `UnityCLI` label, so they are no longer confused with Unity's own CLI.

## 3.20.4 - 2026-12-19
### Fixed
- `/compile status` reports the last compile correctly after Unity reloads its scripts. It answered `succeeded: false` with empty times after every successful compile.
- `/diag compile-errors` reports "compilation in progress" while a compile is running, instead of a false failure for assemblies that are still being built.
- `/eval` in a GUI Editor no longer changes the project's compile state. A working snippet made `/compile status` report a broken project as compiled, and a broken snippet made `/compile status` and `/diag compile-errors` report a healthy project as failed. Run `/init` once to refresh the editor bridge.

## 3.20.3 - 2026-12-19
### Fixed
- `/build run`, `/build exec` and Addressables builds that block the Editor for more than about 28 seconds no longer report a timeout while the build goes on and succeeds. The Editor now answers the request before it starts the build.

## 3.20.2 - 2026-12-19
### Fixed
- `/build run` and `/build exec` no longer depend on an earlier project command having reached the editor. Sent first after the editor started or reloaded its scripts, a build could stay queued forever or crash the editor. Run `/init` once to refresh the editor bridge.

## 3.20.1 - 2026-12-19
### Fixed
- `/build run`, `/build exec` and `/build addressables` no longer end with "Cannot see if a key has been pressed" when there is no interactive console (MCP, `exec --agentic`, redirected stdin). They wait for the build and return its result.
- Without a console, the build monitor exits non-zero when the Editor stays unreachable for 30 seconds or loses track of the build, and says that the result is unknown.
- Without a console, `/build logs` prints the last 200 log lines and returns instead of following the log.
- Without a console, `/build scenes` reports that it needs an interactive terminal instead of failing with an unhandled error.
- Without a console, `/build run` no longer reads stdin for the ADB deploy question, so an APK is not deployed without an answer.

## 3.20.0 - 2026-12-18
### Added
- Releases include a self-contained Linux x64 build, and `scripts/install.sh` installs it to `~/.local/bin`.
- `/update` supports Linux x64.

### Fixed
- `/update` on macOS and Linux swaps the binary with an atomic rename, so a failed update leaves the installed version intact.
### Fixed
- `/asset create-script <name> <path>` works again: it creates the script at the given folder or `.cs` path and rejects invalid class names, existing files and paths outside `Assets`.
- `/build scenes set <json-array>` sets the build scene list instead of answering with the `/build scenes` usage line. Invalid JSON and missing scenes are reported as errors and change nothing.
- `--dry-run` on a build scene update shows the actual scene list diff. Run `/init` once to refresh the editor bridge.
### Fixed
- Detect a running Unity editor on Linux, so `/open` waits for its bridge instead of launching a second headless editor on the same project.
- Host-mode `/eval` finds the compiler bundled with Linux editors and with editors that ship a full .NET SDK.
- `/close`, exit and startup recovery no longer stop the Unity licensing client while Unity Hub or any editor is running.
### Fixed
- A passing `/test run` exits 0 in agentic and one-shot exec. Its `failed=0` summary was read as a failure, and `EditMode`/`PlayMode` as a wrong-mode error.
- `/test`, `/compile`, `/console`, `/playmode`, `/time`, `/profiler`, `/recorder`, `/timeline` and `/probuilder` without an open project now exit 2 (`E_MODE_INVALID`) instead of 0.
- `/test` commands that could not run (locked project, missing editor, timeout) now exit non-zero.
- Test names, `/eval` results and response JSON that contain the word "failed" no longer turn a successful command into an error.
- `/compile request` exits non-zero whenever it did not do what was asked: rejection, no daemon, a lost reply, and with `--wait` compile errors or a timeout. "rejected" is now used only when the editor refused the request.
- `/compile request` while a compile is already running reports that and exits 0, unless `--force` or `--wait` was given.
- `/compile request` in Host mode is rejected with a clear message. It was accepted before, but never ran and blocked every later request.
- A project command whose result is briefly unavailable during a domain reload is polled again instead of being reported as failed.

## 3.19.1 - 2026-11-23
### Fixed
- Dry-runs (`/mutate --dry-run`, hierarchy and inspector dry-runs, batch dry-runs, `/eval --dry-run`) no longer revert earlier daemon mutations and then save the reverted scene. Each dry-run now opens its own Undo group and reverts only that group (#223).
- Hierarchy create, remove and duplicate no longer fold earlier agent requests into their Undo group, so one Editor undo reverts one operation and a failed request rolls back only its own changes.

## 3.19.0 - 2026-10-31
### Added
- `recorder.sceneview` / `/recorder sceneview`: capture the Scene View camera to a PNG in Edit or Play mode, with optional `--width`/`--height` and `--frame <path|selection>` to fit an object (clipping foreground occluders) without moving the user's Scene View.

## 3.18.2 - 2026-10-24
### Fixed
- `/console dump --type warning` now returns `Debug.LogWarning` entries. The log-mode classifier used the wrong Unity flag bits, so script warnings (ScriptingWarning, bit 9) were reported as `log`. Exceptions, compile errors/warnings, asset-import errors/warnings and assertions are now classified correctly too.
- Multi-line quoted arguments in `exec` input (e.g. a multi-line `/eval '...'` snippet) are no longer split into separate commands at each newline. Newlines inside a `'...'` or `"..."` span stay part of the command.

## 3.18.1 - 2026-10-17
### Fixed
- Editor bridge now compiles on Unity 6.5+ (verified on 6000.5.2f1 and 6000.6.6f1), where `GetInstanceID`, `InstanceIDToObject`, `IsLoadingAssetPreview(int)` and the `SceneHandle`/`EntityId` int conversions are hard errors (CS0619). Object ids keep their int wire format via a new `DaemonObjectIds` helper: instance ids before 6.5, the low 32 bits of the `EntityId` from 6.5 on. Older Unity versions keep the original code paths.
- `unifocl init` now installs `DaemonDryRunFileIo.cs` and `Timeline/DaemonTimelineService.cs` into the embedded package. They were missing from the payload allowlist, so the profiler/recorder services failed to compile (CS0103 `DaemonDryRunFileIo`) and the Timeline commands never shipped.
- Existing installs that lack these files are now reported as needing re-initialization, so the CLI refreshes the embedded package on the next `/open` or `/init`.

## 3.18.0 - 2026-09-22
### Added
- Optional `probuilder` tool category for ProBuilder level geometry. Agents load it with
  `use_category('probuilder')`; humans use `/probuilder <shape|mesh|face|edge> ...`. Tools:
  `probuilder.shape.create` (12 primitives with bounding-box size, local position/rotation,
  center/bottom pivot, material, segments/steps, optional MeshCollider), `probuilder.mesh.info`
  (counts, bounds, per-face normal/center/direction), `probuilder.face.extrude`,
  `probuilder.face.move`, `probuilder.face.set_material`, `probuilder.face.flip_normals`,
  `probuilder.face.subdivide`, `probuilder.edge.bevel`, `probuilder.face.delete`,
  `probuilder.mesh.merge`, `probuilder.mesh.probuilderize`, and `probuilder.mesh.export`.
  Faces are selected by index or by world direction (`up`, `left`, ...), objects by hierarchy
  path. Every mutating tool supports dry-run previews.
- The tools compile into a separate `UniFocl.EditorBridge.ProBuilder` assembly gated on
  `com.unity.probuilder` 5.0+, so projects without ProBuilder are unaffected and simply do not
  see the category. `use_category('probuilder')` explains how to enable it when the package is
  missing. Re-run `/init` (or `/open`) after updating to install the new bridge files.

### Fixed
- A `dryRun` call to any `[UnifoclCommand]` custom tool reverted every earlier daemon mutation
  since the last user input in the editor, not just its own changes, and the scene-restore step
  then saved that reverted state. The editor only advances the Undo group on user input, so the
  group captured before the dry-run still held that earlier work. The dry-run now opens its own
  group first and reverts only that one. (The hierarchy, inspector and eval dry-runs share the
  old pattern and are tracked in #223.)
- Custom-tool failures (`/profiler`, `/recorder`, `/probuilder`, ...) were logged without a
  leading `error`, so `unifocl exec --agentic` reported them as `status: success`. They now
  surface as agentic errors.
- Agentic logs lost the brackets of any Spectre-escaped text (`[[`/`]]`), which turned JSON arrays
  in custom-tool results into unparseable fragments such as `"faces": ],`. Custom-tool results
  are also rendered without `\uXXXX` escapes for quotes and non-ASCII text.
- Custom-tool arguments now decode `\uXXXX` escapes, so string arguments containing non-ASCII
  text (e.g. Japanese GameObject names) reach `[UnifoclCommand]` methods intact. Array and
  object arguments are passed through as raw JSON instead of being truncated at the first comma,
  and a JSON `null` now counts as an omitted argument.

## 3.17.3 - 2026-09-20
### Fixed
- MCP `exec` no longer kills a command that outlives the 30-second budget. Killing the CLI
  mid-operation left the work it had dispatched running inside the Editor while the agent was
  told the operation failed, so the natural response — retrying — duplicated it. Every command
  is now detached on timeout and harvested by a later `exec` call, not just the five project
  lifecycle commands (`/open`, `/o`, `/new`, `/clone`, `/recent`). Non-lifecycle commands report
  `status: "running"` with `elapsedSeconds` and the in-flight command list; lifecycle commands
  keep reporting `status: "booting"`. (#221)
- While a detached run is in flight, every `exec` call now reports its progress instead of
  spawning a competing `unifocl` process against the same daemon. `/close` still aborts it.
  MCP `exec` calls are serialized so that invariant holds under concurrent tool calls — they
  already shared one session seed, one remembered project, and one pending-run slot.
- MCP command classification matched on a bare prefix, so `/opened-elsewhere` was read as
  `/open`. Triggers now have to be followed by end of input or whitespace.

### Added
- `get_agent_workflow_guide(section='long_running')` — what `booting` and `running` mean, how to
  poll a detached command, and why polling cannot duplicate the work.

## 3.17.2 - 2026-09-12
### Fixed
- `/diag compile-errors` no longer reports `✓ 0 error(s)` with `ok: true` while the
  project is in a broken compile state (#216). The command now cross-checks the
  event-captured compiler messages against `EditorUtility.scriptCompilationFailed`
  and diffs the assemblies `CompilationPipeline.GetAssemblies()` expects against
  the DLLs actually present in `Library/ScriptAssemblies`; expected-but-missing
  output is reported as a compile failure. When the project does not compile the
  response carries `ok: false` (failed exec status) plus new `compilationFailed`
  and `missingAssemblies` payload fields, and the CLI renders the failure with
  the captured or synthesized error messages.
- Debug artifact collection now preserves a diagnostic's content payload even
  when the daemon reports `ok: false` for it, so compile-error details from a
  broken project land in the artifact instead of being dropped.

## 3.17.1 - 2026-09-12
### Fixed
- Quote characters are no longer stripped from project-mode commands routed through exec/MCP: contextual alias normalization now rewrites command words in place instead of re-joining quote-stripped tokens, so quoted paths containing spaces (e.g. `asset remove "Assets/Asset Packs/Foo"`) reach the handler as a single argument (#213).
- `/asset remove` and `/asset rename` now refuse surplus arguments instead of silently operating on a truncated path — an unquoted path containing spaces produces a loud usage error rather than a wrong-target destructive operation (#213).
- `/eval` snippets are now extracted verbatim from the command (interior string literals, quotes and spaces preserved), support full statement bodies including `return`, auto-wrap bare expressions in `return (...);`, and strip one symmetric pair of outer quotes — making `/eval` usable over MCP for any snippet containing a string literal (#214).
- Profiler summary export, memory snapshot and recorder screenshot commands now skip their file writes during a dry-run instead of writing files the Undo sandbox cannot revert (fixes the UNIFOCL001 analyzer warnings).

## 3.17.0 - 2026-07-25
### Added

- **EditMode tests now run inside the attached editor.** With a project open, `test run editmode`
  and `test list` drive Unity's `TestRunnerApi` in the editor that already holds the project
  instead of launching a second Unity, so the project lock is never contended. Previously these
  commands could not succeed at all while a project was open — Unity refuses to open the same
  project twice, and every `/open` mode holds the lock.
- Test names and assemblies from `test list` are now read from the test tree when running
  in-editor, replacing the stdout-scraping heuristic that could report Unity banner lines
  (e.g. `Branch: 6000.4/staging`) as test cases.
- The editor bridge ships a new `UniFocl.EditorBridge.TestRunner` assembly, constrained to
  `UNITY_TESTS_FRAMEWORK`. Unity skips it when `com.unity.test-framework` is absent, and unifocl
  reports that explicitly rather than failing obscurely.

### Fixed

- The agentic log scanner no longer treats `failed` inside an identifier as a command failure.
  `test list` prints one line per test case, so names such as
  `Purchase_GrantFailure_ReturnsGrantFailed` (trailing fragment) or `Foo.FailedStateTests`
  (leading fragment) reported a successful listing as `status: error` with exit code 2. The match
  is now anchored to word boundaries on both sides. This classifier runs over every agentic exec,
  not just `test list`.
- Diagnostics for a failed subprocess run now search both output streams for Unity's fatal
  batchmode banner. Previously the first non-empty stream won outright, so any licensing noise on
  stderr suppressed the actual cause — which Unity writes to stdout.
- A failure reported by the editor without a message no longer falls through to a green
  zero-count summary.
- `DispatchTestJobAsync` reports cancellation as a structured error instead of throwing
  `OperationCanceledException` out of a method whose callers promise ExecV2 a structured result.

### Changed

- `test run editmode` / `test list` select their execution path automatically: in-editor when a
  daemon is answering for the project, subprocess otherwise. Both write the same NUnit v3 XML to
  `Logs/unifocl-test/`, so the structured output contract is unchanged.
- PlayMode continues to use the subprocess path and therefore still requires the project to be
  closed.
- Completion is signalled through `Temp/unifocl/test-results/<requestId>.json` rather than the
  daemon response, so a domain reload during a run cannot swallow the result — the same on-disk
  handoff `/compile` uses. Markers older than six hours are swept on the next job so they cannot
  accumulate one file per run.
- The editor-side `ICallbacks` implementation registers once per domain rather than once per run.
  Unity's `CallbacksHolder` appends without deduplicating, so the previous code left `RunFinished`
  firing once for every run ever started, and leaked a `TestRunnerApi` ScriptableObject each time.

### Documentation

- `docs/test-orchestration.md` documents both execution paths, and records that `/close` releases
  the project lock in host mode but not in bridge mode, where it detaches the session and leaves
  the GUI editor running.
### Fixed

- `test run` and `test list` no longer report a silent success when Unity never started. A run that
  produces no results file is now an error carrying Unity's exit code and the tail of its output,
  instead of a green `total=0 passed=0 failed=0` result.
- `test` commands detect a held Unity project lock (`Temp/UnityLockfile`) before launching and fail
  with a resolution hint. Unity refuses to open a project twice, so a run started while the project
  is open — including when opened by unifocl's own daemon — aborted before executing any test.
- A stale results XML from an earlier run can no longer be reported as the current run's result; the
  file is cleared first and only accepted if the run that started actually wrote it.
- Unity's stdout/stderr is persisted to `Logs/unifocl-test/unity-<platform>.log` and drained before
  the process handle is released, so fatal startup errors are no longer discarded.

### Changed

- `test run` returns `ok: false` whenever tests failed, matching the documented contract (previously
  a non-zero Unity exit code combined with zero parsed failures could report `ok: true`).
- Test history no longer records runs that produced no results file.

### Documentation

- `docs/test-orchestration.md` gains a **Unity Project Lock** section and corrects the multi-agent
  safety guidance: concurrent `test` runs against the same project path do not work, and the exit
  code table now matches the implementation.

## 3.16.1 - 2026-07-25
### Changed
- CI no longer uses Personal Access Tokens. The changelog aggregation step moved
  into `ci-release.yml` as a job so the version bump can be pushed with the
  built-in `GITHUB_TOKEN`, and the Homebrew tap push now uses a short-lived
  GitHub App installation token scoped to the tap repository.
- All GitHub Actions are pinned to full commit SHAs and kept current by
  Dependabot. Release creation uses the `gh` CLI instead of a third-party action.
- WinGet submission moved out of CI to a documented local command, removing the
  `public_repo`-scoped token from the repository. See `.github/RELEASING.md`.

### Removed
- `.github/workflows/changelog-aggregate.yml`, folded into `ci-release.yml`.

## 3.16.0 - 2026-05-10
### Added
- `/compile request --force` triggers a clean recompile by passing `RequestScriptCompilationOptions.CleanBuildCache` to Unity's compilation pipeline. Previously there was no way from the CLI to bust Unity's incremental cache.
- `/compile request --wait` blocks until the compile and any subsequent domain reload have fully settled. The CLI polls a result file the daemon writes to `Temp/unifocl/compile-results/{requestId}.json`, plus Unity's own `Temp/compiling.lock` and `Temp/domainreload.lock` markers, so completion is observable even when the daemon HTTP socket is torn down during the reload that follows a successful compile.
- `compile.request` exec op now accepts `forceRecompile` and `waitForDomainReload` arguments, so MCP/agentic callers get the same controls.
- `CompilationStateValidationService` rejects compile requests up front when the editor is already compiling, importing, in domain reload, or contains duplicate `.asmdef` names — replacing silent stalls with actionable errors.
- Compile-did-not-start watchdog: if `EditorApplication.isCompiling` does not flip true within 4 s of `RequestScriptCompilation`, the daemon writes an `outcome=indeterminate` result file with a diagnostic listing the likely causes (Auto Refresh disabled, no script changes, duplicate asmdefs, locks held).

### Fixed
- `/compile request` now calls `AssetDatabase.Refresh()` before `RequestScriptCompilation`, so newly copied `.cs` files are picked up reliably without depending on the OS-level window-grab. The window-grab is kept as a cosmetic, opt-in fallback.
- Editor bridge install manifest now ships `CompilationStateValidationService.cs` and `CompileResultPersistenceService.cs` so the new compile flow links cleanly when the bridge is materialized into a target project.
- Daemon no longer drops compile completion state on domain reload. Compile results are persisted to disk by `CompileResultPersistenceService` before the AppDomain is torn down, so a CLI that started before the reload can observe the result after the daemon comes back online.
- `compile-request` now propagates a per-request `requestId` end to end (CLI → daemon → result file), eliminating the previous shared-in-memory state field that could be trampled by overlapping callers.
- Domain-reload state is now tracked via Unity `SessionState`, so the daemon can distinguish "never compiled" from "compiled and just reloaded" after the AppDomain comes back.

### Background
Compile completion is now signalled through files on disk plus Unity's own lock-file markers rather than relying on the daemon HTTP socket, which can be torn down by the domain reload that follows a successful compile. Polling the on-disk markers lets the CLI observe completion across the reload boundary instead of seeing connection-refused at the moment the answer matters most.

## 3.15.1 - 2026-05-05
### Fixed
- MCP host no longer accumulates the entire `unifocl exec /open` subprocess stdout/stderr
  in RAM during long Unity boots. Output now streams to temp files and only the tail is
  loaded back when the boot completes, eliminating the multi-hundred-megabyte memory
  growth that could OOM the `dotnet` MCP host on cold-project opens.

## 3.15.0 - 2026-04-19
### Changed
- `/open` (and `/new`, `/clone`, `/recent`) no longer block on the 30-second MCP timeout when Unity takes minutes to boot. The process is now detached after 30 s and the agent receives a `"booting"` status it can poll — retrying the same `/open` returns progress until the daemon is ready, at which point the real result is returned automatically.

## 3.14.1 - 2026-04-10
### Fixed
- `/asset` slash commands (`/asset rename`, `/asset remove`, `/asset describe`) now route correctly instead of returning "unsupported route" — the routing condition was too narrow (only covered get/set/refresh).
- `asset rename <path> <new-name>` and `asset remove <path>` are now implemented as REPL commands; previously they appeared in the catalog but fell through with an unhelpful usage error.
- Removed `asset create` and `asset create-script` from both the slash and project command catalogs — they routed to nothing. Use `make --type <type>` instead.
- Stale session lock error now prints the exact `rm` command to clear the dead lock file, so agents don't need to hunt for the path manually.
- Documented double-quote path support in `asset get`, `asset set`, `asset rename`, `asset remove`, and `make --parent` usage strings — paths containing spaces must be wrapped in double quotes (e.g. `asset get "Assets/Asset Bundle/Foo.asset"`).
- Fixed `/close` + `/open` hang when Unity is backgrounded: the bridge listener restart after `/close` (detach) now uses `EditorApplication.update` instead of `EditorApplication.delayCall`, so it fires on the editor loop even without a Unity paint/focus tick.

## 3.14.0 - 2026-04-09
### Added
- `/open` and `/init` now detect missing unifocl `.gitignore` entries (`.unifocl/`, `.unifocl-runtime/`) in the Unity project.
  - Interactive sessions prompt the user once and remember the answer.
  - Agentic/MCP sessions receive a structured hint advising them to ask the user for consent before adding entries.
- New config key `setup.gitignore` (values: `auto` | `off` | `prompt`):
  - `auto` — silently add missing entries on every open/init.
  - `off` — never check.
  - `prompt` (default) — ask once interactively, then remember the answer.
  - Managed via `/config get|set|reset setup.gitignore`.

## 3.13.0 - 2026-04-08
### Added
- Release artifacts now publish SHA256 checksum manifests and GitHub build provenance attestations.
- Installers (`install.sh`, `install.ps1`) and `/update` now enforce checksum verification before install/update.
- Optional attestation verification via `gh attestation verify` is supported in installers and `/update`.

### Changed
- Added strict attestation mode via `UNIFOCL_REQUIRE_ATTESTATION=1` (fails if verification cannot be completed).
- `unifocl update` now has a quick startup path (like `--version`) and does not require full TUI boot.
- Python asset-describe runtime dependencies are now hash-locked through a requirements lock file.

## 3.12.0 - 2026-04-07
### Added
- `project.clone` ExecV2 operation (`PrivilegedExec`) — clones a Unity project to an isolated path, seeding the Library cache for fast startup. Agents blocked by `E_PROJECT_LOCKED` can now provision an isolated copy entirely via the MCP interface without needing the source-repo `agent-worktree.sh` script.
  - Args: `sourcePath` (required), `destPath` (required), `seedLibrary` (default: true)
  - Returns: `clonedPath`, `libraryCopied`, `totalBytesCopied`, plus a ready-to-use `/open` hint
  - Available as `/project clone <source> <dest> [--no-library]` in project and one-shot exec modes

### Fixed
- Multi-agent isolation: `exec /open` on a project already owned by another agentic session now returns `E_PROJECT_LOCKED` (exit 5) instead of silently sharing the same Unity daemon. The `E_PROJECT_LOCKED` hint now points to `project.clone` rather than the source-repo-only `agent-worktree.sh` script, making the recovery path actionable for published binary users.
- `project.clone` now works in boot mode (no open project) — the one-shot handler bypasses the project router gate and calls `ProjectCloneService` directly, so agents can clone immediately after a failed `/open`.
- `project.clone` guards against destination paths inside the source tree (prevents recursive copy loops) and wraps all file I/O in structured error handling (returns a `Failed` response instead of crashing on permission errors or long paths).
- Session-seed daemon-ownership enforcement is now skipped for plain one-shot CLI calls that do not supply `--session-seed` or `--agentic`, preventing false `E_PROJECT_LOCKED` blocks for non-agentic users.
- Agentic session snapshot lookup is now deterministic when multiple snapshots reference the same port — the most recently written snapshot wins, preventing the wrong session from being flagged as the owner.
- Agentic session snapshots are stored under `~/.unifocl-runtime/agentic/` (stable per-user location) rather than `<cwd>/.unifocl-runtime/agentic/`, so ownership checks are reliable regardless of the working directory from which the CLI is invoked.
- User-provided paths in `project.clone` output are Spectre markup-escaped, preventing rendering corruption when paths contain `[` or `]`.

## 3.11.0 - 2026-04-07
### Added
- `set_field` and `asset set` now support nested/complex serialized types (Generic non-array) via JSON object values — enables setting `UnityEvent`, struct fields, and other composite properties recursively.
- `asset.refresh` command — triggers `AssetDatabase.Refresh()` or targeted `ImportAsset()` to force reimport after external file writes.
- `timeline.marker.add` command — adds `SignalEmitter` markers to a TimelineAsset's marker track with optional `SignalAsset` assignment.
- `signalasset` type support in `asset.create` — creates `SignalAsset` files (`.signal`) via the Timeline package.

## 3.10.0 - 2026-04-07
### Added
- **Timeline command suite (lazy-loaded `timeline` category)**: 5 new commands for semantic Unity Timeline authoring — `timeline.track.add`, `timeline.clip.add`, `timeline.clip.ease`, `timeline.clip.preset`, `timeline.bind`. All Unity Timeline API access uses reflection so `com.unity.timeline` is not a hard compile dependency; commands return a descriptive error when the package is absent.
- **Semantic clip placement**: `timeline.clip.add` accepts a `placement` object with directives `start|end|after|with|at` so agents never need to compute absolute timestamps manually.
- **CSS easing**: `timeline.clip.ease` maps `linear|ease-in|ease-out|ease-in-out|step` to `AnimationCurve` for mix-in/mix-out blending.
- **Procedural motion presets**: `timeline.clip.preset` generates and caches `scale-in|scale-out|fade-in|fade-out|bounce-in` `AnimationClip` assets at `Assets/.unifocl/Presets/`; dry-run safe (skips asset creation and returns a preview).
- **PlayableDirector scene binding**: `timeline.bind` with automatic `Animator` component resolution for `AnimationTrack`s.
- **TUI support**: `/timeline track add`, `/timeline clip add|ease|preset`, and `/timeline bind` subcommands accessible from the interactive REPL.

## 3.9.0 - 2026-04-06
### Added
- **Changelog fragment system**: Agents and PRs now write `changelog.d/<name>.md` fragments instead of editing `CHANGELOG.md` or `CliVersion.cs` directly. After merge to `main`, the `changelog-aggregate` CI workflow collects all fragments, computes the highest bump level, updates `CliVersion.cs` and `CHANGELOG.md`, and pushes a release-ready commit — eliminating version conflicts across parallel branches.
- **`scripts/aggregate-changelog.sh`**: Standalone script to collect fragments, bump version, prepend changelog section, and optionally commit. Supports `--dry-run` and `--commit` flags. Works on macOS and Linux.
- **`.github/workflows/changelog-aggregate.yml`**: Post-merge automation triggered when `changelog.d/*.md` files land on `main`. Requires `RELEASE_PAT` secret (`contents: write` scope) to push the version bump commit that triggers the existing `ci-release.yml`.

## 3.8.10 - 2026-04-06

### Added
- **`/mutate add_component RectTransform` now upgrades plain Transform to RectTransform**: On a GameObject that has only a `Transform`, `add_component RectTransform` replaces it with a `RectTransform` — enabling UI layout work under a Canvas without needing to recreate the object. Attempting to add `RectTransform` to a GameObject that already has one returns a clear error instead of silently failing.

### Notes
- Adding `RectTransform` to an object that already has a `RectTransform` (e.g. a Canvas child) returns an error — use `/dump inspector` to check the component list first.
- The reverse (downgrade `RectTransform` → `Transform`) is not supported. Recreate the object outside the Canvas if needed.
- To create a new UI element inside a Canvas, use `/mutate create` with `type:"empty"` parented to the Canvas, then call `add_component RectTransform`.

## 3.8.9 - 2026-04-06

### Added
- **`/mutate set_field` now supports list/array fields**: Pass a JSON array string (e.g. `"[\"a\",\"b\"]"`) as the value for `SerializedPropertyType.Generic` (isArray) properties. Elements are assigned recursively, so `List<string>`, `List<int>`, and `List<ObjectReference>` all work.
- **`/dump inspector` emits array fields as JSON arrays**: Array/list properties are now rendered as JSON arrays rather than opaque strings. ObjectReference elements show full hierarchy paths (with optional `#ComponentType` suffix).

### Fixed
- **JSON array parsing rejects malformed input**: `ParseJsonArrayElements` now returns null on negative bracket depth, leading/double commas (`[,1]`, `[1,,2]`), and unclosed strings or unmatched brackets — preventing silent partial mutations.
- **JSON string unescaping is single-pass and correct**: `UnquoteJsonElement` was using a multi-pass `Replace()` chain that incorrectly turned `\\n` (JSON literal backslash + n) into a newline. Replaced with a single-pass loop that correctly handles `\b`, `\f`, `\uXXXX`, and all standard JSON escape sequences.
- **Null ObjectReference elements emit JSON `null`**: Array elements for null object references are now the literal `null` token rather than the quoted string `"null"`.

## 3.8.8 - 2026-04-06

### Fixed
- **`agent install claude` now writes `.mcp.json` instead of `mcpServers` in `.claude/settings.json`**: Claude Code reads project-level MCP servers from `.mcp.json` at the project root, not from `mcpServers` inside `.claude/settings.json`. The previous approach caused `claude mcp list` to show no servers and the agent to not see any MCP tools. `.mcp.json` should be committed; `.claude/settings.json` is now reserved for `permissions` only.
- **`FindAgentSetupRoot` detects `.mcp.json`-based installs**: The boot-prompt suppression logic (reverse traversal) now checks `.mcp.json` first when walking ancestor directories, with a legacy fallback to `.claude/settings.json` for older installs.

### Officialized
- Officialized `3.8.8` by closing the development cycle suffix.

## 3.8.7 - 2026-04-06

### Added
- **`unifocl --version` / `-v` early exit**: Prints the semver string and exits immediately without booting the TUI or logo.
- **`unifocl agent setup [path] [--dry-run]`**: One-command MCP onboarding. Auto-detects `claude` and `codex` on PATH and configures both. Defaults to CWD when no path is given. Available as an early-exit CLI command and via `exec "/agent setup"` in agentic sessions.
- **File-based Claude Code MCP install**: `agent install claude` now writes project-local files instead of calling `claude mcp add` (global). Merges `.claude/settings.json` (MCP server registration), `CLAUDE.md` (agent instructions, fenced block), `.claude/settings.local.json` (permission allows), and `.gitignore` — all idempotent, never overwrites content outside managed sections.
- **`AGENTS.md` merge for Codex**: `agent install codex` now also merges an `AGENTS.md` fenced section with Codex-appropriate tool names alongside the existing `codex mcp add` registration.
- **Agent setup boot prompt**: On TUI boot, if no unifocl MCP setup is found in the directory tree, a `SelectionPrompt` appears asking whether to configure now — with options for the current directory, a specified path, or skip. A second prompt selects Claude Code only, Codex only, or both.
- **Reverse traversal setup detection**: Mirrors git's `.git` lookup — walks up from CWD through ancestor directories to find `.claude/settings.json` with a unifocl `mcpServers` entry. Prevents the boot prompt from firing when running from a subdirectory of an already-configured project.
- **`AgentSetupTarget` enum**: `Both`, `Claude`, `Codex` — controls which agent tools are configured during setup; passed through all call sites including the interactive boot prompt.

### Officialized
- Officialized `3.8.7` by closing the development cycle suffix.

## 3.8.6 - 2026-04-05

### Fixed
- **Daemon runtime path fails on read-only file systems**: `Program.cs` previously hardcoded `<CWD>/.unifocl-runtime`, causing exit code 134 in container/MCP environments where CWD is `/`. Added `ResolveRuntimePath()` which tries the CWD-relative path first and falls back to `~/.unifocl-runtime` on `IOException`/`UnauthorizedAccessException`.

### Officialized
- Officialized `3.8.6` by closing the development cycle suffix.

## 3.8.5 - 2026-04-05

### Changed
- **csproj embedded resources via directory globs**: Replaced 60+ explicit `EmbeddedResource Include` entries in `unifocl.csproj` with three glob patterns (`EditorScripts/**/*.cs`, `RuntimeScripts/**/*.cs`, `SharedModels/**/*.cs`). New files added to those directories are now embedded automatically with the correct `Payload/…` logical name.

### Fixed
- **CA1416 platform warnings in `CliBootLogo.cs`**: Wrapped `Console.SetBufferSize` and `Console.SetWindowSize` calls in `OperatingSystem.IsWindows()` guards; both are Windows-only APIs.

### Officialized
- Officialized `3.8.5` by closing the development cycle suffix.

## 3.8.4 - 2026-04-05

### Fixed
- **`recorder.snapshot` play mode guard**: `ScreenCapture.CaptureScreenshot` is a no-op in Edit mode; the command now returns an explicit error instead of a false-positive success.
- **`recorder.start` / `recorder.stop` play mode guard**: Same false-positive fix — both commands require an active Play mode session and now reject calls made from Edit mode.
- **Human-friendly output for recorder/profiler commands in interactive TUI**: `DispatchCustomToolAsync` now unwraps the inner recorder JSON from the MCP transport envelope and displays the `message` field as a green/red log line instead of dumping the raw JSON. Agentic/exec surfaces are unaffected — they still receive the full structured JSON.

### Officialized
- Officialized `3.8.4` by closing the development cycle suffix.

## 3.8.3 - 2026-04-05

### Fixed
- **`/open` startup log noise**: Unity process stdout is now filtered to errors/exceptions/failures only during Host mode startup; informational boot lines (GfxDevice, Mono paths, domain-reload profiling, etc.) are suppressed.
- **`/open` TUI transition**: Console is cleared when project mode is successfully entered, eliminating startup log clutter before the project view renders.

### Added
- **`/open` success banner**: A green `open: project mode active` line is printed immediately before the project view renders, confirming successful entry into project mode.

### Officialized
- Officialized `3.8.3` by closing the development cycle suffix.

## 3.8.1 - 2026-04-05

### Fixed
- **Eliminate all nullable / compile warnings** across `src/unifocl.unity/` (40+ warnings resolved).
  - Initialized `MutationIntentEnvelope` fields in bridge models.
  - Added null guards and `?? string.Empty` coalescing for reflection-heavy Addressables, Recorder, and Runtime Bridge code.
  - Replaced obsolete `FindObjectsOfType<T>()` with `FindObjectsByType<T>(FindObjectsSortMode.None)`.
  - Suppressed unavoidable obsolete-API warnings (`AssemblyBuilder`, `GetScriptingDefineSymbolsForGroup`) with justifying comments.
  - Corrected nullable return types on `TryAccumulate`, `GetJobStatus`, profiler frame-data views, and eval compilation helpers.

### Changed
- **Zero-warning build policy**: Added compile-warning policy to `CLAUDE.md` and `AGENT.md` — all builds must produce 0 warnings; pre-existing warnings must be fixed in the same branch.

### Officialized
- Officialized `3.8.1` by closing the development cycle suffix.

## 3.8.0 - 2026-04-04

### Added
- **Runtime operations surface (Sprints 2–6)**: Complete the full runtime operations surface on top of the S1 transport and target foundation.
  - **S2 — Runtime Manifest + Discovery**: `runtime.manifest` (SafeRead) fetches the typed command manifest from the attached player, enabling schema validation and MCP category integration. Daemon `/runtime/manifest` endpoint, editor-side manifest caching.
  - **S3 — Query + Command Execution**: `runtime.query` (SafeRead) and `runtime.exec` (PrivilegedExec) dispatch typed commands to the attached player with schema validation. Daemon `/runtime/exec` endpoint bridges to `UnifoclRuntimeClient`.
  - **S4 — Durable Jobs + Fan-out**: `runtime.job.submit` (PrivilegedExec), `runtime.job.status` (SafeRead), `runtime.job.cancel` (SafeWrite), `runtime.job.list` (SafeRead). Editor-side job tracker with lifecycle states (pending/running/completed/failed/cancelled). Daemon endpoints `/runtime/job/*`.
  - **S5 — Streams + Watches**: `runtime.stream.subscribe`/`unsubscribe` (SafeWrite) for live event channels. `runtime.watch.add`/`remove`/`list` (SafeWrite) and `runtime.watch.poll` (SafeRead) for variable watch expressions with editor-side caching. Daemon endpoints `/runtime/stream/*` and `/runtime/watch/*`.
  - **S6 — Scenario Files**: `runtime.scenario.run` (PrivilegedExec), `runtime.scenario.list` (SafeRead), `runtime.scenario.validate` (SafeRead). YAML-based scripted repro flows with step-by-step execution, variable capture (`${name}` substitution), assertion syntax (`==`, `!=`, `exists()`), and `continue_on_failure` support. Files live in `.unifocl/scenarios/`.
  - **Full 6-layer coverage for all 20 new operations**: Daemon HTTP endpoints, ExecV2 risk registry, CLI catalog (root + project), ProjectViewService interactive handlers, RuntimeTargetService ExecV2 dispatch.
  - **New file**: `RuntimeScenarioService.cs` — lightweight YAML parser and step executor with assertion engine.
  - **Documentation**: Updated `docs/runtime-operations.md` and `docs/command-reference.md` with S2–S6 operations, CLI commands, and scenario file format. Roadmap marked complete.

## 3.7.0 - 2026-04-04

### Added
- **Runtime operations surface (Sprint 1)**: Control, query, and observe running Unity player instances through the same typed, risk-classified interface used for editor operations.
  - **Target management**: `runtime.target.list` (SafeRead), `runtime.attach` (SafeWrite), `runtime.status` (SafeRead), `runtime.detach` (SafeWrite) ExecV2 operations.
  - **Target addressing**: `<platform>:<name>` format (e.g., `editor:playmode`, `android:pixel-7`) with partial name matching and wildcard support.
  - **Transport layer**: Chunked JSON envelopes over Unity's `EditorConnection`/`PlayerConnection` APIs with 16 KB segments, correlation-based request/response matching, and UTF-8-safe chunking.
  - **Player-side runtime assembly**: New `UniFocl.Runtime` assembly (`src/unifocl.unity/RuntimeScripts/`) that compiles into player builds (no UnityEditor dependency).
  - **`[UnifoclRuntimeCommand]` attribute**: User-authored static methods marked with name, description, category, kind (Query/Command/Stream), and risk level (SafeRead/PrivilegedExec). Discovered automatically at player startup via reflection.
  - **Runtime manifest**: Player builds expose a typed JSON manifest with command names, kinds, risk levels, and JSON Schema for args/results. Powers schema validation, MCP tool generation, and agent autocompletion.
  - **Build-time mutation guard**: `UNIFOCL_RUNTIME_ALLOW_MUTATIONS` compile define gates non-SafeRead operations on player builds.
  - **Full execution surface coverage**: All 6 layers wired — daemon HTTP endpoints (L1), ExecV2 risk registry (L2), CLI catalog (L3), ProjectViewService interactive handler (L4), CliOneShotExecutionService slash dispatch (L5), PR checklist (L6).
  - **Documentation**: New `docs/runtime-operations.md` with architecture, target addressing, custom command authoring, transport protocol, and roadmap. Section 15 added to `docs/command-reference.md`. README feature pitch updated.

### Officialized
- Officialized `3.7.0` by closing the development cycle suffix.

## 3.6.0 - 2026-04-04

### Added
- **`asset get` / `asset set` commands**: Read and write serialized fields on ScriptableObjects and asset importers directly from CLI and MCP.
  - `asset get <path> [<field>]` — dumps all visible serialized fields (name, type, value) or reads a single named field. Returns structured JSON with `assetPath`, `isImporter`, and `fields[]`.
  - `asset set <path> <field> <value>` — writes a serialized field value; saves via `AssetDatabase.SaveAssets()` for `.asset` files or `AssetDatabase.ImportAsset(...ForceUpdate)` for media importers.
  - **Auto-routing**: dispatch selects `SerializedObject` target automatically — `AssetImporter.GetAtPath` for texture/audio/model/video/font assets, `LoadAssetAtPath<UnityEngine.Object>` for `.asset` (ScriptableObject) and other types.
  - **Supported field types**: `bool`, `int`, `float`, `string`, `Vector2/3/4`, `Color` (RGBA tuple or HTML hex), `Enum` (name or index). ObjectReference fields are not supported.
  - **ExecV2 operations**: `asset.get` (SafeRead) and `asset.set` (SafeWrite) with `assetPath`, optional `field`, and `value` args.
  - **MCP visibility**: entries in both `CreateRootCommands` (`/asset get`, `/asset set`) and `CreateProjectCommands` (`asset get`, `asset set`) so `list_commands(category='asset')` and `lookup_command('asset get')` return results.
  - **CLI exec dispatch**: `/asset get` / `/asset set` slash variants handled in `CliOneShotExecutionService` (same pattern as `/animator`); `asset get` / `asset set` no-slash variants handled in `ProjectViewService`.

### Officialized
- Officialized `3.6.0` by closing the development cycle suffix.

## 3.5.0 - 2026-04-04

### Added
- **Debug artifact system**: Tiered debug report collection (`/debug-artifact prep`, `/debug-artifact collect`) that snapshots project state into structured JSON for agents, CI, and issue-tracker integration.
  - **4 tiers**: T0 (environment), T1 (+logs/validation), T2 (+hierarchy/build/profiler summary), T3 (+detailed profiler/recorder/memory snapshot).
  - **Prep command** (PrivilegedExec): Clears console, starts profiler (T2+, deep for T3), starts recorder (T3). Returns next-step instructions.
  - **Collect command** (SafeRead): Snapshots current state, writes artifact JSON to `.unifocl-runtime/artifacts/`. Supports `ticketMeta` for issue-tracker pre-population.
  - **ExecV2 operations**: `debug-artifact.prep` and `debug-artifact.collect` with tier and ticketMeta args.
  - **JSON Schema**: `docs/schemas/debug-artifact.schema.json` defines the full artifact format.
  - **Agent workflow guide**: New `debug_artifact` section in `get_agent_workflow_guide` with prep→playmode→collect sequence and exec examples.
- **Interactive CLI handlers for runtime commands**: `/console`, `/profiler`, `/recorder`, `/playmode`, `/time scale`, and `/compile` commands are now fully executable in the interactive REPL and one-shot exec path (previously only available via MCP or listed in help without handlers).
  - `RuntimeCommandService` dispatches console/playmode/time/compile via `POST /project/command` and profiler/recorder via `POST /mcp/unifocl_project_command`.
- **MCP static tests**: 20+ new xUnit tests covering debug artifact registry, CLI catalog, workflow guide sections, and runtime command registration/risk levels.

### Officialized
- Officialized `3.5.0` by closing the development cycle suffix.

## 3.4.0 - 2026-04-04

### Added
- **`/playmode` command suite**: 5 commands for controlling Unity Editor Play Mode — `start`, `stop`, `pause`, `resume`, `step`. Supports full ExecV2 routing with PrivilegedExec (start/stop) and SafeWrite (pause/resume/step) risk levels. Uses `EditorApplication.isPlaying`, `isPaused`, and `Step()`.
- **`/console dump` and `/console tail` commands**: Read-only console log inspection commands (SafeRead). `dump` returns structured JSON with type/limit filters via the internal `LogEntries` API. `tail` returns the most recent 50 entries. Existing `/console clear` moved from "compile" to "console" category.
- **`/time scale <float>` command**: Set `Time.timeScale` to speed up or slow down execution (SafeWrite). Returns previous and current values.
- **`/recorder` command suite (lazy-loaded category)**: 5 commands using `[UnifoclCommand]` pattern for category-based discovery (`load_category('recorder')`). Requires `com.unity.recorder` package.
  - `recorder.start [--profile <name>]` — start capture under a specific profile (defaults to current; errors if none configured).
  - `recorder.stop` — stop active recording and flush output.
  - `recorder.status` — return state, active profile, and list of all configured profiles.
  - `recorder.config` — configure a profile's output path, frame rate, cap frame rate, and resolution.
  - `recorder.switch` — switch active profile by name (enables named, disables all others).

### Officialized
- Officialized `3.4.0` by closing the development cycle suffix.

## 3.3.0 - 2026-04-04

### Added
- **`/validate scripts` command**: Offline Roslyn compile check for project C# scripts without a running Unity editor. Generates a temporary `.csproj` referencing Unity managed DLLs, runs `dotnet build`, and returns structured `ValidateResult` diagnostics with CS#### error codes and file locations.
  - **Unity discovery**: Single-shot resolution chain — `UNIFOCL_UNITY_EDITOR_MANAGED_DIR` env var → exact project version match → any installed editor fallback.
  - **ExecV2 support**: Registered as `validate.scripts` (SafeRead) with dedicated `ExecOperationRouter` dispatch — accessible via MCP `exec` tool and structured ExecV2 API.
  - **Agent workflow hints updated**: New `script_workflow` section in `get_agent_workflow_guide`; `modes` section documents Host mode compilation limitation; mutate schema `mode_compatibility` warns about `add_component` requiring `/close + /open` for new scripts.
- **MCP tool unit tests**: 41 xUnit tests for `ListCommands`, `LookupCommand`, `GetAgentWorkflowGuide`, `GetMutateSchema`, `ValidateMutateBatch`, and `ExecCommandRegistry` operations.

### Officialized
- Officialized `3.3.0` by closing the development cycle suffix.

## 3.2.1 - 2026-04-04

### Added
- **`animation` command category**: 8 new commands for editing AnimatorController and AnimationClip assets, grouped under the `animation` category (`list_commands(category='animation')`).
  - **AnimatorController editing**: `animator param add`, `animator param remove`, `animator state add`, `animator transition add` — add/remove parameters, add states, and create transitions (including Any State transitions) in `.controller` assets.
  - **AnimationClip editing**: `clip config` (loop settings), `clip event add` (insert AnimationEvent at a time), `clip event clear` (remove all events), `clip curve clear` (remove all property curves) in `.anim` assets.
- **CLI and MCP exec routing**: All animation commands are callable via `/animator ...` and `/clip ...` slash-commands through the MCP `exec` tool, as bare project-mode commands, and as ExecV2 dot-notation operations (`animator.param.add`, `clip.config`, etc.).
- **Plugin docs updated**: `animation` category added to `ListCommands` category lists in Claude and Codex plugin `status.md` and `workflow.md` references.

### Officialized
- Officialized `3.2.1` by closing the development cycle suffix.

## 3.2.0 - 2026-04-04

### Added
- **`/tag` and `/layer` management commands**: Inspect and mutate Unity's `ProjectSettings/TagManager.asset` directly via CLI and ExecV2 agentic ops.
  - **CLI**: `/tag list|add <name>|remove <name>` and `/layer list|add <name> [--index <idx>]|rename <old> <new>|remove <name|index>` (with `ls`, `a`, `rm`, `rn` aliases).
  - **ExecV2**: `tag.list`, `tag.add`, `tag.remove`, `layer.list`, `layer.add`, `layer.rename`, `layer.remove`.
  - **Guards**: Built-in tags (Untagged, Respawn, Finish, EditorOnly, MainCamera, Player, GameController) are protected from removal; layers 0–7 are protected from rename/remove.
  - **Auto-slot**: `layer.add` without an index auto-finds the first empty user slot (8–31).
- **xUnit test project** (`src/unifocl.Tests`): Direct unit tests for `TagLayerCommandService` covering no-project guard, usage validation, alias routing, and no-daemon gate (26 tests, no Unity daemon required).

### Officialized
- Officialized `3.2.0` by closing the development cycle suffix.

## 3.1.0 - 2026-04-04

### Added
- **`asset.describe` composite command**: Two-phase local vision pipeline — Unity exports a thumbnail via `AssetPreview`, then a Python BLIP/CLIP model captions it locally. Agents receive a compact text description without burning multimodal vision tokens.
  - **Engines**: `blip` (default, open-ended captions via `Salesforce/blip-image-captioning-base`) and `clip` (zero-shot classification via `openai/clip-vit-base-patch32`).
  - **Dependencies**: `python3` (>= 3.10), `uv`, and auto-cached PyPI packages (`transformers`, `torch`, `Pillow`).
  - **Security hardening**: Model revisions pinned to exact commit SHAs; `local_files_only=True` on cached runs (zero network access after first download).
  - **Dry-run**: Reports asset existence, `uv`/`python3` availability, model cache status, and estimated download size.
- **Unity-side `export-thumbnail` action**: New `DaemonProjectService.AssetDescribe.cs` partial — exports asset previews as temporary PNGs via `AssetPreview.GetAssetPreview()` with async polling and non-readable texture blit fallback.

### Fixed
- **Compatcheck build failure on Unity 6**: `UnityTemplateLibcacheDir` path replacement now handles Unity 6's `Contents/Resources/Scripting/Managed` layout (was only matching `Contents/Managed`).

### Changed
- **Protocol bumped to v19**: New editor payload file requires `/init` re-run.

### Officialized
- Officialized `3.1.0` by closing the development cycle suffix.

## 3.0.1 - 2026-04-03

### Fixed
- **`mutate` mode compatibility docs corrected**: Removed incorrect Bridge-only restriction from `add_component` schema note and `mode_compatibility` field. All ops work in both Host and Bridge mode.
- **`compile request` / `compile status` descriptions clarified**: Catalog entries now note that these commands require Bridge mode (returns unsupported route in Host/batch mode).

### Changed
- **MCP tool reference docs updated** (claude-plugin, codex-plugin): Added `UnloadCategory`, `ReloadManifest` to tool lists; `UseCategory` now listed as the preferred single-step alternative to `GetCategories` + `LoadCategory`.
- **Workflow guide prefers `use_category`**: `get_agent_workflow_guide` and plugin docs updated to recommend `use_category(name)` as the single-step activation path over the two-step `get_categories` + `load_category` flow.
- **`ListCommands` docs updated**: Plugin references reflect the `category` parameter (replaces `scope`-only usage guidance).

### Officialized
- Officialized `3.0.1` by closing the development cycle suffix.

## 3.0.0 - 2026-04-03

### Breaking Changes
- **`list_commands` defaults to `category='core'`**: Previously returned all commands (~148). Now returns only core lifecycle commands (~29) by default. Use `category='all'` for the previous behavior.
- **`get_agent_workflow_guide` now requires `section` parameter for full output**: Default returns a lean `quick_start` summary (~200 tokens). Use `section='all'` for the previous full guide.
- **`CommandSpec` record gains a 4th parameter `Category`**: Code consuming `CommandSpec` may need updating.

### Added
- **Native `exec` MCP tool**: New `McpExecTools.Exec(commands[], project?, dryRun)` tool lets agents execute commands directly via MCP without constructing CLI strings, shell escaping, or ANSI stripping. Includes connection-scoped auto-session management.
- **Tiered workflow guide**: `get_agent_workflow_guide(section)` supports 7 sections (`quick_start`, `exec_flags`, `modes`, `mutate`, `categories`, `session`, `discovery`) plus `all` for backward compatibility. Default `quick_start` is ~200 tokens vs ~3KB previously.
- **`use_category` MCP tool**: Single-call category activation replaces the 3-step `get_categories` → `load_category` → use pattern. Returns available category names on error for self-correction.
- **Command categorization**: All commands classified into 14 categories (`core`, `setup`, `build`, `validate`, `diag`, `test`, `upm`, `addressable`, `asset`, `scene`, `compile`, `eval`, `profiling`, `prefab`). `list_commands` supports `category` parameter for filtered queries.
- **MCP smoke test harness**: `scripts/test-mcp.sh` — stdio-based JSON-RPC test script for verifying MCP tools without mcp.json configuration (14 tests).

### Officialized
- Officialized `3.0.0` by closing the development cycle suffix.

## 2.23.0 - 2026-04-02

### Added
- **`profiling` lazy-loaded category**: 28 new MCP tools for Unity Profiler capture, analysis, and live telemetry. Load via `load_category('profiling')`.
  - **Capture control**: `profiling.inspect`, `profiling.start_recording`, `profiling.stop_recording` — profiler state inspection and recording lifecycle.
  - **File I/O**: `profiling.save_profile` / `profiling.load_profile` (`.data` editor captures), `profiling.take_snapshot` (`.snap` memory snapshots), `profiling.binary_log_start` / `profiling.binary_log_stop` (`.raw` streaming).
  - **Frame analysis**: `profiling.frames` (CPU/GPU/FPS range stats with avg/p50/p95/max), `profiling.threads` (thread enumeration), `profiling.counters` (counter series extraction).
  - **Marker analysis**: `profiling.markers` (hotspot table by total/self time), `profiling.sample` (raw per-sample timing + callstacks), `profiling.gc_alloc` (GC allocation tracking).
  - **Comparison & CI**: `profiling.compare` (baseline vs candidate deltas), `profiling.budget_check` (pass/fail budget expressions), `profiling.export_summary`.
  - **Live telemetry**: `profiling.live_start` / `profiling.live_stop` (ProfilerRecorder), `profiling.recorders_list`, `profiling.frame_timing` (FrameTimingManager).
  - **Metadata**: `profiling.annotate_session` / `profiling.annotate_frame` (emit metadata into profiler stream).
  - **GPU capture**: `profiling.gpu_capture_begin` / `profiling.gpu_capture_end` (optional, RenderDoc/PIX).
- **MCP workflow guide**: `built_in_categories.profiling` section added to `get_agent_workflow_guide` for agent discoverability.
- **CLI command catalog**: 26 `/profiler` commands added to `list_commands` / `lookup_command` surface.

### Fixes
- **DaemonImportTimingStore**: resolved `Debug` ambiguity (`UnityEngine.Debug` vs `System.Diagnostics.Debug`) and qualified nested `ImportBatchEntry` type reference.
- **DaemonBuildReportService**: replaced obsolete `report.files` with `report.GetFiles()`.

### Protocol
- Bumped to `v18` (new `profiling` category editor scripts; run `/init` to deploy updated bridge payload).

### Officialized
- Officialized `2.23.0` by closing the development cycle suffix.

## 2.22.0 - 2026-04-02

### Added
- **Addressable ExecV2 routing**: Wired 13 addressable operations (`init`, `profile.list`, `profile.set`, `group.list`, `group.create`, `group.remove`, `entry.add`, `entry.remove`, `entry.rename`, `entry.label`, `bulk.add`, `bulk.label`, `analyze`) to ExecV2 structured dispatch via the `addressables-cli` daemon action.
- **UPM ExecV2 routing**: Wired `upm.list`, `upm.install`, and `upm.update` to ExecV2 structured dispatch alongside the existing `upm.remove`.
- **Build subcommand ExecV2 routing**: Wired `build.addressables`, `build.cancel`, and `build.targets` to ExecV2 structured dispatch. (`build.logs` skipped — uses direct HTTP, not project command routing.)
- **MCP command catalog parity**: Added catalog entries for `asset rename/remove/create/create-script`, `build scenes set`, `compile request/status`, `console clear`, `scene load/add/unload/remove`, and `hierarchy snapshot` to both root and project scopes in `CliCommandCatalog`, making them discoverable via MCP `list_commands`/`lookup_command`.

### Officialized
- Officialized `2.22.0` by closing the development cycle suffix.

## 2.21.4 - 2026-04-02

### Fixes
- **TUI flicker from full-screen clear**: `HierarchyTui`, `InspectorTuiRenderer`, `ProjectViewService`, and `BuildLogTailService` called `Console.Clear()` / `AnsiConsole.Clear()` on every render frame, causing a blank-screen flash between frames. Replaced with the ANSI sequence `ESC[H ESC[0J` (cursor home + clear to end of screen), which overwrites old content in place without a visible blank transition.

### Officialized
- Officialized `2.21.4` by closing the development cycle suffix.

## 2.21.3 - 2026-03-30

### Fixes
- **`agent install claude` wrong subcommand**: `mcp add @unifocl/claude-plugin` failed with "missing required argument 'commandOrUrl'" because `mcp add` requires `<name> <command> [args...]`. Fixed to use `claude mcp add unifocl -- unifocl --mcp-server`, with `--` required to prevent `--mcp-server` from being parsed as a flag for `mcp add`.

### Officialized
- Officialized `2.21.3` by closing the development cycle suffix.

## 2.21.2 - 2026-03-29

### Fixes
- **`/open` project lock bypass for already-running editor**: `/open` previously acquired an exclusive `open.lock` before attaching to a user's running Unity editor in Bridge mode, causing `E_PROJECT_LOCKED` errors even with no competing process. The lock guards concurrent Unity launches only; it is unnecessary when the daemon is already responsive. A lightweight `/ping` probe (2-second timeout) now runs before the lock; if the daemon responds, `/open` skips the lock and attaches directly.

### Officialized
- Officialized `2.21.2` by closing the development cycle suffix.

## 2.21.1 - 2026-03-29

### Added
- **Git-like command naming updates across modes**:
  - Hierarchy mode: added `go find <query>` and `go duplicate <idx> [name]`.
  - Project mode: added `asset find <query>` and `asset duplicate <idx|name> [new-path]`.
  - Inspector mode: added `component find <query>` and `component duplicate <index|name>`.
- **Project asset duplication**:
  - New daemon action `duplicate-asset` (Unity bridge mode) and host-mode fallback implementation.
  - Wired through project view command handling and mutation intent/dry-run pathways.
- **Inspector component duplication**:
  - New inspector mutation action `duplicate-component` with index assignment response.
  - Implemented via Unity editor copy/paste component utility path, with scene persistence handling.

### Changed
- **Exec operation naming normalization**:
  - Replaced `hierarchy find` / `hierarchy duplicate` with `go find` / `go duplicate` in structured operation routing.
- **Hierarchy search filters**:
  - `go find` supports optional `tag`, `layer`, and `component` filtering on Unity daemon snapshots.

### Docs
- Updated `README.md` command reference and dry-run section to include:
  - `go find`, `go duplicate`
  - `asset find`, `asset duplicate`
  - `component find`, `component duplicate`

### Protocol
- Bumped to `v17` — Unity bridge payload changes for project/inspector mutation handlers require re-running `/init`.

### Officialized
- Officialized `2.21.1` by closing the development cycle suffix.

## 2.21.0 - 2026-03-29

### Added
- **Addressables CLI Suite documentation**: README command tables now include the full `addressable` lifecycle/profile/group/entry/analyze/bulk command surface, including the new `bulk add` / `bulk label` operations and dry-run applicability.

### Fixes
- **Addressables default settings resolution (Unity compatibility)**: bridge-side Addressables command handlers no longer hard-fail when `AddressableAssetSettingsDefaultObject` is exposed under different namespace/assembly layouts. Resolution now supports both known namespace forms and a fallback assembly scan for Unity editor environments where reflection lookup shape differs.
- **`addressable bulk label --dry-run` behavior parity**: dry-run validation now mirrors runtime semantics by evaluating assets (not folders), skipping non-addressable matches, and reporting a count of addressable targets instead of failing immediately on the first non-addressable path.

### Protocol
- Bumped to `v16` — Addressables bridge handler updates require re-deploying editor payload scripts; re-run `/init` after upgrading.

### Officialized
- Officialized `2.21.0` by closing the development cycle suffix.

## 2.20.1 - 2026-03-29

### Fixes
- **`EditorDependencyInitializerService`**: register all 12 Unity editor payload files that were embedded in the CLI binary but never extracted during `/init`. The missing files were: all 6 `DaemonProjectService.*` partial class files (`AssetCreation`, `Build`, `DryRun`, `Prefab`, `Transaction`, `TypeQuery`), plus `DaemonBuildReportService`, `DaemonDiagService`, `DaemonImportTimingStore`, `DaemonValidateService`, and `DaemonDryRunAssetModificationProcessor`. The most visible symptom was `CS0246: The type or namespace name 'BuildRuntimeState' could not be found` on every fresh `/init` because `DaemonProjectService.Build.cs` (which defines `BuildRuntimeState`) was never written to the project package directory.
- **`DaemonImportTimingStore`**: remove unused `using System.Diagnostics` (caused `Debug` ambiguity with `UnityEngine.Debug`); qualify nested `ImportBatchEntry` as `DaemonImportTimingStore.ImportBatchEntry` when referenced from the sibling `UnifoclImportTimingCapture` class.
- **`DaemonBuildReportService`**: replace deprecated `BuildReport.files` with `BuildReport.GetFiles()`.

### Protocol
- Bumped to `v15` — corrected bridge payload now deploys all partial service files; re-run `/init` to pick up the fix.

### Officialized
- Officialized `2.20.1` by closing the development cycle suffix.

## 2.20.0 - 2026-03-29

### Added
- **`diag asset-size`** (`/diag asset-size`, ExecV2 `diag.asset-size`): scans all `Assets/` files via `AssetDatabase`, reports `FileInfo.Length` per asset sorted largest-first, with direct dependency counts via `GetDependencies`. Capped at 1 000 assets; dep queries capped at 500. Returns `{ totalAssets, totalSizeBytes, assets[{ path, sizeBytes, depCount }] }`.
- **`diag import-hotspots`** (`/diag import-hotspots`, ExecV2 `diag.import-hotspots`): reads the persistent import timing store (`Library/unifocl-import-timing.json`) and returns the top-50 most-frequently-re-imported assets by import count. Requires at least one asset import to have occurred while the daemon is running.
- **`test flaky-report`** (`/test flaky-report`, ExecV2 `test.flaky-report`): reads the persistent test-run history store (`.unifocl-runtime/test-history/<slug>.json`) and identifies tests with mixed Pass/Fail outcomes. Reports `flakyScore = min(passCount, failCount) / totalRuns`, sorted by score descending.

### Infrastructure
- **TestHistoryStore**: rolling 100-entry JSON store per project at `.unifocl-runtime/test-history/<slug>.json`. Slug derived from last two path segments, sanitised to `[a-z0-9_-]`. Thread-safe via per-file ConcurrentDictionary locks.
- **DaemonImportTimingStore** (`UnifoclImportTimingCapture`): `AssetPostprocessor` subclass that records every import batch (imported + moved assets, timestamp, asset count) to `Library/unifocl-import-timing.json`. Rolling 500-entry window.
- `TestCommandService.ExecRunAsync` and `HandleRunAsync` now append a full per-test-outcome record to `TestHistoryStore` after every run. `ParseAllTestOutcomes` parses all NUnit `<test-case>` nodes (not just failures) so flaky detection can observe both Pass→Fail and Fail→Pass transitions.

### Fixes
- **`unifocl.csproj`**: added missing `EmbeddedResource` entries for all Unity editor payload files introduced in sprints 2–5 (`DaemonBuildReportService`, `DaemonValidateService`, `DaemonDryRunAssetModificationProcessor`, all `DaemonProjectService.*` partials, `DaemonDiagService`, `DaemonImportTimingStore`). Without these entries the files were not included in the `/init` bridge payload — the most visible symptom being `CS0246: The type or namespace name 'BuildRuntimeState' could not be found` in Unity because `DaemonProjectService.Build.cs` (which defines `BuildRuntimeState`) was never deployed. All build, validate, prefab, and diag commands were silently broken after a fresh `/init` until this is fixed.

> **Action required**: re-run `/init` after updating to deploy the corrected bridge payload.

### Protocol
- Bumped to `v14` (new Unity editor payload files `DaemonImportTimingStore.cs`; run `/init` to deploy updated bridge scripts).

### Officialized
- Officialized `2.20.0` by closing the development cycle suffix.


## 2.19.0 - 2026-03-29

### Added
- **`/diag` command family**: five new read-only daemon-dispatched diagnostics for structural project introspection.
  - **`diag script-defines`**: reads `PlayerSettings.GetScriptingDefineSymbolsForGroup()` for 9 major build target groups and returns the define symbols per platform. Useful for auditing platform-specific define drift.
  - **`diag compile-errors`**: returns the error messages captured by the event-based compilation pipeline cache (`assemblyCompilationFinished`). Reports the assembly count from `CompilationPipeline.GetAssemblies()` and the list of error strings from the last compile pass.
  - **`diag assembly-graph`**: reads `CompilationPipeline.GetAssemblies()` and maps each assembly's direct `assemblyReferences` (asmdef-level dependencies, not all compiled `.dll` references). Output is an alphabetically sorted adjacency list.
  - **`diag scene-deps`**: calls `AssetDatabase.GetDependencies(scenePath, recursive: true)` for every enabled scene in `EditorBuildSettings.scenes`. Returns per-scene dependency count and the first 20 dependency paths.
  - **`diag prefab-deps`**: same as scene-deps but for all prefabs under `Assets/`, capped at 100 prefabs to avoid timeout on large projects.
- **ExecV2 `diag.*` operations**: all five registered as `SafeRead` — no approval gating required. Available via `POST /agent/exec` with operations `diag.script-defines`, `diag.compile-errors`, `diag.assembly-graph`, `diag.scene-deps`, `diag.prefab-deps`.
- **`DaemonProjectService.GetLastCompileErrors()`**: new internal static accessor exposing the event-cached compile error list to other daemon services in a thread-safe way.

### Daemon / Protocol
- Protocol bumped to `v13` — `DaemonDiagService` is a new editor-side script; users must re-run `/init` to install the updated bridge payload.

### Docs
- **`docs/project-diagnostics.md`** (new): full reference for all five `diag` subcommands covering output schemas, field descriptions, performance characteristics, and ExecV2 operation index.
- **README updated**: `/diag <sub>` added to slash-command table; `diag *` subcommands added to contextual-operations table; new Section 9 "Project Diagnostics" with usage examples and ExecV2 operation table.

### Officialized
- Officialized `2.19.0` by closing the development cycle suffix.


## 2.18.0 - 2026-03-29

### Added
- **`test` command family**: new `test list`, `test run editmode`, and `test run playmode` commands run Unity's test runner as a direct subprocess — no daemon or running editor required. Safe for CI, parallel agent sessions, and headless environments.
  - **`test list`**: invokes `-listTests` and returns a flat `[{ testName, assembly }]` array. Filters Unity log noise from stdout automatically.
  - **`test run editmode`**: invokes `-runTests -testPlatform EditMode`, parses the NUnit v3 XML result into a typed JSON envelope. Default timeout 600s. Entire process tree is killed on timeout or cancellation.
  - **`test run playmode`**: same as editmode but for PlayMode. Supports `--timeout` flag (default 1800s) to accommodate projects that require a player build before running tests.
- **`TestRunResult` output contract**: uniform JSON schema for all `test run` outcomes — `total`, `passed`, `failed`, `skipped`, `durationMs`, `artifactsPath`, and `failures[{ testName, message, stackTrace, durationMs }]`. Returns zero-count result instead of error when Unity crashes before writing XML.
- **ExecV2 `test.*` operations**: `test.list` registered as `SafeRead` (no approval gate); `test.run` registered as `PrivilegedExec` (approval required on first call). Both available via `POST /agent/exec`.
- **Test artifacts**: run results persisted to `<project>/Logs/unifocl-test/` as `test-results-editmode.xml` / `test-results-playmode.xml` for inspection and CI artifact upload.

### Docs
- **`docs/test-orchestration.md`**: full reference covering command syntax, ExecV2 request schemas, subprocess lifecycle, artifact layout, multi-agent safety, and exit-code behavior.
- **README updated**: `/test` added to slash-command table; `test list/run` added to contextual-operations table; new Section 8 "Test Orchestration" with usage examples and ExecV2 operation table updated with `test.list` / `test.run`.

### Officialized
- Officialized `2.18.0` by closing the development cycle suffix.


## 2.17.0 - 2026-03-29

### Added

**Project Validation — deeper checks**

- **`validate asmdef`**: parses every `.asmdef` file under `Assets/`, builds a dependency graph, and checks for three classes of problem: duplicate assembly names (VASD002), undefined references (VASD003), and circular dependencies via DFS (VASD004). No daemon required — runs against files on disk.
- **`validate asset-refs`**: scans `.unity`, `.prefab`, `.asset`, `.mat`, and `.controller` files for GUID-based cross-asset references and resolves each via `AssetDatabase`. Any GUID that does not map to a known asset path is reported as a broken reference (VAR001). Output is capped at 500 findings per run.
- **`validate addressables`**: checks whether the Addressables package is installed in `Packages/manifest.json`, then validates the presence of the settings asset, groups directory, and settings load. Exits cleanly with an informational message when Addressables is not in use (VADR000).

**Build Workflow**

- **`build snapshot-packages`**: reads `Packages/manifest.json` and writes a timestamped snapshot to `.unifocl-runtime/snapshots/packages-{yyyyMMdd-HHmmss}.json`. Useful as a pre-build baseline for rollback or audit. No daemon required.
- **`build preflight`**: orchestrates `validate scene-list` + `validate build-settings` + `validate packages` in sequence and reports a single aggregated pass/fail with total error and warning counts. Designed to run immediately before a build.
- **`build artifact-metadata`**: reads the captured build report (`Library/unifocl-last-build-report.json`) and returns artifact file paths, roles, sizes, output path, build target, and duration.
- **`build failure-classify`**: reads the captured build report and classifies each error message into one of five named categories — `CompileError` (Roslyn `CS\d{4}`), `LinkerError`, `MissingAsset`, `ScriptError`, or `Timeout`. Unclassified messages are omitted.
- **`build report`**: consolidated report that runs preflight and then reads artifact-metadata and failure-classify, rendering a summary table in one command.

**Infrastructure**

- **`DaemonBuildReportService`** + **`BuildReportCapture`**: a `IPostprocessBuildWithReport` hook fires automatically after every Unity build and persists the `BuildReport` to `Library/unifocl-last-build-report.json`. This file is the data source for all three post-build commands.
- **ExecV2**: eight new `SafeRead` operations registered — `validate.asmdef`, `validate.asset-refs`, `validate.addressables`, `build.snapshot-packages`, `build.preflight`, `build.artifact-metadata`, `build.failure-classify`, `build.report`. No approval gating required for any of them.

### Docs

- **README** updated with new `/validate` and `/build` subcommand tables and expanded Sections 7–8.
- **`docs/validate-build-workflow.md`** (new): full reference for all validate and build workflow commands, including diagnostic code tables, output schemas, and ExecV2 operation index.

## 2.16.0 - 2026-03-29

### Added
- **`MarkdownRenderer` service**: new static renderer (`Services/MarkdownRenderer.cs`) that converts markdown text to Spectre.Console markup lines emitted via the standard `Action<string> log` pipeline — no new NuGet dependencies.
  - **Block elements**: H1 (flanking `━━━` rule in brand color), H2 (leading `──` rule), H3 (bold text), fenced code blocks (Unicode box border with language label, dynamic terminal width), bullet lists (`● item`), ordered lists, blockquotes (`▎ text`), horizontal rules, paragraphs.
  - **Inline elements**: `` `inline code` `` (surface-background highlight), `**bold**`, `*italic*`.
  - **Syntax highlighting** for C#, JavaScript/TypeScript, JSON, and shell — keyword coloring (Info blue), strings (Success green), comments (TextMuted italic), JSON numbers/booleans (Warning orange).
  - **`CliLogService.AppendMarkdown`**: convenience wrapper for agentic accumulator call sites.
- **`CliTheme.SelectionHighlightStyle`**: new `Style` property (black text on brand `#ffb300` background) derived from the existing cursor constants. Applied to all `SelectionPrompt` / `MultiSelectionPrompt` instances so selected items render with the brand palette instead of Spectre's default blue.

### Fixed
- **`CliDryRunDiffService`**: `AppendUnifiedDiffToLog` now renders diff lines with per-line color — added lines in Success green, removed lines in Error red, hunk headers (`@@`) in Info blue, file headers (`+++`/`---`) in bold TextMuted. Removes the `[i]` prefix which was an invalid Spectre tag silently hitting the error fallback path.
- **`ValidateCommandService`**: `RenderResult` now uses `✓`/`✗` icons (replacing `PASS`/`FAIL` text), colors error/warning counts by severity, sorts diagnostics with errors first, adds per-diagnostic severity icons (`✗`, `⚠`, `i`), and inserts visual separators between validators in `/validate all` mode.
- **`BuildCommandService` `[blue]` tag**: replaced with `[#60a5fa]` (Info blue) in `MultiSelectionPrompt.InstructionsText` — `[blue]` is not in `ApplyMarkupPalette` and was rendering as the terminal's raw blue.

### Officialized
- **Officialized `2.16.0`** by closing the development cycle suffix.

## 2.15.0 - 2026-03-29

### Fixed
- **`/update` Windows binary lock**: the running `.exe` can no longer be replaced in-place on Windows. The command now uses one of two fully hands-free deferred paths — the user simply quits unifocl and the update applies automatically on exit.
  - **winget path** (preferred): probes `winget show` to retrieve the version available in winget, compares it with the latest GitHub release, and either queues a silent `winget upgrade` automatically (versions match) or presents a `SelectionPrompt` so the user can choose between the managed winget version and the newer GitHub binary.
  - **manual path** (fallback / user choice): downloads the GitHub release asset and spawns a hidden PowerShell script that waits for the current PID to exit, then copies the new binary over the old one. The binary is replaced in the same directory, so any existing PATH entry remains valid.
  - Non-interactive environments (`Console.IsInputRedirected`) skip the prompt and default to the manual/latest path.

### Added
- **Officialized `2.15.0`** by closing the development cycle suffix.

## 2.14.0 - 2026-03-29

### Added
- Officialized `2.14.0` by closing the development cycle suffix.
- **Partial-class refactor**: split 6 large service classes into 22 partial files — `ProjectLifecycleService` (6 partials), `DaemonProjectService` (6 partials), `InspectorModeService` (3 partials), `DaemonControlService` (3 partials), `ProjectViewService.Upm` (2 partials), `HierarchyTui` (2 partials). No behavioral changes; routing and fields remain in the main file per the `ProjectViewService` pattern.

## 2.13.0 - 2026-03-29

### Added
- **New agent integration installer command**: added `/agent install <codex|claude>` plus direct CLI support `unifocl agent install <codex|claude>` for one-step MCP/plugin bootstrap.
- **Codex integration package scaffold**: added `src/unifocl.codex-plugin/` with npm publish metadata, installer CLI (`unifocl-codex-plugin`), and workflow skill references.
- **`/validate` command family**: new root command (`/validate`, `/val`) with four sub-validators for project health checks. All validators return a uniform `ValidateResult` envelope with severity-tagged diagnostics.
  - **`validate scene-list`**: checks that all `EditorBuildSettings.scenes` paths exist on disk, flags disabled and empty-path entries.
  - **`validate missing-scripts`**: scans all loaded scenes and prefab assets for null `MonoBehaviour` components (missing script references).
  - **`validate packages`**: CLI-side only (no daemon required) — compares `Packages/manifest.json` against `packages-lock.json`, detects missing lock entries (VPK003), version mismatches (VPK004), and missing files (VPK001/VPK005).
  - **`validate build-settings`**: checks `PlayerSettings` sanity — bundle ID, product/company name, version format, active build target, enabled scene count, and scripting backend.
  - **`validate all`**: runs all validators sequentially.
- **ExecV2 `validate.*` operations**: `validate.scene-list`, `validate.missing-scripts`, `validate.packages`, `validate.build-settings` registered as `SafeRead` — no approval gating required.
- **`DaemonValidateService` (Unity Editor-side)**: handles `validate-scene-list`, `validate-missing-scripts`, and `validate-build-settings` actions dispatched through the project command bridge.
- **Shared `ValidateModels.cs`**: `ValidateDiagnostic` record (severity, errorCode, message, assetPath, objectPath, sceneContext, fixable) and `ValidateResult` envelope reused by all validators.
- **Smoke test suite** (`tests/suite-validate-foundation.json`): 7 cases covering packages diagnostics (VPK003, VPK004), usage/error messages, and daemon-required validator behavior.

### Docs
- **Plugin setup docs updated for CLI-first flow**: README now documents Codex + Claude support through `unifocl agent install ...` and marks manual npm/plugin management as optional fallback.

## 2.11.0 - 2026-03-29

### Fixed
- **Cross-process file lock for concurrent agentic opens**: `TryOpenProjectAsync` now acquires an exclusive `.unifocl/open.lock` before embedded package install and daemon startup. Concurrent agents that race for the same project receive `E_PROJECT_LOCKED` (exit code 5) with guidance to clone via `agent-worktree.sh provision --seed-library`.
- **"Another Unity instance" is now a recoverable startup failure**: the existing cleanup+retry path in `DaemonControlService` now handles the Unity project lock collision if it slips past the file lock.
- **Concurrent file-lock errors reclassified**: package.json "being used by another process" errors are reclassified from `E_UNITY_API` to `E_PROJECT_LOCKED` with the worktree clone hint.

### Added
- **`E_PROJECT_LOCKED` agentic error code**: new structured error (exit code 5) for concurrent project access, with actionable hint directing agents to worktree isolation.
- **Daemon session lifecycle guide in AGENT.md**: covers `--session-seed` rules, daemon reuse across exec calls, `E_PROJECT_LOCKED` handling, concurrent agent isolation, and lost daemon recovery.
- **Test suite writing guide in AGENT.md**: schema reference, step ordering, assert operators, predict mode, and runner invocation patterns.
- **Session-seed stability rules in agentic playbook**: deterministic seed derivation, mid-workflow rotation prohibition, dead daemon recovery sequence.

## 2.10.0 - 2026-03-29

### Refactor
- **Unified TypeCache-based type resolution across all modes**: project `mk`, hierarchy `mk`, and inspector `component add` now resolve types via daemon-side assembly scan (`AppDomain.GetAssemblies`) as the single source of truth, with static CLI catalogs demoted to offline intellisense fallbacks.
- **Project mode `mk` supports ScriptableObject asset instances**: `mk MyCustomSO` creates `.asset` files for any concrete `ScriptableObject` subclass discovered at runtime. Types not in the built-in catalog are passed through to the daemon for TypeCache resolution.
- **Hierarchy mode `mk` supports custom Component types**: `mk PlayerController` creates a GameObject with the resolved `Component` attached. The daemon scans all loaded assemblies for concrete `Component` subclasses.
- **Inspector `component add` passes unknown types to daemon**: types not in `InspectorComponentCatalog` are forwarded to the daemon for runtime resolution instead of being rejected.

### Added
- **Daemon `query-mk-types` endpoint**: returns all built-in asset types plus every concrete `ScriptableObject` subclass from the project's loaded assemblies.
- **Daemon `query-hierarchy-mk-types` endpoint**: returns built-in hierarchy object types plus every concrete `Component` subclass.
- **Daemon `query-component-types` endpoint**: returns all concrete `Component` subclasses for inspector intellisense.
- **Cached intellisense for all modes**: `CachedMkTypes`, `CachedHierarchyMkTypes`, and `CachedComponentTypes` are populated on project/hierarchy entry via fire-and-forget daemon queries, enabling tab-completion for custom project types.

## 2.9.0 - 2026-03-29

### Refactor
- **Sunset protobuf from CLI build**: removed `Unifocl.Shared` project reference from `unifocl.csproj` and the `using Unifocl.Contracts` import from `HierarchyTui.cs`. The `HierarchyMkType` proto enum is replaced by a CLI-local string catalog (`BuildMkTypeLookup`) using the same `Add(canonical, aliases...)` pattern as `ProjectMkCatalog`. All 30 mk types and their aliases are preserved verbatim; the `TryNormalizeMkType` return path now yields the canonical string directly.
- **Updated AGENT.md contract strategy**: replaced the "Contract Pipeline Strategy + Plugin Sync" rules (protobuf IDL + `sync-protobuf-unity-plugin.sh`) with the actual contract approach: plain C# records over JSON, TypeCache as the open-ended type discovery mechanism for custom mk types.

### Fixed
- **`mk AreaLight` created a `ReflectionProbe` instead of a light**: `arealight` was a fall-through case in `DaemonHierarchyService.CreateTypedObject` that silently routed to `CreateReflectionProbe`. It now calls `CreateLight(LightType.Rectangle, ...)` (Unity 6 name for area lights).

## 2.8.0 - 2026-03-28

### Added
- **`/eval` command for dynamic C# execution**: compile and execute arbitrary C# code in the Unity Editor context. Supports `--dry-run` (Undo sandbox), `--timeout` (CancellationToken), `--declarations` (custom types), and async `await` in user code. Registered as `eval.run` (PrivilegedExec) in the ExecV2 API.
- **Dual-compiler backend**: bridge mode (GUI editor) uses Unity's `AssemblyBuilder` with async `buildFinished` await; host mode (batchmode) shells out to Unity's bundled Roslyn `csc.dll` via `Process.Start`, avoiding the `AssemblyBuilder` deadlock where the batchmode main-thread loop does not pump Unity's internal update callbacks.
- **Durable mutation dispatch for eval**: eval now routes through the same submit/poll protocol as all other project-mutating commands, eliminating the main-thread deadlock that occurred when eval tried to return synchronously within a single HTTP round-trip.
- **Multi-tier result serialization**: primitives, enums, collections, dictionaries, `UnityEngine.Object`, `[Serializable]` types, and arbitrary objects are each serialized through the most appropriate strategy with depth-limited reflection (max 8 levels).

### Fixed
- **`AssemblyBuilder` deadlock in both host and bridge modes**: `buildFinished` fires on the main thread during Unity's update loop, but eval was blocking the main thread with synchronous `Task.Wait()`. Compilation is now fully async — bridge mode yields via `await`, host mode uses an out-of-process compiler.
- **Sync-over-async deadlock on user `await` expressions**: `await` inside eval code captured the `UnitySynchronizationContext`, posting continuations to the blocked main thread. The `SynchronizationContext` is now temporarily cleared before invoking user code.
- **Primitives and collections serialized as `"{}"`**: `int`, `int[]`, `List<T>`, and `Dictionary<K,V>` are `[Serializable]`, causing `JsonUtility.ToJson` to produce `"{}"`. Primitives and collections are now checked before the `[Serializable]` path and routed to the reflection walker.

### Tests
- **`suite-eval-command`**: 11-case integration test suite covering compilation errors, simple returns, void expressions, async/await, timeout cancellation, dry-run revert, custom declarations, Unity object serialization, numeric precision, collection serialization, and dictionary serialization.

## 2.7.1 - 2026-03-28

### Fixed
- **Stale Unity daemon causes silent test failures** (closes #145): `DaemonControlService` now calls `WarnIfProjectSourceStale()` when reusing an existing daemon, scanning `Assets/**/*.cs` for files newer than `StartedAtUtc` and emitting a yellow warning with a `/daemon restart` hint.

### Added
- **`run-testcases.sh --force-restart-daemon` flag**: before the suite starts, the runner checks the daemon lockfile for the target project and compares `startedAtUtc` against the newest `.cs` in the Unity source tree (`src/unifocl.unity/` by default, or `--unity-src <dir>`). Without the flag a `WARN:` message is printed; with the flag the stale daemon is killed and its lockfile removed so the suite starts with fresh compiled code.
- **`tests/test-stale-daemon-runner.sh`**: 9-case bash unit test covering all freshness-check branches (no lockfiles, fresh daemon, stale warn, force-restart, project mismatch, empty src dir).

## 2.7.0 - 2026-03-28

### Added
- **Prefab command surface** (`prefab create`, `prefab variant`, `prefab apply`, `prefab revert`, `prefab unpack`, `prefab unpack --completely`): full prefab lifecycle management from hierarchy and project modes.
- **ExecV2 prefab operations** (`prefab.create`, `prefab.apply`, `prefab.revert`, `prefab.unpack`, `prefab.variant`): agentic API bindings for all prefab commands with mutation intent support.
- **`suite-prefab-live.json` integration test suite**: 10-case end-to-end test against a live headless Unity daemon covering create, nested hierarchy, variant, apply, revert, unpack, and session lifecycle.

### Fixed
- **`mk EmptyChild` fails when cwd is scene root**: `DaemonHierarchyService.CreateTypedObject` returned null for EmptyChild when `parentTransform` was null (scene root), because `ResolveTargetTransform` passed null as fallback. Now falls through to scene-root creation, matching `mk Empty` behavior.

## 2.6.0 - 2026-03-27

### Added
- **`compile.request` / `compile.status` ExecV2 operations**: agents can trigger a script recompile and poll compilation state (running, succeeded, errors, timestamps) through the structured exec API without manual editor interaction.
- **`/compile/status` daemon HTTP endpoint**: direct GET endpoint on the daemon for lightweight compilation state polling.
- **Unity-side compilation tracking**: hooks into `CompilationPipeline` events to track compilation lifecycle (start, per-assembly errors, finish) and expose status via `DaemonProjectService`.

### Tests
- **`suite-compile-request-await`**: 8-case agentic test suite covering `/new` scaffold, `/init`, protocol version, `/open` session persistence, and mutate response field integrity (`assignedName`, `createdId`, `componentIndex`).

## 2.5.1 - 2026-03-27

### Fixed
- **Dry-run leaves scene dirty after UVC checkout**: a dry-run mutation was calling into the UVC/Plastic SCM checkout flow but not reverting it via `Undo.RevertAllDownToGroup`, leaving the scene in a locked dirty state that caused the immediately following real mutation to fail. The revert is now called unconditionally after every dry-run batch.

### Tests
- **`suite-dryrun-uvc-revert-v2`**: 5-case regression suite covering dry-run success, dry-run→real mutation (core regression), consecutive dry-runs, `set_field` dry-run→real, and hierarchy integrity after dry-run.

## 2.4.0 - 2026-03-26

### CI
- **WinGet publish job now runs on `windows-latest`**: `wingetcreate` is a Windows-only tool; the step was moved out of the `release` (ubuntu-latest) job into a dedicated `winget` job that depends on `release`.
- **`workflow_dispatch` trigger with `version` input**: allows manual republishing of Homebrew and WinGet for a given version (e.g. `2.4.0`) when publishing fails post-release. Binary build and GitHub Release creation are skipped on manual dispatch.

### Added
- **`reload_manifest` MCP tool**: force-reloads the tool manifest from disk even if already loaded. Call after Unity recompiles with new `[UnifoclCommand]` methods to pick up the updated tool list without restarting the MCP server.
- **`get_categories` hint**: when no project is open, `get_categories` now returns a `hint` field containing actionable instructions (`exec '/open <path>'` then call `get_categories` again), eliminating the silent `ManifestLoaded: false` dead end.
- **Workflow guide `custom_commands` section**: `get_agent_workflow_guide` now includes a `custom_commands` key documenting the full `get_categories` → `load_category` → call flow, the `reload_manifest` step after recompile, and the open-project prerequisite.
- **Workflow guide `command_discovery` section**: `get_agent_workflow_guide` now includes a `command_discovery` key documenting `list_commands` and `lookup_command` so agents discover built-in lifecycle commands without reading the README.

### Fixed
- **Global daemon registry fallback in `ForwardToUnityAsync`**: the MCP server now checks `~/.unifocl-runtime` when no daemon is found in `$CWD/.unifocl-runtime`, fixing custom tool calls when the MCP server is launched by an IDE/agent from an arbitrary working directory outside the project root.

## 2.3.1 - 2026-03-24

### Fixed
- **`/init` payload missing `UnifoclCommandAttribute.cs` and `DaemonCustomToolService.cs`**: both files were absent from the embedded resource list in `unifocl.csproj` and from the copy/freshness-check tables in `EditorDependencyInitializerService`, causing a CS0246 compile error (`UnifoclCommandAttribute` not found) in the deployed editor package. `/init` now correctly installs all custom-command runtime files.

### Added
- **macOS shell installer** (`scripts/install.sh`): one-line install via `curl -fsSL … | sh`. Detects Apple Silicon; directs Intel Mac users to Homebrew. Installs to `/usr/local/bin`, prompts for `sudo` only when needed.
- **Windows PowerShell installer** (`scripts/install.ps1`): one-line install via `iwr -useb … | iex`. Installs to `%LOCALAPPDATA%\unifocl\bin` and adds the directory to the user `PATH` automatically.
- Both installer scripts are uploaded as release assets on every GitHub Release.

### Migration
- **Protocol bumped v10 → v11** (editor payload changed). Re-run `/init` on every project to deploy the updated package containing `UnifoclCommandAttribute.cs` and `DaemonCustomToolService.cs`.

## 2.3.0 - 2026-03-23

### Added
- **Custom MCP commands via `[UnifoclCommand]`**: expose any static C# editor method as a live MCP tool by adding the attribute. Tools are reflected at compile time into a per-project manifest (`<projectRoot>/.local/unifocl-manifest.json`) and grouped by category. See [`docs/custom-commands.md`](docs/custom-commands.md).
- **Deferred MCP tool loading** (`get_categories` / `load_category` / `unload_category`): agents discover and load only the categories they need, keeping the default MCP schema lean and token-efficient.
- **Dry-run sandbox for custom tools**: every `[UnifoclCommand]` method automatically supports `dryRun`; the dispatcher wraps execution in an Undo group and reverts if dry-run is requested.
- **`UnifoclManifestGenerator`** (`[InitializeOnLoad]`): generates the tool manifest on every domain reload and on `compilationFinished`, eliminating the "two compiles needed" race.
- **`UnifoclCompilationService`**: global editor-side utility that combines OS-level Unity window activation (macOS `osascript`, Windows PowerShell `Shell.Application`, Linux `xdotool`/`wmctrl`) with `CompilationPipeline.RequestScriptCompilation()` for zero-touch, asset-pipeline-free recompilation.
- **`UnifoclEditorConfig`**: per-project JSON config (`<projectRoot>/.unifocl/editor-config.json`) with `allowWindowGrab` flag (default `true`). Set to `false` on headless CI runners to suppress window-activation attempts while keeping recompilation active.
- **UNIFOCL001 Roslyn analyzer**: compile-time warning when a `[UnifoclCommand]`-decorated method performs direct `System.IO` writes, guiding authors toward the dry-run-safe mutation path.
- Documentation: [`docs/editor-compilation.md`](docs/editor-compilation.md) covering the two-compiles race fix, `UnifoclCompilationService`, platform window-grab table, and CI/headless guidance.

## 2.1.0 - 2026-03-23

### Added
- Officialized `2.1.0` by closing the development cycle suffix.
- Added `/mutate` batch mutation command for agentic workflows:
  - accepts a JSON array of mutation ops; infers hierarchy vs. inspector context per-op without mode switching
  - hierarchy ops (`create`, `rename`, `remove`, `move`, `toggle_active`) route directly to `HierarchyDaemonClient`
  - inspector ops (`add_component`, `remove_component`, `set_field`, `toggle_field`, `toggle_component`) route directly to the `/inspect` HTTP endpoint
  - snapshot-based path resolver converts `/Canvas/Panel` style paths to node IDs without a prior `inspect` call
  - snapshot lazily loaded; invalidated automatically after structural mutations
  - supports `--dry-run` and `--continue-on-error` flags
- Added MCP discoverability tools in `UnifoclMcpServerMode`:
  - `GetMutateSchema` — complete op reference with field definitions, path format, and response shape; no `/help` calls needed
  - `ValidateMutateBatch` — validates a JSON batch and returns per-op diagnostics without executing
  - `GetAgentWorkflowGuide` — documents `--session-seed`, `--mode`, `--format`, and all exec flags for zero-friction agentic onboarding

## 1.5.0 - 2026-03-23

### Changed
- Officialized `1.5.0` by closing the development cycle suffix.
- Hardened daemon startup recovery for common Unity bootstrap failures:
  - retries startup after recoverable UPM socket permission errors and Unity licensing initialization failures
  - performs targeted runtime daemon/licensing client cleanup before retry
- Fixed malformed multiline one-shot dump behavior:
  - preserves structured `/dump` payload in `data` instead of collapsing to logs-only output
  - improves inspector dump fallback target path resolution
- Stabilized hierarchy parent targeting for `mk --parent`:
  - prefers exact path matches first
  - adds normalized path/name resolution tolerant of Unity auto-suffixed names (for example `Name (1)`)
  - returns explicit ambiguity errors instead of unsafe best-guess parenting
- Improved runtime environment robustness:
  - adds writable fallback locations for global payload staging when home-directory paths are unavailable
  - adds multiline one-shot command splitting/execution support

## 1.4.0 - 2026-03-22

### Changed
- Officialized `1.4.0` by closing the development cycle suffix.
- Added explicit parent targeting for hierarchy one-shot `mk` command:
  - supports `--parent <path|id>` and `-p <path|id>`
  - resolves parent by node id or hierarchy path (absolute or cwd-relative)
  - keeps `EmptyParent` semantics explicit and rejects conflicting `--parent` usage
- Improved hierarchy path resolution compatibility by allowing root-prefixed paths that include the scene root segment.

## 1.3.0 - 2026-03-22

### Changed
- Officialized `1.3.0` by closing the development cycle suffix.
- Hardened one-shot agentic hierarchy routing and command handling:
  - added one-shot `/hierarchy` route support
  - enabled hierarchy contextual commands in one-shot mode without interactive TUI fallback
- Fixed Unity bridge hierarchy create/parent sequencing to prevent root-scene parenting failures during UI object creation.
- Improved one-shot inspector mutation reliability:
  - normalized scene-root-prefixed hierarchy paths
  - added lenient resolution for Unity-suffixed object names (for example `Name (1)`)
  - enabled root-level `set <field> <value>` when field mapping is uniquely resolvable
- Clarified mutation transport separation with explicit policy via `UNIFOCL_PROJECT_MUTATION_TRANSPORT`:
  - default `http` for native unifocl workflows
  - optional `mcp` / `auto` for MCP-oriented workflows
- Updated `/init` and `/open` MCP setup behavior to be policy-driven:
  - native `http` policy skips Unity MCP package and host dependency enforcement
  - `mcp`/`auto` policies enforce Unity MCP package and host dependencies
- Updated the one-shot agentic playbook with current-state guidance, validated flow for steps 4-6, and residual caveats.
- Bumped bridge protocol to `v9`; projects should re-run `/init` to refresh embedded bridge payloads.

## 1.2.0 - 2026-03-22

### Changed
- Officialized `1.2.0` by advancing CLI minor version for automated release sequencing.
- Implemented `/update` as a platform-aware binary updater using GitHub Releases:
  - resolves latest release metadata from GitHub API
  - selects matching asset for current runtime target (`macOS arm64`, `Windows x64`)
  - downloads and extracts release archive, then installs/stages executable with platform-safe behavior
- Added CI/CD automation workflow:
  - runs build validation on pull requests targeting `main`
  - publishes release artifacts and GitHub Release on push to `main`
  - skips duplicate release attempts when tag already exists or when `DevCycle` is non-empty
- Added Homebrew tap automation in release pipeline:
  - updates `Formula/unifocl.rb` in `Kiankinakomochi/homebrew-unifocl`
  - rewrites release URL and SHA256 for the latest macOS arm64 artifact
  - commits and pushes formula update via `HOMEBREW_TAP_TOKEN`

## 1.1.0 - 2026-03-22

### Changed
- Officialized `1.1.0` by closing the development cycle suffix.
- Hardened agentic lifecycle behavior to prevent `/new` and `/open` hang scenarios:
  - `/new` now requires explicit Unity version in agentic mode and returns immediately after scaffold/init (no auto-`/open`).
  - `/open` now supports `--timeout <seconds>` with default daemon startup timeout set to 120 seconds.
  - Host-mode daemon startup readiness now uses bounded timeout windows instead of unbounded waits.
- Added agentic sandbox `/open` preflight guard with explicit elevated-rerun guidance and resolved absolute command hints.
- Improved agentic result classification so non-fatal Unity licensing messages are emitted as warnings instead of hard errors.
- Added best-effort Unity licensing client cleanup during `/close`, `/quit`, agentic `/quit`, and cancellation/exit teardown flows.

## 1.0.0 - 2026-03-22

### Changed
- First stable `1.0.0` release.
- Declares the CLI surface and agentic contract as production-ready for regular use.
- Continues using protocol `v8` for compatibility with existing integrations.

## 0.32.0 - 2026-03-22

### Changed
- Officialized `0.32.0` by closing the development cycle suffix.
- Added MCP host dependency preflight and install-assist flow for `uv` and `Python 3`:
  - probes and validates required host tools before bridge/package lifecycle steps
  - provides guided installer options and optional auto-install behavior (`UNIFOCL_AUTO_INSTALL_EXTERNAL_DEPS`)
  - blocks startup with explicit manual guidance when required OS package manager (`winget`/`homebrew`) and both runtime tools (`python`/`uv`) are unavailable
- Updated dependency installer options policy:
  - `uv` guidance now limits to `winget`, `homebrew`, or official curl installer command
  - `python` guidance now limits to `homebrew` or `uv`
  - installer option labels now include concrete command examples for copy/paste clarity
- Hardened Python post-install verification when installed via `uv` by validating installed interpreters through `uv python list` output parsing before PATH fallback probing.
- Updated README installation docs with dependency-resolution prerequisites and explicit Coplay.dev runtime dependency notes (`uv` + `python`, subject to future change).

## 0.31.0 - 2026-03-21

### Changed
- Officialized `0.31.0` by closing the development cycle suffix.
- Optimized project mutation durable polling latency by reducing initial poll interval and adding immediate first status checks for both HTTP and MCP mutation transports.
- Reworked project asset creation flow to prefer targeted imports over global refresh:
  - removed full `AssetDatabase.Refresh()` from `mk-script` creation path
  - batched `mk-asset` multi-create operations with `AssetDatabase.StartAssetEditing()` / `StopAssetEditing()` and `try/finally` safety
  - applied targeted `AssetDatabase.ImportAsset()` for known created paths before `AssetDatabase.SaveAssets()`
- Bumped bridge protocol to `v8`; projects must re-run `/init` to refresh embedded bridge payloads.

## 0.30.0 - 2026-03-21

### Changed
- Officialized `0.30.0` by closing the development cycle suffix.
- Removed `/upm install` transitive dependency hydration from manifest mutation flow and delegated transitive resolution responsibility to Unity Package Manager.
- Removed unused daemon `upm-install` (`Client.Add`) command path from Unity editor bridge project command routing.
- Added README warning about the Unity 6 package-signature invalid-report issue and fixed-editor-version guidance.

## 0.29.0 - 2026-03-21

### Changed
- Officialized `0.29.0` by closing the development cycle suffix.
- Added Unity Version Control-aware mutation safety for project filesystem mutations (`mk-script`, `rename-asset`, `remove-asset`) with support for:
  - `uvcs_all` mode (UVCS owns all mutation targets)
  - `uvcs_hybrid_gitignore` mode (ownership resolved from `.gitignore` rules per path)
- Added project VCS profile detection/setup flow:
  - auto-detect UVCS and Git markers
  - one-time interactive setup prompt on first mutation when unconfigured
  - persisted local setup state at `.unifocl/vcs-config.json`
- Extended mutation intent envelopes with additive VCS metadata (`flags.vcsMode`, `flags.vcsOwnedPaths`) and propagated ownership details into project mutation dispatch.
- Hardened project rollback persistence flow with VCS-aware preflight checks and moved transaction stash root to runtime-safe temp storage:
  - default: `<temp>/unifocl-stash/<project-hash>/...`
  - override: `UNIFOCL_PROJECT_STASH_ROOT`
- Extended project dry-run previews to include per-path ownership and checkout expectation hints.
- Added agentic early-return guard for unconfigured UVCS projects:
  - project mutation commands now return `E_VCS_SETUP_REQUIRED` with actionable hint
  - non-mutation agentic commands remain unaffected
- Classified `E_VCS_SETUP_REQUIRED` under validation-class exit code `2`.
- Hardened composer redraw stability so divider/prompt rendering is replaced deterministically (not appended) during typing and log traversal (`Ctrl+E/B/F`), preventing output drift.
- Reserved prompt/intellisense rows first in composer viewport allocation to keep the command prompt divider visible under constrained terminal heights.
- Applied viewport-aware clamp/omission behavior across project/recent/hierarchy/inspector TUI flows to avoid bleed-out when the terminal is resized smaller.
- Updated project focus navigation to reveal hidden rows while traversing long lists, with explicit visible-range and omitted-count summaries.
- Added hierarchy mode divider rendering consistency with composer prompt framing.
- Changed inspector interactive selection auto-entry to opt-in via `inspect --focus` / `inspect --interactive` flags.

## 0.28.0 - 2026-03-21

### Changed
- Officialized `0.28.0` by closing the development cycle suffix.
- Updated `/new` lifecycle to run deterministic bootstrap sequencing: `/new -> /init -> /open`.
- Refactored shared lifecycle initialization so `/new` and `/init` execute the same bridge/package bootstrap flow.
- Hardened `/init` MCP package provisioning to resolve scoped-registry and recursive transitive dependencies from package metadata.
- Added MCP dependency resolution validation and actionable elevated-permission guidance when metadata lookups are restricted.
- Synced resolved MCP transitive dependencies into local installed package manifests (`Packages/.../package.json` and `Library/PackageCache/.../package.json`) to prevent manifest desync with expected runtime references.
- Enforced `com.unity.modules.imageconversion` dependency floor during MCP bootstrap to keep `Texture2D.EncodeToPNG` compile compatibility in Unity runtime assemblies.
- Added explicit agentic escalation signaling (`E_ESCALATION_REQUIRED`, exit code `6`, and `meta.extra.requiresEscalation`) so automations and external agents can auto-rerun with elevated permissions.
- Updated `agent-worktree.sh init-smoke-agentic` to emit escalation-required diagnostics and deterministic non-zero exit when sandbox restrictions block required operations.

## 0.27.0 - 2026-03-20

### Changed
- Officialized `0.27.0` by closing the development cycle suffix.
- Suppressed TUI body rendering during agentic project-mode execution to keep non-interactive output deterministic.

## 0.27.0a1 - 2026-03-20

### Changed
- Started the `0.27.0` development cycle with `a1` suffix versioning after syncing `codex/agentic-upm-no-tui-output` with latest `main`.
- Suppressed TUI body rendering during agentic project-mode execution to keep non-interactive output deterministic.

## 0.26.0 - 2026-03-20

### Changed
- Officialized `0.26.0` by closing the development cycle suffix.
- Merged incoming `codex/agent-md-setup` setup flow updates and versioned them as the newer release.
- Upgraded `/init` MCP provisioning to execute Unity batch installation with status-file monitoring and recursive dependency installation checks.
- Kept `/init` manifest bootstrap enforcement for required MCP package references before running installer checks.

## 0.25.0 - 2026-03-19

### Changed
- Officialized `0.25.0` by closing the development cycle suffix.
- Added `/init` MCP bootstrap enforcement so Unity projects automatically receive `com.coplaydev.unity-mcp` (git target) when missing.
- Added `/init` install verification for MCP resolution:
  - verifies lockfile resolution from `Packages/packages-lock.json` when available
  - waits for post-init lockfile update window
  - falls back to daemon `upm-list` verification when attached to the same project
  - fails `/init` with actionable guidance when installation cannot be verified
- Fixed `HierarchyDaemonClient.ExecuteProjectCommandAsync` local variable shadowing to restore clean CLI compilation.
- Hardened `/init` MCP package installation by moving package install into a dedicated Unity batch process with explicit PID tracking, status-file progress updates, timeout handling, and deterministic teardown.
- Updated MCP install flow to support fallback Git target install and to recursively install missing dependencies by reading installed package `package.json` dependency entries.
- Updated smoke project scaffolding (`setup-smoke-project`) to include `com.unity.modules.imageconversion` by default so generated projects align with Unity Hub-style module availability required by MCP runtime screenshot helpers.

## 0.24.0 - 2026-03-11

### Changed
- Officialized `0.24.0` by closing the development cycle suffix.
- Updated agentic-mode persistence to store and restore deterministic session state by `sessionSeed` and to persist request lifecycle snapshots for status polling:
  - added session/request persistence models and a runtime-backed persistence service under `.unifocl-runtime/agentic/`
  - wired `--session-seed` through CLI `exec` parsing and one-shot execution metadata
  - `/agent/status` now returns tracked request state (running/success/error), timing metadata, and command context instead of a stateless placeholder payload
- Hardened top-level cancellation/shutdown handling in `Program.cs` with a reference-counted cancellation guard so signal/exit callbacks cannot cancel a disposed token source.
- Extended worktree orchestration with `setup-smoke-project` in `src/unifocl/scripts/agent-worktree.sh` to scaffold a minimal Unity project for agentic smoke tests, and documented setup flow updates in `README.md`.
- Implemented previously stub-routed root command coverage in lifecycle handling for `/help`, `/status`, `/doctor`, `/scan`, `/info`, `/logs`, `/examples`, `/update`, and `/install-hook`.
- Replaced generic unimplemented route messaging in interactive and one-shot command paths with explicit unsupported-route guidance.
- Expanded host/stub project bridge handling for `PROJECT_CMD` actions (`upm-list`, `build-targets`, `build-cancel`, and explicit Bridge-required responses for unsupported mutation/build actions).
- Implemented host-mode hierarchy daemon fallback:
  - filesystem-backed `Assets` snapshot and fuzzy-search endpoints
  - host-safe hierarchy command support (`mk`, `rm`, `rename`, `mv`, `toggle`)
  - path-boundary/mutation guardrails (Assets-root confinement, anti path-escape, and anti self-descendant move constraints)
- Updated README command documentation with newly implemented command explanations and host-mode hierarchy fallback behavior.

## 0.23.0 - 2026-03-11

### Changed
- Officialized `0.23.0` by closing the development cycle suffix.
- Hardened CLI cancellation management from top-level entrypoints through one-shot command dispatch by introducing root-token handling, cancellation-aware await boundaries, and explicit cancellation outcomes (`E_CANCELED`/exit `130`) for interrupted agentic executions.
- Hardened daemon/background task lifecycles to reduce zombie/orphan risk:
  - tracked and drained in-flight daemon request tasks during shutdown in CLI and Unity bridge daemons
  - added cancellation-aware HTTP request/response handling for daemon endpoints
  - replaced unbounded/fire-and-forget timeout flows with cancellable timeout sources tied to command completion
- Hardened external-process safety with bounded waits and kill-on-timeout behavior for Unity Hub module installation, git probe/clone operations, and ADB deploy operations.
- Hardened utility/service reliability around process handle lifetime and cancellation-aware dump/monitor behavior to prevent indefinite wait loops under daemon disconnect/cancellation scenarios.
- Added a README persistence-safety section documenting the shipped enterprise mutation contract:
  - transactional mutation intent envelope and daemon transaction coordinator routing
  - memory-layer idempotent serialized mutations with Undo rollback semantics
  - project-layer stash-based filesystem rollback with `.meta` coverage and AssetDatabase refresh
  - dry-run preview behavior and diff integration across CLI/TUI and `agentic.v1` responses

## 0.22.0 - 2026-03-11

### Changed
- Officialized `0.22.0` by closing the development cycle suffix.
- Refactored `ProjectViewService` into an orchestration-focused partial service split by concern (`FocusMode`, `FileOps`, `Upm`) while preserving behavior.
- Extracted dedicated project-view utility services for tree state/navigation, transcript retention, and `mk/make` argument parsing/parent resolution to reduce service complexity.

## 0.21.0 - 2026-03-11

### Changed
- Officialized `0.21.0` by closing the development cycle suffix.
- Refactored CLI bootstrap orchestration by extracting command catalog, boot logo rendering, command parsing, one-shot execution, dump handling, composer input/render pipeline, and IntelliSense (UPM/fuzzy/mk/component) into dedicated services.
- Refactored `ProjectViewService` toward orchestration-focused responsibility by moving payload records into model files and extracting reusable business logic into `ProjectViewServiceUtils`.

## 0.20.0 - 2026-03-11

### Changed
- Officialized `0.20.0` by closing the development cycle suffix.
- Fixed inspector focus-mode body rendering to pin inspector section headers (component header / field table header) while scrolling list contents.
- Fixed inspector focus-mode first-exit behavior after hierarchy-origin transitions so exiting selection mode with `F7` no longer collapses to prompt-only output.
- Fixed hierarchy-to-inspector transition flow to preserve the already-rendered inspector frame by removing transition-time console clear operations.

## 0.19.0 - 2026-03-11

### Changed
- Officialized `0.19.0` by closing the development cycle suffix.
- Hardened trackable progress rendering performance in project mode by reducing redraw cadence for high-frequency spinner/progress updates.
- Hardened build monitor progress rendering by suppressing redundant frame redraws when monitor output is unchanged, with periodic refresh fallback.

## 0.18.0 - 2026-03-11

### Changed
- Officialized `0.18.0` by closing the development cycle suffix.
- Added typed index-jump navigation across non-fuzzy interactive selectors:
  - hierarchy focus mode (`idx` jump to visible object index)
  - project focus mode (`idx` jump to visible entry index)
  - inspector focus mode (`idx` jump for component list and field list)
  - recent project selection mode (`idx` jump to entry)
  - UPM selection/action menus in project mode (`idx` jump to package/action)
- Updated keybind/help and focus-mode UI hints to document `idx` jump behavior in interactive selection flows.
- Added explicit field index rendering in inspector field-list focus view to make typed-jump targets visible.

## 0.17.0 - 2026-03-11

### Changed
- Officialized `0.17.0` by closing the development cycle suffix.
- Fixed interactive composer drift in slash-command typing flows (for example `/b`, `/bu`, `/bui`) by hardening frame redraw anchoring and viewport-constrained rendering.
- Normalized composer line output/newline handling for cross-platform terminal behavior (macOS/Windows) to prevent cursor-column drift during incremental redraw.
- Removed the extra `Input` heading row from composer rendering and added first-input boot-logo collapse so input/suggestion rows remain available in small terminals.

## 0.16.0 - 2026-03-11

### Changed
- Officialized `0.16.0` by closing the development cycle suffix.
- Added README guidance for local Unity compatcheck bootstrap via `./scripts/setup-compatcheck-local.sh`, including generated local artifacts and expected behavior.

## 0.15.0 - 2026-03-11

### Changed
- Officialized `0.15.0` by closing the development cycle suffix.
- Added mandatory worktree bootstrap steps to `AGENT.md` (branch from `main`, pull `origin/main`, init submodules, bump minor/start dev cycle, increment dev cycle on dev builds).
- Fixed inspector mutation error reporting to return actionable details from Bridge and daemon responses.
- Increased inspector mutation request timeout to avoid false failure logs when prefab/scene persistence takes longer.
- Fixed inspector mutation persistence flow to skip preview/unsaveable scenes so successful prefab mutations no longer fail on post-save exceptions.

## 0.14.0 - 2026-03-11

### Changed
- Officialized `0.14.0` by closing the development cycle suffix.
- Fixed Unity bridge detach/reopen lifecycle in editor GUI mode by auto-restarting the bridge listener after `/stop`, allowing `/open` reattach without restarting Unity.
- Fixed Unity bridge wait polling to stop immediately when Unity editor closes and continue with Host mode startup instead of waiting until timeout.
- Added Unity editor lifecycle teardown hooks to explicitly close bridge listener ports on editor quit and before assembly/domain reload, preventing stale zombie endpoints.

## 0.13.0a1 - 2026-03-11

### Changed
- Started the `0.13.0` development cycle with `a1` suffix versioning.
- Fixed project-mode prefab loading so loading `.prefab` assets (including focus mode selection) switches to Hierarchy mode like scene loading.
- Fixed prefab hierarchy snapshots to use loaded prefab contents explicitly (not active-scene roots), so prefab load works whether or not a scene is open.
- Fixed inspector target resolution in prefab context so component lists/fields resolve from current hierarchy roots (prefab or scene), not scene-only roots.
- Improved inspector empty-component diagnostics to explicitly report bridge failure mode, payload status, attached daemon port, hierarchy snapshot root, and target-path resolution outcome.
- Fixed persistence flow for loaded-prefab mutations by explicitly saving loaded prefab contents during mutation/preflight persistence and by preserving preflight save-before-clear ordering on scene load.
- Improved inspector mutation failure messaging to clearly distinguish Unity Bridge mode requirements vs Host/stub daemon mode.
- Bumped bridge protocol to `v7`; projects must re-run `/init` to refresh embedded bridge payload.

## 0.12.1 - 2026-03-11

### Changed
- Officialized `0.12.1` by closing the development cycle suffix.
- Updated composer IntelliSense Enter behavior to execute immediately when input already matches a catalog command trigger.
- Improved hierarchy fuzzy flow by enabling live fuzzy preview suggestions during `f`/`ff` input and ensuring command execution is not blocked by prompt suggestions.
- Added leaf-focused fuzzy suggestion styling across hierarchy/project/inspector results so parent path context is dimmed and the deepest segment is emphasized.

## 0.12.0 - 2026-03-10

### Changed
- Officialized `0.12.0` by closing the development cycle suffix.
- Added project-mode fuzzy `--type`/`-t` argument support (in addition to existing `t:<type>`) for type-scoped fuzzy queries.
- Refactored project mk catalog usage so fuzzy-type parsing/filtering and mk type extension resolution now share `ProjectMkCatalog` as the common source of truth.
- Added inspector ObjectReference search workflow via `set <field> --search <query> [--scene|--project]` and indexed assignment via `set <field> @<index>`.
- Added inspector reference search scope flags:
  - `--scene`: only search scene references
  - `--project`: only search project asset references
  - omitted flags search both scopes.
- Added bridge-side `find-reference` inspector action and ObjectReference assignment support for:
  - `scene:/...` and `scene:/...#Component`
  - `asset:Assets/...` and direct `Assets/...` asset path
  - `null` to clear reference fields.
- Enabled interactive focus-mode editing for inspector `ObjectReference` fields:
  - `Enter` on an `ObjectReference` field now opens a fuzzy reference picker.
  - Supports live query typing, Up/Down selection, Enter apply, Esc cancel, and `Tab` scope cycle (`scene` / `project` / `all`).
- Reworked inspector interactive `ObjectReference` fuzzy picker UI to render in the inspector stream pane (below the main TUI body).
- Hardened ObjectReference type restriction in bridge reference search by resolving expected reference types from serialized property metadata (`PPtr<...>`) when reflection cannot resolve the backing field.
- Reference suggestions for typed fields (for example animation controller references) are now filtered to compatible reference types instead of broad `UnityEngine.Object` matches.
- Styled the selected row in inspector ObjectReference fuzzy picker preview with theme cursor highlight colors and fixed bracket-cell markup escaping for reliable Spectre rendering.
- Bumped bridge protocol to `v6`; projects must re-run `/init` to refresh embedded bridge payload.

## 0.12.0a6 - 2026-03-10

### Changed
- Fixed inspector reference-picker preview markup rendering by escaping literal bracket cells (`[index]`, `[scope]`) and using valid Spectre markup tags for styled rows.

## 0.12.0a5 - 2026-03-10

### Changed
- Styled the selected row in inspector ObjectReference fuzzy picker preview with theme cursor highlight colors to improve visual focus and readability.

## 0.12.0a4 - 2026-03-10

### Changed
- Reworked inspector interactive `ObjectReference` fuzzy picker UI to render in the inspector stream pane (below the main TUI body), removing the in-body overlay for this flow.
- Hardened ObjectReference type restriction in bridge reference search by resolving expected reference types from serialized property metadata (`PPtr<...>`) when reflection cannot resolve the backing field.
- Reference suggestions for typed fields (for example animation controller references) are now filtered to compatible reference types instead of broad `UnityEngine.Object` matches.

## 0.12.0a3 - 2026-03-10

### Changed
- Enabled interactive focus-mode editing for inspector `ObjectReference` fields:
  - `Enter` on an `ObjectReference` field now opens a fuzzy reference picker instead of showing "interactive edit not available".
  - Supports live query typing, Up/Down selection, Enter apply, Esc cancel, and `Tab` scope cycle (`scene` / `project` / `all`).

## 0.12.0a2 - 2026-03-10

### Changed
- Added inspector ObjectReference search workflow via `set <field> --search <query> [--scene|--project]` and indexed assignment via `set <field> @<index>`.
- Added inspector reference search scope flags:
  - `--scene`: only search scene references
  - `--project`: only search project asset references
  - omitted flags search both scopes.
- Added bridge-side `find-reference` inspector action and ObjectReference assignment support for:
  - `scene:/...` and `scene:/...#Component`
  - `asset:Assets/...` and direct `Assets/...` asset path
  - `null` to clear reference fields.

## 0.11.0 - 2026-03-10

### Changed
- Officialized `0.11.0` by closing the development cycle suffix.
- Made command IntelliSense context-aware so invalid preconditions are no longer suggested (for example `/project`, `/hierarchy`, `/inspect`, `/build*`, `/upm*` before opening a project).

## 0.11.0a1 - 2026-03-09

### Changed
- Started the `0.11.0` development cycle with `a1` suffix versioning.

## 0.10.0a2 - 2026-03-09

### Changed
- Hardened inspector set/update logs to display the applied field value returned from Bridge refresh (including clamped results), instead of echoing raw user input.
- Bumped bridge protocol to `v5`; projects must re-run `/init` to refresh embedded bridge payload.

## 0.10.0a1 - 2026-03-09

### Changed
- Started the `0.10.0` development cycle with `a1` suffix versioning.
- Added inspector numeric sanity clamping in bridge-side field mutation:
  - `Integer` and `Float` assignments now respect serialized-field `[Range]` and `[Min]` attributes.
  - `Color` channel inputs are now clamped to `[0, 1]`.
  - Non-finite numeric inputs (NaN/Infinity) are now rejected for numeric/vector assignments.

## 0.9.0 - 2026-03-09

### Changed
- Officialized `0.9.0` by closing the development cycle suffix.
- Added inspector component-list workflow parity with project mode via `component add` / `component remove`, including fuzzy catalog IntelliSense and `DisallowMultipleComponent` guards in bridge mutations.
- Standardized focus-mode controls to `F7` as the sole toggle across project/hierarchy/inspector contexts and updated keybind labels/docs accordingly.
- Fixed inspector TUI resilience around focus-exit transitions:
  - preserve component-list rendering on first focus-mode exit
  - remove redundant focus on/off stream logs
  - cap inspector component IntelliSense to first 10 visible suggestions with overflow indicator
- Fixed prompt badge markup escaping so literal badges render correctly (`[inspect]`, `[safe]`) instead of leaking raw style tags.
- Bumped bridge protocol to `v4`; projects must re-run `/init` to refresh embedded bridge payload.

## 0.9.0a2 - 2026-03-09

### Changed
- Fixed inspector `comp` / `component` IntelliSense candidate duplication by enforcing unique component suggestion entries.
- Fixed inspector composer prompt badge markup escaping so literal badges render correctly (`[inspect]`, `[safe]`) instead of leaking raw style tags.

## 0.9.0a1 - 2026-03-09

### Changed
- Started the `0.9.0` development cycle with `a1` suffix versioning.
- Added inspector component-list workflow parity with project mode via `component add` / `component remove`, including fuzzy catalog IntelliSense and `DisallowMultipleComponent` guards in bridge mutations.

## 0.8.0 - 2026-03-09

### Changed
- Officialized `0.8.0` by closing the development cycle suffix.
- Added agentic one-shot execution entrypoint: `unifocl exec "<command>" --agentic [--format json|yaml]` with deterministic response envelopes and standardized exit codes.
- Added deterministic `/dump` command family (`/dump hierarchy|project|inspector`) with JSON/YAML serialization for LLM context snapshots.
- Added daemon-side agentic HTTP surface (`/agent/exec`, `/agent/capabilities`, `/agent/status`, `/agent/dump/{category}`) aligned to the new envelope contract.
- Integrated concurrent worktree orchestration into the agentic workflow:
  - agent-capability discovery and OpenAPI docs now cover agent endpoints and machine-format contracts.
  - README agentic guidance now cross-links isolated worktree provisioning + dynamic daemon startup scripts for parallel agents.

## 0.7.1 - 2026-03-09

### Changed
- Officialized `0.7.1` by closing the development cycle suffix.
- Added agent worktree orchestration scripts for bash and PowerShell.
- Consolidated lifecycle and milestone progress guidance directly into `README.md`.
- Replaced standalone lifecycle/milestone docs with GitHub Milestone tracking guidance in `README.md`.

## 0.7.1a2 - 2026-03-09

### Changed
- Merged agent lifecycle pipeline and operating-boundary documentation directly into `README.md`.
- Replaced local milestone-tracker doc references with GitHub Milestone tracking guidance in `README.md`.
- Removed standalone docs now superseded by README:
  - `AGENT_WORKTREE_LIFECYCLE.md`
  - `MILESTONE_WORKTREE_ISOLATION.md`

## 0.7.1a1 - 2026-03-09

### Added
- Added agent worktree orchestration scripts for bash and PowerShell:
  - `src/unifocl/scripts/agent-worktree.sh`
  - `src/unifocl/scripts/agent-worktree.ps1`

### Changed
- Added README guidance for isolated worktree provisioning, Library cache seeding, and dynamic daemon port startup.
- Started the `0.7.1` development cycle with `a1` suffix versioning.

## 0.7.0 - 2026-03-09

### Changed
- Officialized `0.7.0` by closing the development cycle suffix.
- Fixed project mk root-parent validation by accepting `Assets`/`Assets/` as valid creation parent paths in bridge validators.
- Relaxed project mk IntelliSense/fuzzy candidate gating so type suggestions appear reliably whenever project mode is active with an open project.
- Updated project mk fuzzy suggestion flow:
  - type-first suggestions without argument noise during initial selection
  - usage hints only after type selection/continued typing
  - full list of matching mk type candidates (no 10-line cap)
- Added project asset creation name-collision handling with `_x` style suffix increments (`_1`, `_2`, ...).
- Added project remove bulk range support: `remove <startIdx:endIdx>` (inclusive).
- Added trackable progress spinner for project asset creation and remove operations.
- Fixed mk fuzzy suggestion commit behavior so Enter prioritizes suggestion insertion during type-selection phase.

## 0.6.0 - 2026-03-09

### Changed
- Added typed project-mode asset creation workflow aligned with hierarchy `mk` ergonomics:
  - `make --type <type> [--count <count>] [--name <name>|-n <name>]`
  - `mk <type> [count] [--name <name>|-n <name>]`
- Added project mk type catalog and alias normalization for a broad Unity asset/file set (scene/prefab/script/asmdef/shader/material/animation/UI/render pipeline/addressables/localization/testing and related asset families).
- Added daemon-side `mk-asset` action for project mode to create typed assets and return created paths.
- Updated project command hints and command palette entries to advertise typed `mk` usage.

## 0.5.3 - 2026-03-09

### Changed
- Officialized `0.5.3` by closing the development cycle suffix.
- Fixed project-context empty-input routing so redraw requests execute `ProjectViewService` rendering instead of returning early from the router.
- Fixed project-mode rendering transition after hierarchy exit by forcing a project frame refresh when returning from `/hierarchy` without entering inspector mode.
- Applied the same redraw guard to hierarchy auto-enter return paths triggered by scene load transitions.

## 0.5.2 - 2026-03-09

### Changed
- Officialized `0.5.2` by closing the development cycle suffix.
- Refactored TUI progress visuals into a shared `TuiTrackableProgress` renderer for spinner and progress-bar output across build and project UPM flows.
- Added active progress feedback during `/recent` and `/init` execution, and scene loading (`load <scene>`) in project mode.

## 0.5.1 - 2026-03-09

### Changed
- Added `DaemonScenePersistenceService` as the shared save pipeline for Unity scene persistence operations.
- Added `DaemonSceneManager` to centralize active-scene resolution and scene load/activation transitions for editor bridge services.
- Hierarchy and inspector mutation flows now persist scenes through the shared persistence service.
- Project scene-load flow now runs a shared persistence preflight save path before scene switching.
- Embedded package payload generation now includes `DaemonSceneManager.cs` and `DaemonScenePersistenceService.cs` so `/init` installs compile-complete bridge sources.
- Bumped bridge protocol to `v3`; projects must re-run `/init` to refresh embedded bridge payload.

## 0.5.0 - 2026-03-09

### Patch Train
- `a1`: Hierarchy-to-inspector transition workflow.
- `a2`: Hierarchy interactive-selection transition reliability and expansion-state preservation.
- `a3`: Inspector transition rendering and bridge payload compatibility fixes.
- `a4`: Inspector `Esc` staged navigation and hierarchy-return flow.
- `a5`: Inspector focus-mode toggle on `F7` and serialized-value `edit` command support.
- `a6`: Interactive field edit workflow in inspector focus mode (vector and enum handling).
- `a7`: Interactive edit cursor visibility improvements in inspector field selection.
- `a8`: Inspector field-edit UX refinement (styled cursor marker, bool cycle edit, numeric keyboard input).
- `a9`: String overlay editing and focus-mode auto-scroll improvements for long inspector lists.
- `a10`: Selection-mode scroll stabilization for inspector focus navigation.
- `a11`: Vector/color component keyboard-entry fix for interactive numeric editing.
- `a12`: Inspector markup rendering fix for cursor/list rows with bracketed literals.
- `a13`: Inspector focus-mode jitter fix via ANSI escape-sequence key normalization.
- `a14`: Extended ANSI escape handling for arrow-key variants to prevent inspector focus flicker.
- `a15`: Persist hierarchy scene mutations immediately so hierarchy object edits survive Unity editor restarts.
- `a16`: Fix scene-save guard regression and persist inspector component mutations to survive editor restarts.

### Added
- Hierarchy mode now supports `inspect <idx|name>` and `ins <idx|name>` to jump from hierarchy selection to inspector mode.

### Changed
- Officialized `0.5.0` release by removing the development suffix from CLI version output.
- Hierarchy focus mode now distinguishes transition keys: `Tab` expands selected nodes, `Enter` transitions to inspector for the selected object.
- Entering hierarchy interactive selection no longer collapses previously expanded hierarchy nodes.
- Hierarchy-originated inspector transitions now pass through contextual routing reliably in hierarchy context.
- Keybind help text was updated to describe the new hierarchy focus `Tab` behavior.
- `inspect` now enters inspector focus TUI immediately after a successful transition so the inspector frame remains active.
- Inspector bridge request payloads now serialize in camelCase for Unity-side `JsonUtility` compatibility, enabling component and serialized-field retrieval.
- Inspector focus `Esc` navigation is now staged:
  - In component field inspection, `Esc` returns to the component list.
  - In component list, `Esc` returns to hierarchy mode.
- Added inspector `edit <field> <value...>` command (alias `e`) to update serialized component values using the same bridge-backed mutation flow as `set`.
- While inspecting a component, `F7` now toggles between interactive selection mode and command input (`F7` enters focus mode from command input and exits focus mode back to command input).
- In inspector component-field selection mode, pressing `Enter` now opens interactive field edit flow.
- Interactive field edit supports vectors (`Tab` switch component, `←/→` adjust value, `Enter` apply, `Esc` cancel).
- Interactive field edit supports enum dropdown-style option cycling (`Tab`/`←/→` cycle options, `Enter` apply, `Esc` cancel).
- Inspector field transport now includes enum option lists from Unity bridge so enum dropdown editing is populated with concrete choices.
- Inspector field editor now renders a dedicated edit cursor state:
  - shows an explicit `EDITING <field>` status row with current part index.
  - highlights the actively edited vector component within the value cell.
  - wraps currently selected enum option value to distinguish active edit target.
- Removed full-row selection highlight in inspector field/component lists and replaced it with styled cursor markers for clearer edit targeting.
- Added boolean interactive edit with enum-like controls (`Tab`/`←`/`→` cycle, `Enter` apply, `Esc` cancel).
- Added direct keyboard input flow for numeric fields (`int`/`float`) with local validation before apply.
- Added keyboard text editing for string fields with a dedicated overlay that shows the full current value and insertion cursor.
- Inspector focus mode now keeps highlighted component/field visible by auto-scrolling with `↑/↓` when list rows exceed available viewport height.
- Smoothed inspector selection-mode scrolling by removing placeholder row substitution during body viewport slicing and using margin-based offset updates to reduce jitter.
- Fixed vector/color interactive edit flow to accept direct numeric keyboard entry per component (including backspace/delete), with per-component validation before apply.
- Fixed inspector styled-row markup escaping issue by escaping bracketed literal cells (`[index]`, `[type]`) so color tags render correctly instead of printing raw tag text.
- Normalized ANSI escape-sequence input parsing for arrow keys/back-tab in keyboard focus loops to prevent `Esc` mis-detection and resultant inspector/general TUI flicker during scrolling.
- Added generic CSI sequence mapping (`ESC [ ... A/B/C/D/Z`) and unknown-sequence suppression so terminals emitting extended arrow variants no longer trigger unintended `Esc` transitions.
- Hierarchy mutations (`mk`, `toggle`, `rename`, `rm`, `mv`) now persist by saving affected scenes after mutation instead of only marking dirty.
- Removed path-based save guard from hierarchy persistence (`SaveScene` is now attempted for valid scenes regardless of `scene.path`) and added warning logs on failed save attempts.
- Inspector component/field mutations now also persist scene changes immediately (`toggle-component`, `toggle-field`, `set-field`).

## 0.4.1 - 2026-03-09

### Patch Train
- `a2`: Protobuf-contract integration pass for hierarchy `mk` command typing and validation.

### Added
- Added `HierarchyMkType` enum to protobuf contracts (`external/unifocl-protobuf/contracts/hierarchy.proto`) as the shared source of truth for hierarchy create types.

### Changed
- Hierarchy `mk` / `make` command parsing now validates type tokens against protobuf-generated contract enum values.
- Hierarchy `mk` / `make` now normalize accepted aliases and send canonical contract type names to the daemon bridge.

## 0.4.0 - 2026-03-09

### Patch Train
- `a1`: Incremental development pass for hierarchy/inspector command completeness and typed object creation.

### Added
- Hierarchy mode now supports `make --type <type> [--count <count>]` and `mk <type> [count]`.
- Inspector mode now supports typed creation via `make`/`mk`.
- Typed `mk` object creation support for UI, 3D primitives, lights, 2D objects, camera/audio, and empty structural objects.
- `mk` suggestions and fuzzy matching now include common typed creation shortcuts directly in hierarchy IntelliSense.

### Changed
- Unified hierarchy command payload to carry typed create parameters (`type`, `count`) across CLI and Unity bridge.
- Inspector command metadata now documents typed `make`/`mk` forms.
- Standardized changelog file casing to `CHANGELOG.md` for GitHub tooling compatibility.

## 0.3.2a6 - 2026-03-09

### Changed
- Adopted development incremental versioning with `aX` suffixes (current CLI version: `0.3.2a6`).
- Added AGENT build/versioning rule requiring `aX` increments for development builds.
- Added automatic Bridge restart + one-time retry for UPM install/remove/update when project command times out but daemon ping remains healthy.
- Added post-timeout state verification for `upm update` to avoid false negatives when Unity applied the update but response completion timed out.
- Added runtime-restart detection during UPM project commands to stop waiting full timeout when Unity domain reload interrupts the in-flight response.
- Added daemon project-command status endpoint with runtime step telemetry and requestId tracking, and updated UPM transport to use status polling for early completion/failure detection instead of waiting full timeout.
- Fixed daemon startup regression by removing non-main-thread `EditorApplication.isUpdating/isCompiling` access and switching status reporting to main-thread-cached flags.

## 0.3.1 - 2026-03-08

### Added
- Hierarchy mode now provides in-prompt IntelliSense with command signatures, argument usage, and descriptions.
- Hierarchy mode prompt now supports suggestion navigation and insertion (`↑/↓` + `Enter`) plus `Esc` dismissal behavior.

### Changed
- Project composer IntelliSense now uses inspector-specific command suggestions while in inspector context.
- Inspector command suggestions now include context-specific command usage and explanations rather than only project-wide command listings.

## 0.3.0 - 2026-03-06

### Added
- New `/build` command suite and aliases:
  - `/build run [target] [--dev] [--debug] [--clean] [--path <output-path>]`
  - `/build exec <Method>`
  - `/build scenes`
  - `/build addressables [--clean] [--update]`
  - `/build cancel`
  - `/build targets`
  - `/build logs`
  - Aliases: `/b`, `/bx`, `/ba`
- Interactive build-target selection when target is omitted.
- Target install-then-build flow for missing modules.
- Build target caching (refresh on explicit install flow).
- In-terminal live build monitor with pinned status/log header.
- Restartable build log tail and cancelled-build log snapshot view.
- Build diagnostics expansion:
  - heartbeat and stall hints
  - last diagnostic / last exception reporting
  - log file path shown in monitor and summary

### Changed
- Build cancellation now performs daemon teardown and returns to Project mode after keypress.
- Build output routing now supports explicit `--path`.
- Default build outputs are isolated in timestamped folders to avoid artifact collisions.
- Main-thread dispatch safety improved for build execution and daemon stop paths.
- Added spinner/status UX for heavy build-related steps.

### Fixed
- Resolved Unity main-thread violation during daemon stop (`EditorApplication.Exit` off main thread).
- Improved resilience for detach/reattach with ongoing builds.
