---
bump: patch
---

### Fixed
- `/compile status` reports the last compile correctly after Unity reloads its scripts. It answered `succeeded: false` with empty times after every successful compile.
- `/diag compile-errors` reports "compilation in progress" while a compile is running, instead of a false failure for assemblies that are still being built.
- `/eval` in a GUI Editor no longer changes the project's compile state. A working snippet made `/compile status` report a broken project as compiled, and a broken snippet made `/compile status` and `/diag compile-errors` report a healthy project as failed. Run `/init` once to refresh the editor bridge.
