---
bump: patch
---

### Fixed
- `/asset create-script <name> <path>` works again: it creates the script at the given folder or `.cs` path and rejects invalid class names, existing files and paths outside `Assets`.
- `/build scenes set <json-array>` sets the build scene list instead of answering with the `/build scenes` usage line. Invalid JSON and missing scenes are reported as errors and change nothing.
- `--dry-run` on a build scene update shows the actual scene list diff. Run `/init` once to refresh the editor bridge.
