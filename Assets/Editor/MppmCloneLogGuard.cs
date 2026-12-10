using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Wendogo.EditorTools
{
    /// <summary>
    /// Multiplayer Play Mode clones (Library/VP/...) of this Unity 6.7 project cannot load package assets by path,
    /// so URP logs "Host type is not matching any asset type" for every one of its shaders on every frame, and each
    /// clone's Editor.log grows by gigabytes an hour. In clones only, that one message is dropped and the rest are
    /// logged without stack traces. The main Editor and builds are not affected.
    /// </summary>
    [InitializeOnLoad]
    internal static class MppmCloneLogGuard
    {
        private const string Noise = "Host type is not matching any asset type";

        static MppmCloneLogGuard()
        {
            if (!Application.dataPath.Replace('\\', '/').Contains("/Library/VP/")) return;
            foreach (LogType type in Enum.GetValues(typeof(LogType)))
                Application.SetStackTraceLogType(type, StackTraceLogType.None);
            if (Debug.unityLogger.logHandler is not Filter)
                Debug.unityLogger.logHandler = new Filter(Debug.unityLogger.logHandler);
        }

        private sealed class Filter : ILogHandler
        {
            private readonly ILogHandler _inner;
            private int _kept;
            public Filter(ILogHandler inner) => _inner = inner;

            public void LogFormat(LogType logType, Object context, string format, params object[] args)
            {
                // The first few are kept: they name the assets the clone cannot load.
                if ((format != null && (format.StartsWith(Noise, StringComparison.Ordinal)
                    || (args is { Length: > 0 } && args[0] is string s && s.StartsWith(Noise, StringComparison.Ordinal))))
                    && ++_kept > 5)
                    return;
                _inner.LogFormat(logType, context, format, args);
            }

            public void LogException(Exception exception, Object context) => _inner.LogException(exception, context);
        }
    }
}
