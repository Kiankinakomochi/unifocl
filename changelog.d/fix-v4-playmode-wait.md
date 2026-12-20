---
bump: patch
---

### Fixed
- `/playmode start` reports success only once the Editor is in Play Mode, and `/playmode stop` only once it is back in Edit Mode. They used to return as soon as the change was requested, so the next command could still run in the old mode or land in the domain reload.
- `/playmode start` now fails when Unity does not enter Play Mode, and shows the compile errors if those are the reason. It used to report success. A transition that does not finish within 120 seconds is reported as a timeout.
