using CheckoutAtDawn.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CheckoutAtDawn.UI
{
    public static class UiScale
    {
        public static void ApplyAll()
        {
            var scale = SaveStore.Load().uiScale;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
            for (var i = 0; i < canvases.Length; i++)
            {
                Apply(canvases[i], scale);
            }
        }

        public static void Apply(Canvas canvas, float scale)
        {
            if (canvas == null)
            {
                return;
            }

            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            }

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f / scale, 1080f / scale);
            scaler.matchWidthOrHeight = 0.5f;
        }
    }
}
