---
bump: patch
---

### Fixed
- `/build run` and `/build exec` no longer depend on an earlier project command having reached the editor. Sent first after the editor started or reloaded its scripts, a build could stay queued forever or crash the editor. Run `/init` once to refresh the editor bridge.
