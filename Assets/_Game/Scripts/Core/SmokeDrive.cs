using System.IO;
using UnityEngine;

namespace CheckoutAtDawn.Core
{
    public static class SmokeDrive
    {
        public static string Take()
        {
#if UNITY_EDITOR
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "cad-smoke.txt"));
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                var text = File.ReadAllText(path).Trim();
                File.Delete(path);
                return text;
            }
            catch (IOException)
            {
                return null;
            }
#else
            return null;
#endif
        }
    }
}
