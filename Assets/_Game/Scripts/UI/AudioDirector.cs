using CheckoutAtDawn.Core;
using CheckoutAtDawn.Economy;
using UnityEngine;

namespace CheckoutAtDawn.UI
{
    public sealed class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Instance { get; private set; }

        AudioSource music;
        AudioSource sfx;
        float nightElapsed;
        bool lobbyMusic;

        void Awake()
        {
            Instance = this;
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            sfx = gameObject.AddComponent<AudioSource>();
            ApplyVolumes();
            music.clip = Tone("night", 110f, 2.4f);
            music.Play();
        }

        void Update()
        {
            ApplyVolumes();
            var night = NightDirector.Instance;
            if (night == null || night.Clock == null || music == null)
            {
                return;
            }

            if (night.InLobby != lobbyMusic)
            {
                lobbyMusic = night.InLobby;
                music.clip = lobbyMusic ? Tone("lobby", 146f, 2.8f) : Tone("night", 110f, 2.4f);
                music.Play();
            }

            nightElapsed = night.Clock != null ? night.Clock.Elapsed : 0f;
            music.pitch = !night.InLobby && nightElapsed >= 360f ? 1.12f : 1f;
        }

        public void Play(string id)
        {
            if (sfx == null)
            {
                return;
            }

            sfx.PlayOneShot(Tone(id, PitchFor(id), 0.12f));
        }

        void ApplyVolumes()
        {
            var save = SaveStore.Load();
            AudioListener.volume = save.masterVolume;
            if (music != null) music.volume = 0.25f * save.musicVolume;
            if (sfx != null) sfx.volume = 0.45f * save.sfxVolume;
        }

        static float PitchFor(string id)
        {
            if (id == "bell") return 660f;
            if (id == "phone") return 880f;
            if (id == "coin") return 990f;
            if (id == "rampage") return 90f;
            if (id == "dawn") return 330f;
            if (id == "door") return 180f;
            if (id == "stove") return 140f;
            if (id == "fuse") return 420f;
            if (id == "curtain") return 260f;
            if (id == "step") return 80f;
            if (id == "request") return 740f;
            if (id == "vampire") return 300f;
            if (id == "mummy") return 160f;
            if (id == "werewolf") return 120f;
            if (id == "ghost") return 520f;
            return 220f;
        }

        static AudioClip Tone(string name, float hz, float seconds)
        {
            var rate = 22050;
            var count = Mathf.CeilToInt(rate * seconds);
            var clip = AudioClip.Create(name, count, 1, rate, false);
            var data = new float[count];
            for (var i = 0; i < count; i++)
            {
                var t = i / (float)rate;
                var env = 1f - t / seconds;
                data[i] = Mathf.Sin(2f * Mathf.PI * hz * t) * 0.2f * env;
            }

            clip.SetData(data, 0);
            return clip;
        }
    }
}
