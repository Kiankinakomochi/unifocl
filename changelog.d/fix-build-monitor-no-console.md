---
bump: patch
---

### Fixed
- `/build run`, `/build exec` and `/build addressables` no longer end with "Cannot see if a key has been pressed" when there is no interactive console (MCP, `exec --agentic`, redirected stdin). They wait for the build and return its result.
- Without a console, the build monitor exits non-zero when the Editor stays unreachable for 30 seconds or loses track of the build, and says that the result is unknown.
- Without a console, `/build logs` prints the last 200 log lines and returns instead of following the log.
- Without a console, `/build scenes` reports that it needs an interactive terminal instead of failing with an unhandled error.
- Without a console, `/build run` no longer reads stdin for the ADB deploy question, so an APK is not deployed without an answer.
