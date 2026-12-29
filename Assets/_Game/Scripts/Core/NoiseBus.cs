using System.Collections.Generic;
using CheckoutAtDawn.Guests;
using CheckoutAtDawn.Player;
using UnityEngine;

namespace CheckoutAtDawn.Core
{
    public sealed class NoiseEvent
    {
        public int Id;
        public int Frame;
        public Vector3 Position;
        public float Radius;
    }

    public static class NoiseBus
    {
        static readonly List<NoiseEvent> events = new List<NoiseEvent>();
        static int nextId = 1;

        public static IReadOnlyList<NoiseEvent> Events
        {
            get { return events; }
        }

        public static void Reset()
        {
            events.Clear();
            nextId = 1;
        }

        public static void Emit(Vector3 position, float radius)
        {
            if (radius <= 0f)
            {
                return;
            }

            Prune();
            events.Add(new NoiseEvent
            {
                Id = nextId++,
                Frame = Time.frameCount,
                Position = position,
                Radius = radius
            });
        }

        public static void EndFrame()
        {
            Prune();
        }

        static void Prune()
        {
            for (var i = events.Count - 1; i >= 0; i--)
            {
                if (events[i].Frame < Time.frameCount - 1)
                {
                    events.RemoveAt(i);
                }
            }
        }

        public static bool Occluded(Vector3 from, Vector3 to, Transform ignoreA, Transform ignoreB)
        {
            var delta = to - from;
            var distance = delta.magnitude;
            if (distance <= 0.05f)
            {
                return false;
            }

            RaycastHit hit;
            if (!Physics.Raycast(from, delta / distance, out hit, distance))
            {
                return false;
            }

            if (ignoreA != null && (hit.transform == ignoreA || hit.transform.IsChildOf(ignoreA)))
            {
                return false;
            }

            if (ignoreB != null && (hit.transform == ignoreB || hit.transform.IsChildOf(ignoreB)))
            {
                return false;
            }

            if (hit.collider.GetComponentInParent<GuestActor>() != null)
            {
                return false;
            }

            if (hit.collider.GetComponentInParent<PlayerAvatar>() != null)
            {
                return false;
            }

            return true;
        }
    }
}
