# Test Orchestration

unifocl runs Unity's built-in test runner one of two ways, chosen automatically:

- **In the attached editor** when a project is open — EditMode only, no second Unity, no lock conflict.
- **Through the official Unity CLI** (`unity test`) when nothing is attached — EditMode and PlayMode, suitable for CI or any headless environment.

Both produce the same NUnit v3 XML and the same structured output. See [Execution Model](#execution-model).

---

## Commands

### `test list`

Lists all available EditMode tests in the project.

```
/test list
unifocl exec "test list" --agentic --format json --project <path>
```

**Output:**

```json
[
  { "testName": "MyTests.MathTests.AdditionWorks", "assembly": "MyTests" },
  { "testName": "MyTests.MathTests.SubtractionWorks", "assembly": "MyTests" }
]
```

- Names and assemblies come from the Test Framework's test tree inside an Editor. PlayMode tests are not listed.
- With no Editor open, unifocl opens the project in a batchmode Editor, lists the tests and closes that Editor again. See [Listing with the Editor closed](#listing-with-the-editor-closed).

---

### `test run editmode`

Runs all EditMode tests and returns a structured result.

```
/test run editmode [--timeout <seconds>]
unifocl exec "test run editmode" --agentic --format json --project <path>
unifocl exec "test run editmode --timeout 300" --agentic --format json --project <path>
```

**Flags:**

| Flag | Default | Description |
| --- | --- | --- |
| `--timeout <seconds>` | `600` | Hard kill timeout. The Unity CLI stops the Editor when it is exceeded, which can take about 15 more seconds. |

**Output:**

```json
{
  "total": 42,
  "passed": 40,
  "failed": 2,
  "skipped": 0,
  "durationMs": 8340.5,
  "artifactsPath": "<project>/Logs/unifocl-test",
  "failures": [
    {
      "testName": "MyTests.SomeTest.FailingCase",
      "message": "Expected 1 but was 2.",
      "stackTrace": "at MyTests.SomeTest.FailingCase () [0x00001] in <...>:0",
      "durationMs": 12.3
    }
  ]
}
```

---

### `test run playmode`

Runs all PlayMode tests. PlayMode may trigger a player build before running, which can significantly extend the runtime — set `--timeout` accordingly.

```
/test run playmode [--timeout <seconds>]
unifocl exec "test run playmode" --agentic --format json --project <path>
unifocl exec "test run playmode --timeout 3600" --agentic --format json --project <path>
```

**Flags:**

| Flag | Default | Description |
| --- | --- | --- |
| `--timeout <seconds>` | `1800` | Hard kill timeout. Increase for projects with heavy player build steps. |

Output contract is identical to `test run editmode`.

---

## ExecV2 Operations

Both operations are available via the structured `POST /agent/exec` endpoint.

| Operation | Risk level | Args |
| --- | --- | --- |
| `test.list` | `SafeRead` | _(none)_ |
| `test.run` | `PrivilegedExec` | `platform` (`EditMode` or `PlayMode`), `timeoutSeconds` (optional) |

`test.run` is `PrivilegedExec` because it launches an external process against your project. It returns `ApprovalRequired` on first call; confirm by re-sending with the approval token.

**ExecV2 request examples:**

```json
{ "operation": "test.list", "requestId": "req-tl-01" }
```

```json
{
  "operation": "test.run",
  "requestId": "req-tr-01",
  "args": { "platform": "EditMode", "timeoutSeconds": 300 }
}
```

```json
{
  "operation": "test.run",
  "requestId": "req-tr-01",
  "args": { "platform": "EditMode" },
  "intent": { "approvalToken": "<token-from-ApprovalRequired-response>" }
}
```

---

## Execution Model

There are two execution paths. unifocl picks one automatically by checking whether an Editor with unifocl's commands has the project open:

| Situation | Path |
| --- | --- |
| A project is open (`/open`, either mode) | **In-editor** — EditMode only |
| No Editor attached | **`unity test`** — EditMode and PlayMode |

Both write the same NUnit v3 XML to the same location, so the output contract is identical either way.

### In-editor (attached daemon)

EditMode tests run inside the editor that already holds the project, via the Test Framework's `TestRunnerApi`. No second Unity is launched, so the project lock is never contended.

- The CLI sends a `test-run` / `test-list` project command and gets back a tracking id.
- The editor runs the tests and writes NUnit XML with `TestRunnerApi.SaveResultToFile`.
- Completion is signalled by a marker at `Temp/unifocl/test-results/<requestId>.json`, which the CLI polls.

Results travel through disk rather than the response body because a test run can trigger a domain reload, which interrupts the in-flight command and drops every in-memory continuation — the same handoff `/compile` uses.

**Requires** `com.unity.test-framework` in the project. The adapter ships as its own assembly (`UniFocl.EditorBridge.TestRunner`) constrained to `UNITY_TESTS_FRAMEWORK`, so Unity skips it entirely when the package is absent and unifocl reports that rather than failing obscurely.

**PlayMode is not supported in-editor** and always goes through `unity test` — which means it still requires the project to be closed. See [Unity project lock](#unity-project-lock).

### Through the Unity CLI

unifocl resolves the Unity editor for the project via `UnityEditorPathService` and passes it to the official Unity CLI, which starts the Editor:

```
unity test <path> --mode <EditMode|PlayMode> --output <artifacts/test-results-*.xml> --timeout <s> --editor-path <editor> -- -nographics
```

This path needs the Unity CLI (see [Migrating to v4](migrating-to-v4.md)) but no package in the project beyond `com.unity.test-framework`. Without the CLI the run stops with an install hint; unifocl does not fall back to starting Unity itself.

- The Unity CLI exits with code 8 when tests ran and some failed. That is a completed run, reported like any other.
- `--timeout` is enforced by the Unity CLI. If the CLI has not returned 30 seconds later, unifocl kills it together with the Editor it started.
- On cancellation unifocl kills the same process tree, so no Unity is left behind.

### Listing with the Editor closed

Neither `unity test` nor the Test Framework's command line can list tests without running them. So `test list` opens the project in a batchmode Editor with `unity open`, uses the in-editor listing, and closes the Editor with `unity close` to release the project lock.

Because of that it needs what `/open` needs: Unity 6000.0 or later and a project set up with `/init`. Scripts must compile. An Editor that was already open is used as it is and stays open.

**Artifacts:**

All run artifacts land in `<projectPath>/Logs/unifocl-test/`:

| File | Content |
| --- | --- |
| `test-results-editmode.xml` | NUnit v3 XML from EditMode runs |
| `test-results-playmode.xml` | NUnit v3 XML from PlayMode runs |
| `test-list.txt` | Test names from the last listing that had to open an Editor |
| `unity-editmode.log` / `unity-playmode.log` | Editor log of the last `unity test` run, written while it runs |
| `unity-list.log` | Editor log of the last listing that had to open an Editor |

The `unity-*.log` files are written only when unifocl had to start an Editor. The in-editor path additionally writes a completion marker to `Temp/unifocl/test-results/<requestId>.json`, which is transient and safe to delete.

The previous run's XML is deleted before a new run starts, and a results file is only accepted if it was written by the run that produced it. A run that never got far enough to write results is reported as an **error** — never as a zero-count success — with the tail of Unity's output included in the message and the full log at the paths above.

---

## Unity Project Lock

Unity holds an exclusive lock on `Temp/UnityLockfile` for as long as a project is open, and refuses to open the same project twice:

```
Aborting batchmode due to fatal error:
It looks like another Unity instance is running with this project open.
Multiple Unity instances cannot open the same project.
```

Both `/open` modes hold that lock:

- **Host mode** starts a batchmode Editor with `unity open --batchmode`
- **Bridge mode** attaches to your GUI editor

**This does not affect EditMode runs**, which execute inside the attached editor and never launch a second Unity. It applies to `unity test` runs only:

- **PlayMode**, always
- **EditMode**, when no daemon is answering but a Unity still holds the project (for example an editor open without unifocl attached, or a second agent racing the same project)

In those cases unifocl probes the lock before launching and fails immediately with a resolution hint. The probe attempts an exclusive open rather than testing for the file's existence, so a stale file left behind by a crashed editor does not block a run that would otherwise succeed.

**To run a suite through `unity test`, pick one:**

- Quit the Unity editor holding the project, then run the tests
- In **host mode**, `/close` releases the lock — the batchmode Editor exits with it
- In **bridge mode**, `/close` does **not** release the lock: it detaches the session and leaves your GUI editor running. Quit the editor itself
- Point the run at a separate clone or git worktree (`unifocl exec "test run playmode" --project <other-path>`)

---

## Multi-Agent Safety

- `test.list` is `SafeRead` and carries no approval gate — agents can call it freely.
- `test.run` is `PrivilegedExec` to prevent agents from silently launching expensive player builds.
- Concurrent `test` invocations against the **same project path** do **not** work. On the in-editor path the editor refuses a second job while one is in flight; with `unity test` the first Unity takes the project lock and the rest abort. Both share one artifacts directory, so results would overwrite each other regardless.
- For parallel runs, give each agent its own clone or git worktree. That is the only fully isolated arrangement.

---

## Exit Code Behavior

| Scenario | `test run` result |
| --- | --- |
| All tests pass | `ok: true`, `failed: 0` |
| Some tests fail | `ok: false`, `failed: N > 0`, failures populated |
| Test framework package missing (in-editor) | `error` naming `com.unity.test-framework` |
| Editor never reports completion (in-editor) | `error` after the timeout, suggesting a domain reload aborted the run |
| Project open in another Unity (`unity test`) | `error` naming the lock, with resolution steps |
| Unity crashes / XML missing (`unity test`) | `error` with the Unity CLI's exit code and message, plus the compile errors or the end of the Editor log |
| Timeout (`unity test`) | Unity killed, then `error`. Counts from a partial XML are mentioned in the message only |
| Any other exit code than 0 or 8 (`unity test`) | `error`, even if a results file was written. Such a run is not added to the flaky-test history |
| Exit code 8, but the results show no failure (`unity test`) | `error` |
| No editor found for the project | `error` with resolution hint |
| Unity CLI not installed | `error` with install hint |
