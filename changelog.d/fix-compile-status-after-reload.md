---
bump: patch
---

### Fixed
- `/compile status` reports the last compile correctly after Unity reloads its scripts. It answered `succeeded: false` with empty times after every successful compile.
- `/diag compile-errors` reports "compilation in progress" while a compile is running, instead of a false failure for assemblies that are still being built. Run `/init` once to refresh the editor bridge.
