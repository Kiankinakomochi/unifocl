---
bump: minor
---

### Added
- Releases include a self-contained Linux x64 build, and `scripts/install.sh` installs it to `~/.local/bin`.
- `/update` supports Linux x64.

### Fixed
- `/update` on macOS and Linux swaps the binary with an atomic rename, so a failed update leaves the installed version intact.
