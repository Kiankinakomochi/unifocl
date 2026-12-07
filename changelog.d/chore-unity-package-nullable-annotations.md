---
bump: patch
---

### Fixed
- The installed Unity package (`Packages/com.unifocl.cli`) now compiles warning-free in Unity. Before, it raised about 150 C# warnings per compile, mostly CS8632. Each package assembly now ships a `csc.rsp` with `-nullable:annotations`. Projects with an older install pick up the new files automatically on the next `/init` or `/open`.
- Fixed 23 nullable flow warnings (CS8601/CS8602/CS8603/CS8604) that only Unity reports. Unity's BCL reference assemblies lack `[NotNullWhen]` on `string.IsNullOrWhiteSpace`, so values that were already null-checked still looked nullable. Also fixed a CS1998 in `DaemonRuntimeBridge.SubmitJobAsync`.
