---
bump: patch
---

### Changed
- v4 includes the fixes from 3.20.0, such as `/eval` in batch mode on Editors that ship a full .NET SDK, and `/build scenes set`. The 3.20.0 rule that rejects `/compile request` in Host mode does not apply: a v4 batch Editor compiles scripts during the session.
