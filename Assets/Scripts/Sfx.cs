using System.Collections.Generic;
using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Proceduralnie syntezowane dzwieki - zero plikow audio w repo.
    /// </summary>
    public static class Sfx
    {
        public enum Id { Cast, Explosion, GoblinHit, GoblinDie, TowerHit, Drink, WaveStart, WaveClear, GameOver, Start, Fizzle, ChargeLoop, WindLoop, Swing, UiClick, UiHover }

        const int SR = 44100;
        static readonly Dictionary<Id, AudioClip> Cache = new Dictionary<Id, AudioClip>();

        public static AudioSource Play(Id id, Vector3 pos, float volume = 1f, float pitch = 1f, float spatial = 1f)
        {
            var go = new GameObject("Sfx_" + id);
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = Get(id);
            src.volume = volume;
            src.pitch = pitch * Random.Range(0.94f, 1.06f);
            src.spatialBlend = spatial;
            src.minDistance = 4f;
            src.maxDistance = 120f;
            src.dopplerLevel = 0f;
            src.Play();
            Object.Destroy(go, src.clip.length / Mathf.Max(0.1f, src.pitch) + 0.1f);
            return src;
        }

        public static AudioClip Get(Id id)
        {
            if (!Cache.TryGetValue(id, out var clip) || clip == null)
            {
                clip = Build(id);
                Cache[id] = clip;
            }
            return clip;
        }

        delegate float Gen(float t, float u);

        static AudioClip Make(string name, float seconds, Gen gen)
        {
            int n = Mathf.CeilToInt(SR * seconds);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                data[i] = Mathf.Clamp(gen(t, t / seconds), -1f, 1f);
            }
            var clip = AudioClip.Create(name, n, 1, SR, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Sin(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);

        class Noise
        {
            System.Random r;
            float lp;
            public Noise(int seed) { r = new System.Random(seed); }
            public float White() => (float)(r.NextDouble() * 2.0 - 1.0);
            public float Low(float k) { lp += (White() - lp) * k; return lp; }
        }

        static AudioClip Build(Id id)
        {
            switch (id)
            {
                case Id.Explosion:
                {
                    var n = new Noise(1);
                    return Make("explosion", 1.6f, (t, u) =>
                    {
                        float env = Mathf.Min(1f, t * 200f) * Mathf.Exp(-t * 3.2f);
                        float k = Mathf.Lerp(0.5f, 0.03f, Mathf.Sqrt(u));
                        float boom = Sin(Mathf.Lerp(90f, 38f, u), t) * Mathf.Exp(-t * 6f);
                        return (n.Low(k) * 2.2f + boom * 0.9f) * env;
                    });
                }
                case Id.Cast:
                {
                    var n = new Noise(2);
                    return Make("cast", 0.55f, (t, u) =>
                    {
                        float env = Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.2f));
                        float sweep = Sin(Mathf.Lerp(260f, 900f, u), t) * 0.25f;
                        return (n.Low(0.25f) * 1.2f + sweep) * env * 0.8f;
                    });
                }
                case Id.Swing:
                {
                    var n = new Noise(9);
                    return Make("swing", 0.3f, (t, u) => n.Low(0.15f) * Mathf.Sin(Mathf.PI * u) * 1.5f);
                }
                case Id.UiClick:
                    return Make("uiclick", 0.14f, (t, u) =>
                        Sin(Mathf.Lerp(900f, 1500f, u), t) * Mathf.Exp(-t * 35f) * 0.45f + Sin(2600f, t) * Mathf.Exp(-t * 70f) * 0.15f);
                case Id.UiHover:
                    return Make("uihover", 0.07f, (t, u) => Sin(1900f, t) * Mathf.Exp(-t * 80f) * 0.22f);
                case Id.Fizzle:
                {
                    var n = new Noise(3);
                    return Make("fizzle", 0.35f, (t, u) => n.Low(0.6f) * Mathf.Exp(-t * 10f) * 0.8f + Sin(120f, t) * 0.2f * (1 - u));
                }
                case Id.GoblinHit:
                    return Make("ghit", 0.28f, (t, u) =>
                    {
                        float f = Mathf.Lerp(720f, 420f, u) + Sin(35f, t) * 40f;
                        float sq = Mathf.Sign(Sin(f, t)) * 0.35f + Sin(f * 2f, t) * 0.2f;
                        return sq * Mathf.Exp(-t * 9f);
                    });
                case Id.GoblinDie:
                    return Make("gdie", 0.75f, (t, u) =>
                    {
                        float f = Mathf.Lerp(820f, 140f, u) * (1f + 0.06f * Sin(28f, t));
                        float saw = 2f * ((f * t) % 1f) - 1f;
                        return saw * 0.35f * (1f - u) * Mathf.Min(1f, t * 60f);
                    });
                case Id.TowerHit:
                {
                    var n = new Noise(4);
                    return Make("thit", 0.4f, (t, u) => (Sin(70f, t) * 0.9f + n.Low(0.3f) * Mathf.Exp(-t * 40f)) * Mathf.Exp(-t * 10f));
                }
                case Id.Drink:
                {
                    var n = new Noise(5);
                    return Make("drink", 0.9f, (t, u) =>
                    {
                        float s = 0;
                        for (int g = 0; g < 3; g++)
                        {
                            float tt = t - g * 0.27f;
                            if (tt < 0 || tt > 0.2f) continue;
                            s += Sin(Mathf.Lerp(220f, 110f, tt / 0.2f), tt) * Mathf.Sin(Mathf.PI * tt / 0.2f);
                        }
                        return s * 0.7f + n.Low(0.05f) * 0.3f;
                    });
                }
                case Id.WaveStart:
                    return Make("horn", 1.8f, (t, u) =>
                    {
                        float env = Mathf.Min(1f, t * 4f) * Mathf.Min(1f, (1f - u) * 5f);
                        float vib = 1f + 0.01f * Sin(5.5f, t);
                        float s = 0;
                        for (int k = 1; k <= 7; k++)
                            s += Sin(110f * k * vib, t) / k + Sin(164.8f * k * vib, t) / (k * 1.6f);
                        return s * 0.22f * env;
                    });
                case Id.WaveClear:
                    return Make("clear", 1.0f, (t, u) =>
                    {
                        float s = 0;
                        float[] notes = { 392f, 523f, 659f };
                        for (int i = 0; i < notes.Length; i++)
                        {
                            float tt = t - i * 0.12f;
                            if (tt > 0) s += Sin(notes[i], tt) * Mathf.Exp(-tt * 4f);
                        }
                        return s * 0.35f;
                    });
                case Id.Start:
                    return Make("start", 1.4f, (t, u) =>
                    {
                        float s = 0;
                        float[] notes = { 523f, 659f, 784f, 1047f };
                        for (int i = 0; i < notes.Length; i++)
                        {
                            float tt = t - i * 0.1f;
                            if (tt > 0) s += (Sin(notes[i], tt) + 0.3f * Sin(notes[i] * 2f, tt)) * Mathf.Exp(-tt * 3f);
                        }
                        return s * 0.3f;
                    });
                case Id.GameOver:
                    return Make("gameover", 2.2f, (t, u) =>
                    {
                        float[] notes = { 392f, 330f, 277f, 196f };
                        int i = Mathf.Min(3, (int)(t / 0.5f));
                        float tt = t - i * 0.5f;
                        float f = notes[i];
                        float env = Mathf.Min(1f, tt * 30f) * Mathf.Exp(-tt * (i == 3 ? 1.5f : 3f));
                        return (Sin(f, t) + 0.5f * Sin(f * 2f, t) + 0.25f * Sin(f * 3f, t)) * 0.3f * env;
                    });
                case Id.ChargeLoop:
                    return Make("charge", 1f, (t, u) =>
                    {
                        float trem = 0.75f + 0.25f * Sin(8f, t);
                        return (Sin(220f, t) * 0.5f + Sin(330f, t) * 0.3f + Sin(441f, t) * 0.15f) * 0.4f * trem;
                    });
                case Id.WindLoop:
                {
                    var n = new Noise(6);
                    return Make("wind", 8f, (t, u) =>
                    {
                        float mod = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * u) * Mathf.Sin(2f * Mathf.PI * u * 3f);
                        return n.Low(0.02f) * 3.5f * mod;
                    });
                }
            }
            return Make("silence", 0.1f, (t, u) => 0f);
        }
    }
}
