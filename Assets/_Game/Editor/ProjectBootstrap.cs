using System.IO;
using UnityEditor;
using UnityEngine;

namespace CheckoutAtDawn.Editor
{
    [InitializeOnLoad]
    public static class ProjectBootstrap
    {
        static ProjectBootstrap()
        {
            EditorApplication.delayCall += EnsureHotel;
        }

        static void EnsureHotel()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (!File.Exists("Assets/_Game/Scenes/Hotel.unity") && File.Exists("Assets/_Game/Config/game-config.json"))
            {
                HotelGenerator.Generate();
            }
        }
    }
}
