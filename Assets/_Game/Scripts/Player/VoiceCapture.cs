using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CheckoutAtDawn.Player
{
    public sealed class VoiceCapture : MonoBehaviour
    {
        public static VoiceCapture Local { get; private set; }

        public string Band { get; private set; }
        public float LevelDbfs { get; private set; }
        public bool MicReady { get; private set; }
        public bool PushToTalk { get; set; }

        AudioClip clip;
        string device;
        float talkLevel;
        float noiseFloor;
        bool preview;
        bool permissionRequested;
        readonly float[] samples = new float[256];

        public static void EnsurePreview()
        {
            if (Local != null)
            {
                return;
            }

            var go = new GameObject("VoicePreview");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<VoiceCapture>();
        }

        public bool GateOpen()
        {
            if (preview)
            {
                return true;
            }

            var keyboard = Keyboard.current;
            var held = KeyBindings.Held(keyboard, "pushToTalk") || (Gamepad.current != null && Gamepad.current.leftTrigger.isPressed);
            return VoiceRules.VoiceGateOpen(PushToTalk, held);
        }

        public bool MicNeeded()
        {
            var session = RunSession.Instance;
            var solo = session == null || session.Mode == SessionMode.Solo;
            var night = CheckoutAtDawn.Economy.NightDirector.Instance;
            var micTest = night != null && night.MicTest;
            return VoiceRules.ShouldStartMic(solo, preview, micTest, GateOpen());
        }

        void Awake()
        {
            Local = this;
            preview = gameObject.name == "VoicePreview";
            Band = VoiceRules.Silence;
            var save = SaveStore.Load();
            talkLevel = save.talkLevel;
            noiseFloor = save.noiseFloor;
            PushToTalk = save.pushToTalk;
            if (Mathf.Approximately(talkLevel, 0f))
            {
                talkLevel = GameConfig.Current.player.voiceDefaultDbfs;
            }
        }

        void Start()
        {
            if (MicNeeded())
            {
                TryStartMic();
            }
        }

        void OnDestroy()
        {
            StopMic();
            if (Local == this)
            {
                Local = null;
            }
        }

        void Update()
        {
            if (!MicNeeded())
            {
                Band = VoiceRules.Silence;
                LevelDbfs = -80f;
                StopMic();
                return;
            }

            if (!TryStartMic())
            {
                Band = VoiceRules.Silence;
                LevelDbfs = -80f;
                return;
            }

            var position = Microphone.GetPosition(device);
            if (position < samples.Length)
            {
                return;
            }

            clip.GetData(samples, position - samples.Length);
            var sum = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                sum += samples[i] * samples[i];
            }

            var rms = Mathf.Sqrt(sum / samples.Length);
            LevelDbfs = rms <= 0.00001f ? -80f : 20f * Mathf.Log10(rms);
            var cfg = GameConfig.Current;
            Band = VoiceRules.BandForLevel(LevelDbfs, talkLevel, noiseFloor, cfg.voice.talkWindow, cfg.voice.whisperFloor);
        }

        public byte[] TakePacket(int rate, float seconds)
        {
            if (!MicNeeded())
            {
                return null;
            }

            if (!TryStartMic() || clip == null || rate <= 0 || seconds <= 0f)
            {
                return null;
            }

            var sourceRate = clip.frequency > 0 ? clip.frequency : rate;
            var sourceCount = Mathf.Max(16, Mathf.CeilToInt(sourceRate * seconds));
            var count = Mathf.Max(16, Mathf.CeilToInt(rate * seconds));
            var data = new float[sourceCount];
            var position = Microphone.GetPosition(device);
            if (position < sourceCount)
            {
                return null;
            }

            clip.GetData(data, position - sourceCount);
            var pcm = new byte[count * 2];
            for (var i = 0; i < count; i++)
            {
                var sourceIndex = Mathf.Clamp(i * sourceRate / rate, 0, sourceCount - 1);
                var sample = (short)Mathf.Clamp(data[sourceIndex] * 32767f, -32768f, 32767f);
                pcm[i * 2] = (byte)(sample & 0xff);
                pcm[i * 2 + 1] = (byte)((sample >> 8) & 0xff);
            }

            return pcm;
        }

        public void ApplyCalibration(float talk, float floor)
        {
            talkLevel = talk;
            noiseFloor = floor;
            var save = SaveStore.Load();
            save.talkLevel = talk;
            save.noiseFloor = floor;
            SaveStore.Write(save);
        }

        bool TryStartMic()
        {
            if (MicReady && clip != null)
            {
                return true;
            }

            var devices = Microphone.devices;
            var count = devices == null ? 0 : devices.Length;
            var permitted = Application.HasUserAuthorization(UserAuthorization.Microphone);
            if (count > 0 && !permitted && !permissionRequested)
            {
                permissionRequested = true;
                Application.RequestUserAuthorization(UserAuthorization.Microphone);
                permitted = Application.HasUserAuthorization(UserAuthorization.Microphone);
            }

            if (!VoiceRules.CanStartMic(count, permitted))
            {
                MicReady = false;
                return false;
            }

            device = devices[0];
            clip = Microphone.Start(device, true, 1, 16000);
            MicReady = clip != null;
            return MicReady;
        }

        void StopMic()
        {
            if (!MicReady)
            {
                clip = null;
                return;
            }

            Microphone.End(device);
            MicReady = false;
            clip = null;
        }
    }
}
