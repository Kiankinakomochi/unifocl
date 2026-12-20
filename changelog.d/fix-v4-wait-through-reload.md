---
bump: patch
---

### Fixed
- Commands sent while Unity compiles or reloads scripts wait for the Editor to come back, for up to two minutes, instead of failing at once with `HTTP 502: Cannot connect to Unity Editor Pipeline server` or `No Pipeline instance found`. Without a running Editor they still fail right away.
- A command is never run twice. If the connection breaks while a change is being applied, unifocl reports that it may have taken effect instead of sending it again. A project mutation whose submit got no reply is followed by its request id and no longer sent a second time through the legacy transport, and inspector changes are no longer resent after a timeout.
- Failed hierarchy and inspector mutations show the actual connection error.
