---
bump: patch
---

### Fixed
- Commands that need an open project or a running Editor, such as `/playmode start`, `/eval`, `/diag`, `/validate`, `/tag` and `/layer`, now exit non-zero through `exec` when there is none. They printed the problem but reported `status: success` with exit code 0, so scripts and agents took them for done.
