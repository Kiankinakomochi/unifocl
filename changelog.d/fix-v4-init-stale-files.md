---
bump: patch
---

### Fixed
- `/init` and `/open` now remove scripts and assembly definitions that another unifocl version left in `Packages/com.unifocl.cli`. Unity compiled them along with the current ones, which could break the build.
- v4 keeps its copy of the Editor package in `~/.unifocl/daemon-package-v4`. It shared `~/.unifocl/daemon-package` with v3, so a v3 `/init` could install v4 files into a v3 project.
