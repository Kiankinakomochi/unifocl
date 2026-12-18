---
bump: patch
---

### Fixed
- Builds and other project mutations run while a GUI Editor is in the background. They used to wait until the Editor window got focus, so the CLI reported a timeout and the Editor ran them later.
- `/build run` no longer reports a timeout when the build blocks the Editor before the CLI has read the request's status.
