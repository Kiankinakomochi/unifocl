---
bump: patch
---

### Fixed
- A passing `/test run` exits 0 in agentic and one-shot exec. Its `failed=0` summary was read as a failure, and `EditMode`/`PlayMode` as a wrong-mode error.
- `/test`, `/compile`, `/console`, `/playmode`, `/time`, `/profiler`, `/recorder`, `/timeline` and `/probuilder` without an open project now exit 2 (`E_MODE_INVALID`) instead of 0.
- `/test` commands that could not run (locked project, missing editor, timeout) now exit non-zero.
- Test names, `/eval` results and response JSON that contain the word "failed" no longer turn a successful command into an error.
- `/compile request` exits non-zero whenever it did not do what was asked: rejection, no daemon, a lost reply, and with `--wait` compile errors or a timeout. "rejected" is now used only when the editor refused the request.
- `/compile request` while a compile is already running reports that and exits 0, unless `--force` or `--wait` was given.
- `/compile request` in Host mode is rejected with a clear message. It was accepted before, but never ran and blocked every later request.
- A project command whose result is briefly unavailable during a domain reload is polled again instead of being reported as failed.
