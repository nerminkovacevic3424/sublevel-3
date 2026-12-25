using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Development helper: lets outside tools drive the editor without clicking menus.
    /// Write one command per line to Temp/Bridge/cmd.txt; the editor runs them about once a
    /// second (even when it is not the focused window) and appends results to Temp/Bridge/log.txt.
    /// Commands: refresh | menu &lt;Menu/Path&gt; | play | stop | ping.
    /// Temp/ is not part of the project, so nothing here ships with the game.
    /// </summary>
    [InitializeOnLoad]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CommandBridge
    {
        private const string Dir = "Temp/Bridge";
        private static readonly string CmdPath = Path.Combine(Dir, "cmd.txt");
        private static readonly string LogPath = Path.Combine(Dir, "log.txt");
        private static double nextCheck;

        static CommandBridge()
        {
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(CmdPath)) return;

            string[] lines;
            try
            {
                lines = File.ReadAllLines(CmdPath);
                File.Delete(CmdPath);
            }
            catch (IOException) { return; } // still being written; next tick

            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                string result;
                try { result = Run(line); }
                catch (Exception e)
                {
                    Exception real = e.InnerException ?? e; // reflection wraps what really went wrong
                    result = "ERROR " + real.GetType().Name + ": " + real.Message;
                    Debug.LogException(real);
                }
                Log($"{DateTime.Now:HH:mm:ss} {line} -> {result}");
            }
        }

        private static string Run(string line)
        {
            if (line == "ping") return "pong playing=" + EditorApplication.isPlaying + " compiling=" + EditorApplication.isCompiling;
            if (line == "refresh") { AssetDatabase.Refresh(); return "ok"; }
            if (line == "play") { EditorApplication.isPlaying = true; return "ok"; }
            if (line == "stop") { EditorApplication.isPlaying = false; return "ok"; }
            if (line == "runinbackground")
            {
                PlayerSettings.runInBackground = true;
                Application.runInBackground = true;
                return "ok";
            }
            if (line.StartsWith("invoke "))
            {
                // invoke Namespace.Type.Method : a static, parameterless method (e.g. a builder's Run, which skips the dialog).
                string full = line.Substring(7).Trim();
                int dot = full.LastIndexOf('.');
                Type type = null;
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                    if ((type = asm.GetType(full.Substring(0, dot))) != null) break;
                if (type == null) return "type not found";
                var method = type.GetMethod(full.Substring(dot + 1),
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic,
                    null, Type.EmptyTypes, null);
                if (method == null) return "method not found";
                object value = method.Invoke(null, null);
                return "ok " + (value ?? "");
            }
            if (line.StartsWith("menu ")) return EditorApplication.ExecuteMenuItem(line.Substring(5).Trim()) ? "ok" : "menu item not found or disabled";
            return "unknown command";
        }

        private static void Log(string text)
        {
            Directory.CreateDirectory(Dir);
            File.AppendAllText(LogPath, text + System.Environment.NewLine);
            Debug.Log("[Bridge] " + text);
        }
    }
}
