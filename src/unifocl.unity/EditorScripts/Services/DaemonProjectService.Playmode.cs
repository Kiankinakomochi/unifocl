#if UNITY_EDITOR
#nullable enable
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UniFocl.EditorBridge
{
    internal static partial class DaemonProjectService
    {
        // Unity only takes note of `isPlaying = ...` here. It acts on it later, usually with a domain reload
        // that would lose a reply held back until then. So start and stop answer at once with this kind, and
        // the CLI polls GetPlaymodeStatePayload until the transition settles.
        private const string PlaymodeTransitionKind = "playmode-transition";

        private const int MaxReportedCompileErrors = 3;

        [Serializable]
        private sealed class PlaymodeStateResponse
        {
            public bool isPlaying;
            public bool changing;
            public bool isCompiling;
            public bool compileFailed;
            public string[] compileErrors = Array.Empty<string>();
        }

        /// <summary>
        /// The Editor's Play Mode state, read-only. Call it on the main thread: it then never runs in the
        /// middle of a transition, which holds that thread.
        /// </summary>
        internal static string GetPlaymodeStatePayload()
        {
            var compileFailed = EditorUtility.scriptCompilationFailed;
            return JsonUtility.ToJson(new PlaymodeStateResponse
            {
                isPlaying = EditorApplication.isPlaying,
                changing = IsPlaymodeChanging(),
                isCompiling = EditorApplication.isCompiling,
                compileFailed = compileFailed,
                compileErrors = compileFailed
                    ? GetLastCompileErrors().Take(MaxReportedCompileErrors).ToArray()
                    : Array.Empty<string>()
            });
        }

        private static bool IsPlaymodeChanging() =>
            EditorApplication.isPlayingOrWillChangePlaymode != EditorApplication.isPlaying;

        private static string ExecutePlaymodeStart()
        {
            try
            {
                var changing = IsPlaymodeChanging();
                if (EditorApplication.isPlaying)
                {
                    return JsonUtility.ToJson(new ProjectCommandResponse
                    {
                        ok = false,
                        message = changing
                            ? "cannot start: Play Mode is still stopping"
                            : "already in Play Mode"
                    });
                }

                if (changing)
                {
                    // An earlier start is under way: the caller waits for that one.
                    return JsonUtility.ToJson(new ProjectCommandResponse
                    {
                        ok = true,
                        message = "already entering Play Mode",
                        kind = PlaymodeTransitionKind
                    });
                }

                EditorApplication.isPlaying = true;
                return JsonUtility.ToJson(new ProjectCommandResponse
                {
                    ok = true,
                    message = "entering Play Mode",
                    kind = PlaymodeTransitionKind
                });
            }
            catch (Exception ex)
            {
                return JsonUtility.ToJson(new ProjectCommandResponse
                {
                    ok = false,
                    message = $"playmode start failed: {ex.Message}"
                });
            }
        }

        private static string ExecutePlaymodeStop()
        {
            try
            {
                var changing = IsPlaymodeChanging();
                if (!EditorApplication.isPlaying)
                {
                    return JsonUtility.ToJson(new ProjectCommandResponse
                    {
                        ok = false,
                        message = changing
                            ? "cannot stop: Play Mode is still starting"
                            : "not in Play Mode"
                    });
                }

                if (changing)
                {
                    // An earlier stop is under way: the caller waits for that one.
                    return JsonUtility.ToJson(new ProjectCommandResponse
                    {
                        ok = true,
                        message = "already exiting Play Mode",
                        kind = PlaymodeTransitionKind
                    });
                }

                EditorApplication.isPlaying = false;
                return JsonUtility.ToJson(new ProjectCommandResponse
                {
                    ok = true,
                    message = "exiting Play Mode",
                    kind = PlaymodeTransitionKind
                });
            }
            catch (Exception ex)
            {
                return JsonUtility.ToJson(new ProjectCommandResponse
                {
                    ok = false,
                    message = $"playmode stop failed: {ex.Message}"
                });
            }
        }

        private static string ExecutePlaymodePause()
        {
            try
            {
                if (!EditorApplication.isPlaying)
                {
                    return JsonUtility.ToJson(new ProjectCommandResponse
                    {
                        ok = false,
                        message = "cannot pause: not in Play Mode"
                    });
                }

                if (EditorApplication.isPaused)
                {
                    return JsonUtility.ToJson(new ProjectCommandResponse
                    {
                        ok = false,
                        message = "already paused"
                    });
                }

                EditorApplication.isPaused = true;
                return JsonUtility.ToJson(new ProjectCommandResponse
                {
                    ok = true,
                    message = "Play Mode paused",
                    kind = "playmode"
                });
            }
            catch (Exception ex)
            {
                return JsonUtility.ToJson(new ProjectCommandResponse
                {
                    ok = false,
                    message = $"playmode pause failed: {ex.Message}"
                });
            }
        }

        private static string ExecutePlaymodeResume()
        {
            try
            {
                if (!EditorApplication.isPlaying)
                {
                    return JsonUtility.ToJson(new ProjectCommandResponse
                    {
                        ok = false,
                        message = "cannot resume: not in Play Mode"
                    });
                }

                if (!EditorApplication.isPaused)
                {
                    return JsonUtility.ToJson(new ProjectCommandResponse
                    {
                        ok = false,
                        message = "not paused"
                    });
                }

                EditorApplication.isPaused = false;
                return JsonUtility.ToJson(new ProjectCommandResponse
                {
                    ok = true,
                    message = "Play Mode resumed",
                    kind = "playmode"
                });
            }
            catch (Exception ex)
            {
                return JsonUtility.ToJson(new ProjectCommandResponse
                {
                    ok = false,
                    message = $"playmode resume failed: {ex.Message}"
                });
            }
        }

        private static string ExecutePlaymodeStep()
        {
            try
            {
                if (!EditorApplication.isPlaying)
                {
                    return JsonUtility.ToJson(new ProjectCommandResponse
                    {
                        ok = false,
                        message = "cannot step: not in Play Mode"
                    });
                }

                if (!EditorApplication.isPaused)
                {
                    return JsonUtility.ToJson(new ProjectCommandResponse
                    {
                        ok = false,
                        message = "cannot step: Play Mode is not paused"
                    });
                }

                EditorApplication.Step();
                return JsonUtility.ToJson(new ProjectCommandResponse
                {
                    ok = true,
                    message = "advanced one frame",
                    kind = "playmode"
                });
            }
            catch (Exception ex)
            {
                return JsonUtility.ToJson(new ProjectCommandResponse
                {
                    ok = false,
                    message = $"playmode step failed: {ex.Message}"
                });
            }
        }
    }
}
#endif
