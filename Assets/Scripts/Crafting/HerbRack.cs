using UnityEngine;
using AlchemistsArsenal.Art;
using AlchemistsArsenal.Core;
using AlchemistsArsenal.PhysicsKit;

namespace AlchemistsArsenal.Crafting
{
    /// <summary>
    /// The drying rack: a turned pole in two forged brackets, with an iron hook for each bunch.
    /// Every bunch is a different herb, tied at the stems and hung upside down by a loop of twine.
    /// The loop swings from its hook and the bunch swings from the loop a little after it, so a
    /// hand passing by, a blow on the bench or the draught through the shop sets it moving.
    /// </summary>
    public sealed class HerbRack : MonoBehaviour
    {
        private const float HookDrop = 0.2f, LoopLength = 0.25f, Reach = 0.75f;
        private static readonly float[] Hooks = { -1.52f, -0.78f, -0.03f, 0.80f, 1.50f };
        private static readonly int[] Herb = { 0, 4, 1, 3, 2 };
        private static readonly float[] Size = { 0.98f, 1.08f, 1.12f, 0.92f, 1.04f };

        private struct Bunch { public Transform Loop, Herbs; public Swing Twine, Leaves; public float Phase; }

        private Bunch[] _bunches;
        private Vector2 _hand;

        /// <summary>The bunch hung <paramref name="i"/>th from the left, its pivot at the knot.</summary>
        public static Sprite BunchArt(int i) => MaltArt.Filed("rack_herb" + Herb[i], new Vector2(0.5f, 0.881f));

        /// <summary>The rack at rest, piece by piece from back to front: picture, place and size (the shop's card, small enough that every other bunch hangs larger).</summary>
        public static System.Collections.Generic.IEnumerable<(Sprite art, Vector2 at, float size)> AtRest()
        {
            yield return (ShopArt.DryingRack(), Vector2.zero, 1f);
            for (int i = 0; i < Hooks.Length; i += 2)
            {
                var hook = new Vector2(Hooks[i], -HookDrop);
                yield return (MaltArt.Filed("rack_loop", new Vector2(0.5f, 0.873f)), hook, 1f);
                yield return (BunchArt(i), hook + Vector2.down * LoopLength, Size[i] * 1.75f);
            }
        }

        public static HerbRack Create(Transform parent, Vector2 at, float scale, int order)
        {
            var go = new GameObject("DryingRack");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = Vector3.one * scale;
            var rack = go.AddComponent<HerbRack>();
            MaltShared.AddArt(go.transform, ShopArt.DryingRack(), order, 1f);
            rack._bunches = new Bunch[Hooks.Length];
            for (int i = 0; i < Hooks.Length; i++)
            {
                var loop = new GameObject("Twine").transform;
                loop.SetParent(go.transform, false);
                loop.localPosition = new Vector2(Hooks[i], -HookDrop);
                MaltShared.AddArt(loop, MaltArt.Filed("rack_loop", new Vector2(0.5f, 0.873f)), order + 1, 1f);
                var herbs = new GameObject("Herbs").transform;
                herbs.SetParent(loop, false);
                herbs.localPosition = new Vector2(0f, -LoopLength);
                MaltShared.AddArt(herbs, BunchArt(i), order + 2 + i % 2, Size[i]).flipX = i % 2 == 1;
                rack._bunches[i] = new Bunch { Loop = loop, Herbs = herbs, Phase = i * 1.7f };
            }
            return rack;
        }

        /// <summary>Something has knocked the bench: every bunch jumps a little on its hook.</summary>
        public void Shake(float hard)
        {
            for (int i = 0; i < _bunches.Length; i++) _bunches[i].Twine.Speed += (i % 2 == 0 ? 1f : -1f) * hard * (0.7f + 0.1f * i);
        }

        /// <summary>Moves the bunches; <paramref name="hand"/> is the pointer, in the world, when it is at the bench.</summary>
        public void Tick(float dt, Vector2? hand)
        {
            if (dt <= 0f) return;
            Vector2 at = hand ?? _hand, speed = hand.HasValue ? Vector2.ClampMagnitude((at - _hand) / dt, 12f) : Vector2.zero;
            _hand = at;
            for (int i = 0; i < _bunches.Length; i++)
            {
                ref Bunch b = ref _bunches[i];
                float near = Mathf.Clamp01(1f - Vector2.Distance(b.Herbs.TransformPoint(0f, -0.45f, 0f), at) / Reach);
                float draught = 0.35f * Mathf.Sin(Time.time * 0.9f + b.Phase) * (0.6f + 0.4f * Mathf.Sin(Time.time * 0.37f + b.Phase * 2f));
                float before = b.Twine.Speed;
                b.Twine.Tick(dt, 0.7f, 1.1f, -draught - speed.x * near * 5f);
                b.Leaves.Tick(dt, 0.45f, 1.8f, (b.Twine.Speed - before) / dt * LoopLength - draught * 0.6f);
                b.Loop.localRotation = Quaternion.Euler(0f, 0f, b.Twine.Angle * Mathf.Rad2Deg);
                b.Herbs.localRotation = Quaternion.Euler(0f, 0f, (b.Leaves.Angle - b.Twine.Angle) * Mathf.Rad2Deg);   // hangs on its own, whatever the loop does
            }
        }
    }
}
