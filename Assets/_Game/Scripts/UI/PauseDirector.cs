using CheckoutAtDawn.Core;
using CheckoutAtDawn.Economy;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CheckoutAtDawn.UI
{
    public sealed class PauseDirector : MonoBehaviour
    {
        public static bool Open { get; private set; }

        Text panel;
        string page = "pause";
        readonly SettingsScreen settings = new SettingsScreen();

        void Start()
        {
            Open = false;
            Time.timeScale = 1f;
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                return;
            }

            var go = new GameObject("PausePanel");
            go.transform.SetParent(canvas.transform, false);
            panel = go.AddComponent<Text>();
            UiFonts.Apply(panel, false);
            panel.fontSize = 20;
            panel.horizontalOverflow = HorizontalWrapMode.Wrap;
            panel.verticalOverflow = VerticalWrapMode.Overflow;
            panel.alignment = TextAnchor.MiddleCenter;
            panel.color = new Color(1f, 0.96f, 0.88f);
            var rect = panel.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(900f, 700f);
            panel.text = string.Empty;
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (panel == null || (keyboard == null && Gamepad.current == null))
            {
                return;
            }

            var night = NightDirector.Instance;
            if (night != null && night.InLobby)
            {
                Open = false;
                panel.text = string.Empty;
                return;
            }

            var pad = Gamepad.current;
            var pausePressed = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
            if (pausePressed && (!Open || page == "pause"))
            {
                Open = !Open;
                page = "pause";
                var session = RunSession.Instance;
                var online = session != null && session.Mode != SessionMode.Solo;
                Time.timeScale = Open && !online ? 0f : 1f;
                Cursor.lockState = Open ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = Open;
            }

            if (!Open)
            {
                panel.text = string.Empty;
                return;
            }

            if (page == "pause")
            {
                panel.text = Loc.T("pause.title") + "\n\n" + Loc.T("pause.resume") + "\n" + Loc.T("pause.settings") + "\n" + Loc.T("pause.rules") + "\n" + Loc.T("pause.leave");
                if ((keyboard != null && keyboard.sKey.wasPressedThisFrame) || PadInput.West) page = "settings";
                if ((keyboard != null && keyboard.rKey.wasPressedThisFrame) || PadInput.North) page = "rules";
                if ((keyboard != null && keyboard.lKey.wasPressedThisFrame) || PadInput.Back)
                {
                    Open = false;
                    Time.timeScale = 1f;
                    CheckoutAtDawn.Net.NightAuthority.Instance?.BroadcastScene("Menu");
                    CheckoutAtDawn.Net.GameNetwork.LeaveSession = true;
                    SceneManager.LoadScene("Menu");
                }

                return;
            }

            if (page == "settings")
            {
                panel.alignment = TextAnchor.MiddleCenter;
                panel.text = settings.Text();
                if (settings.Handle(keyboard)) page = "pause";
                return;
            }

            panel.alignment = TextAnchor.MiddleCenter;

            panel.text = Loc.RuleFor("vampire") + "\n" + Loc.RuleFor("mummy") + "\n" + Loc.RuleFor("werewolf") + "\n" + Loc.RuleFor("ghost") + "\nEsc back";
            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || PadInput.Back) page = "pause";
        }

        void OnDestroy()
        {
            Open = false;
            Time.timeScale = 1f;
        }
    }
}
