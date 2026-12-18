---
bump: patch
---

### Fixed
- Detect a running Unity editor on Linux, so `/open` waits for its bridge instead of launching a second headless editor on the same project.
- Host-mode `/eval` finds the compiler bundled with Linux editors and with editors that ship a full .NET SDK.
- `/close`, exit and startup recovery no longer stop the Unity licensing client while Unity Hub or any editor is running.
