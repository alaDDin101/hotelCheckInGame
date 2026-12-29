using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Net;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CheckoutAtDawn.UI
{
    public sealed class MenuDirector : MonoBehaviour
    {
        Text title;
        Text body;
        string screen = "main";
        string typed = string.Empty;
        bool demo;
        int cursor;
        int friendCursor;
        readonly SettingsScreen settings = new SettingsScreen();
        static readonly string[] MainActions = { "solo", "host", "join", "demo", "settings", "quit" };

        void Start()
        {
            RunSession.Ensure();
            if (GameNetwork.LeaveSession)
            {
                GameNetwork.LeaveSession = false;
                GameNetwork.Shutdown();
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            var camera = Camera.main;
            if (camera != null)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.17f, 0.14f, 0.25f);
            }

            var canvasGo = new GameObject("MenuCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<CanvasScaler>();
            UiScale.Apply(canvas, SaveStore.Load().uiScale);
            var panelGo = new GameObject("Panel");
            panelGo.transform.SetParent(canvasGo.transform, false);
            var panel = panelGo.AddComponent<Image>();
            panel.color = new Color(0.12f, 0.10f, 0.18f, 0.92f);
            var panelRect = panel.rectTransform;
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(920f, 680f);
            var titleGo = new GameObject("Title");
            titleGo.transform.SetParent(canvasGo.transform, false);
            title = titleGo.AddComponent<Text>();
            UiFonts.Apply(title, true);
            title.fontSize = 52;
            title.alignment = TextAnchor.MiddleCenter;
            title.color = new Color(1f, 0.96f, 0.88f);
            title.text = Loc.T("menu.title");
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0.5f, 0.5f);
            titleRect.anchorMax = new Vector2(0.5f, 0.5f);
            titleRect.anchoredPosition = new Vector2(0f, 250f);
            titleRect.sizeDelta = new Vector2(860f, 80f);
            var textGo = new GameObject("Body");
            textGo.transform.SetParent(canvasGo.transform, false);
            body = textGo.AddComponent<Text>();
            UiFonts.Apply(body, false);
            body.fontSize = 26;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            body.alignment = TextAnchor.MiddleCenter;
            body.color = new Color(1f, 0.96f, 0.88f);
            var rect = body.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(0f, 0f);
            rect.offsetMax = new Vector2(0f, -70f);
        }

        void Update()
        {
            GameNetwork.Tick();
            var smoke = SmokeDrive.Take();
            if (screen == "main" && smoke == "solo") StartSolo(false);
            if (screen == "main" && smoke == "demo") StartSolo(true);
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (body == null)
            {
                return;
            }

            if (screen == "main")
            {
                if (PadInput.Down) cursor = (cursor + 1) % MainActions.Length;
                if (PadInput.Up) cursor = (cursor + MainActions.Length - 1) % MainActions.Length;
                body.fontSize = 26;
                body.text = "Stars " + SaveStore.Load().stars + "\n\n" + Mark(0, Loc.T("menu.solo")) + "\n" + Mark(1, Loc.T("menu.host")) + "\n" + Mark(2, Loc.T("menu.join")) + "\n" + Mark(3, Loc.T("menu.demo")) + "\n" + Mark(4, Loc.T("menu.settings")) + "\n" + Mark(5, Loc.T("menu.quit")) + "\n" + Loc.T("menu.pad");
                if (Pressed(keyboard, 1) || (PadInput.Confirm && cursor == 0)) StartSolo(false);
                if (Pressed(keyboard, 2) || (PadInput.Confirm && cursor == 1)) StartHost();
                if (Pressed(keyboard, 3) || (PadInput.Confirm && cursor == 2)) screen = "join";
                if (Pressed(keyboard, 4) || (PadInput.Confirm && cursor == 3)) StartSolo(true);
                if (Pressed(keyboard, 5) || (PadInput.Confirm && cursor == 4)) screen = "settings";
                if (Pressed(keyboard, 6) || (PadInput.Confirm && cursor == 5)) Application.Quit();
                return;
            }

            if (screen == "settings")
            {
                body.alignment = TextAnchor.MiddleCenter;
                body.fontSize = 18;
                body.text = settings.Text();
                if (settings.Handle(keyboard)) screen = "main";
                return;
            }

            if (keyboard == null && UnityEngine.InputSystem.Gamepad.current == null)
            {
                return;
            }

            body.alignment = TextAnchor.MiddleCenter;
            body.fontSize = 26;

            if (screen == "join")
            {
                if (keyboard != null) ReadCode(keyboard);
                var friends = FakeSteam.FriendLobbies();
                if (friends.Count > 0)
                {
                    if (PadInput.Right) friendCursor = (friendCursor + 1) % friends.Count;
                    if (PadInput.Left) friendCursor = (friendCursor + friends.Count - 1) % friends.Count;
                    if (PadInput.Confirm) typed = friends[friendCursor];
                }

                var listed = friends.Count == 0 ? Loc.T("menu.friendsNone") : Loc.T("menu.friends") + ": " + string.Join("  ", friends.ToArray());
                body.text = Loc.T("menu.joinPrompt") + ": " + typed + "\n" + listed + "\n" + Loc.T("menu.joinHelp");
                if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || PadInput.Back) screen = "main";
                if (((keyboard != null && keyboard.enterKey.wasPressedThisFrame) || PadInput.Start) && LobbyRules.IsValidCode(typed))
                {
                    var session = RunSession.Ensure();
                    session.ResetRun();
                    GameNetwork.StartClient(typed);
                    screen = "joining";
                }

                return;
            }

            if (screen == "joining")
            {
                var manager = GameNetwork.Manager;
                body.text = Loc.T("menu.joining") + " " + typed + "\n" + GameNetwork.Status + "\n" + Loc.T("menu.back");
                if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || PadInput.Back)
                {
                    GameNetwork.Shutdown();
                    screen = "main";
                }

                if (manager != null && manager.IsConnectedClient)
                {
                    SceneManager.LoadScene("Hotel");
                }

                return;
            }

            var host = RunSession.Ensure();
            body.text = Loc.T("lobby.code") + " " + host.LobbyCode + "\n" + Loc.T("lobby.players") + " " + host.PlayerCount + "\n" + Loc.T("lobby.start") + "\n" + Loc.T("lobby.leave");
            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || PadInput.Back)
            {
                GameNetwork.Shutdown();
                screen = "main";
            }

            if ((keyboard != null && keyboard.enterKey.wasPressedThisFrame) || PadInput.Confirm)
            {
                SceneManager.LoadScene("Hotel");
            }
        }

        string Mark(int index, string label)
        {
            return (cursor == index ? "> " : "  ") + label;
        }

        static bool Pressed(UnityEngine.InputSystem.Keyboard keyboard, int digit)
        {
            if (keyboard == null)
            {
                return false;
            }

            switch (digit)
            {
                case 1: return keyboard.digit1Key.wasPressedThisFrame;
                case 2: return keyboard.digit2Key.wasPressedThisFrame;
                case 3: return keyboard.digit3Key.wasPressedThisFrame;
                case 4: return keyboard.digit4Key.wasPressedThisFrame;
                case 5: return keyboard.digit5Key.wasPressedThisFrame;
                default: return keyboard.digit6Key.wasPressedThisFrame;
            }
        }

        void StartSolo(bool demoRun)
        {
            demo = demoRun;
            var session = RunSession.Ensure();
            session.BeginSolo(demo);
            SceneManager.LoadScene("Hotel");
        }

        void StartHost()
        {
            var session = RunSession.Ensure();
            session.BeginHost(false);
            GameNetwork.StartHost(session.LobbyCode);
            SceneManager.LoadScene("Hotel");
        }

        void ReadCode(UnityEngine.InputSystem.Keyboard keyboard)
        {
            for (var i = 0; i < 26; i++)
            {
                var key = keyboard[(UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.A + i)];
                if (key != null && key.wasPressedThisFrame)
                {
                    typed = LobbyRules.Normalize(typed + (char)('A' + i));
                }
            }

            for (var d = 2; d <= 9; d++)
            {
                var key = keyboard[(UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Digit2 + (d - 2))];
                if (key != null && key.wasPressedThisFrame)
                {
                    typed = LobbyRules.Normalize(typed + d.ToString());
                }
            }

            if (keyboard.backspaceKey.wasPressedThisFrame && typed.Length > 0)
            {
                typed = typed.Substring(0, typed.Length - 1);
            }
        }
    }
}
