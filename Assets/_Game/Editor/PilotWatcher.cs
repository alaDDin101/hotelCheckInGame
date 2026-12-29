using System.IO;
using UnityEditor;
using UnityEngine;

namespace CheckoutAtDawn.Editor
{
    [InitializeOnLoad]
    public static class PilotWatcher
    {
        static PilotWatcher()
        {
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            var stop = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "cad-pilot-stop.txt"));
            if (!File.Exists(stop) || !EditorApplication.isPlaying)
            {
                return;
            }

            File.Delete(stop);
            var flag = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "cad-pilot.txt"));
            if (File.Exists(flag))
            {
                File.Delete(flag);
            }

            EditorApplication.isPlaying = false;
        }
    }
}
