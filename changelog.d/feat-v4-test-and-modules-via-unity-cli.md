---
bump: minor
---

### Changed
- `/test run` without an attached Editor now runs through the official Unity CLI (`unity test`) instead of starting the Unity executable. Results, artifacts and log files are the same. It needs the Unity CLI and does not fall back to the executable.
- `/test list` without an attached Editor now opens a batchmode Editor through the Unity CLI, lists the tests there and closes it again. The project needs Unity 6000.0 or later and `/init`.
- When `/build run` installs a missing build module, it now uses `unity install-modules` instead of Unity Hub. It skips modules that are already installed. unifocl never accepts a license for you: a module that needs one stops with the command to run yourself.

### Fixed
- `/test list` without an attached Editor passed `-listTests`, which the Test Framework does not have, so it could run the EditMode tests instead of listing them.
- Installing Windows build support on macOS asked for an IL2CPP module that Unity offers only on Windows. unifocl now picks a module the machine offers.
- `/test run` without an attached Editor no longer reports a pass from the partial results of an interrupted run, such as one stopped by the timeout. It is an error, and the run stays out of the flaky-test history.
