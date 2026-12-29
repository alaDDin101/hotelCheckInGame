using CheckoutAtDawn.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CheckoutAtDawn.UI
{
    public sealed class BootDirector : MonoBehaviour
    {
        float remaining;

        void Start()
        {
            remaining = GameConfig.Current.run.bootSeconds;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
            UiScale.ApplyAll();
            var canvasGo = new GameObject("BootCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var textGo = new GameObject("Title");
            textGo.transform.SetParent(canvasGo.transform, false);
            var text = textGo.AddComponent<Text>();
            UiFonts.Apply(text, true);
            text.fontSize = 42;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(1f, 0.96f, 0.88f);
            text.text = Loc.T("boot.title");
            var rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        void Update()
        {
            remaining -= Time.deltaTime;
            if (remaining <= 0f)
            {
                SceneManager.LoadScene("Menu");
            }
        }
    }
}
