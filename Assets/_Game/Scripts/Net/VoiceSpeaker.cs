using System.Collections.Generic;
using CheckoutAtDawn.Core;
using UnityEngine;

namespace CheckoutAtDawn.Net
{
    public sealed class VoiceSpeaker : MonoBehaviour
    {
        readonly Queue<float> samples = new Queue<float>();
        AudioSource source;
        int rate = 16000;

        public void Ensure(int sampleRate)
        {
            if (sampleRate > 0)
            {
                rate = sampleRate;
            }

            if (source != null)
            {
                return;
            }

            source = gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = GameConfig.Current.voice.range;
            source.loop = true;
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            var clip = AudioClip.Create("voice", rate, 1, rate, true, OnRead);
            source.clip = clip;
            source.Play();
        }

        public void PushPcm16(byte[] pcm, int sampleRate)
        {
            if (pcm == null || pcm.Length < 2)
            {
                return;
            }

            Ensure(sampleRate);
            var count = pcm.Length / 2;
            lock (samples)
            {
                for (var i = 0; i < count; i++)
                {
                    var value = (short)(pcm[i * 2] | (pcm[i * 2 + 1] << 8));
                    samples.Enqueue(value / 32768f);
                }

                var cap = rate * 2;
                while (samples.Count > cap)
                {
                    samples.Dequeue();
                }
            }
        }

        void OnRead(float[] data)
        {
            lock (samples)
            {
                for (var i = 0; i < data.Length; i++)
                {
                    data[i] = samples.Count > 0 ? samples.Dequeue() : 0f;
                }
            }
        }

        void Update()
        {
            if (source != null && GameConfig.Current != null)
            {
                source.maxDistance = GameConfig.Current.voice.range;
                source.volume = SaveStore.Load().sfxVolume;
            }
        }
    }
}
