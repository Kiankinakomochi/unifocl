---
bump: patch
---

### Fixed
- `/build run`, `/build exec` and Addressables builds that block the Editor for more than about 28 seconds no longer report a timeout while the build goes on and succeeds. The Editor now answers the request before it starts the build.
