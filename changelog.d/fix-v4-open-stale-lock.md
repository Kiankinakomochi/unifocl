---
bump: patch
---

### Fixed
- `/open` no longer waits three minutes and gives up after an Editor was killed or crashed while any other Unity process was running. It took the leftover `Temp/UnityLockfile` for an open project; it now checks whether an Editor really holds the lock.
