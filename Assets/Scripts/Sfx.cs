using System.Collections.Generic;
using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Efekty dzwiekowe z plikow (CC0, OpenGameArt) w Assets/Resources/Audio/&lt;Id&gt;/.
    /// Kazdy folder moze miec kilka wariantow - losujemy jeden, zeby nie bylo monotonnie.
    /// </summary>
    public static class Sfx
    {
        public enum Id
        {
            Cast, Explosion, BigExplosion, GoblinHit, GoblinDie, BruteDie, WarCry, TowerHit, Drink,
            WaveStart, WaveClear, GameOver, Start, Fizzle, ChargeLoop, Swing, UiClick, UiHover,
            Upgrade, UpgradeShow, Lightning, Freeze, Coin, BowDraw, BowShoot, ArrowWhoosh, Nock, ArrowHit,
            FleshHit, Headshot, KillThump
        }

        static readonly Dictionary<Id, AudioClip[]> Cache = new Dictionary<Id, AudioClip[]>();
        static readonly Dictionary<Id, int> Last = new Dictionary<Id, int>();
        static readonly Dictionary<Id, float> LastTime = new Dictionary<Id, float>();

        /// <summary>Glosnosc efektow (ustawienia).</summary>
        public static float Volume = 1f;

        public static AudioSource Play(Id id, Vector3 pos, float volume = 1f, float pitch = 1f, float spatial = 1f)
        {
            var clip = Get(id);
            if (!clip) return null;
            // ten sam dzwiek kilka razy naraz (np. 5 goblinow w jednym wybuchu) - nie sumuj do przesteru
            float now = Time.unscaledTime;
            if (LastTime.TryGetValue(id, out float lt) && now - lt < 0.03f) volume *= 0.45f;
            LastTime[id] = now;

            var go = new GameObject("Sfx_" + id);
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = volume * Volume;
            src.pitch = pitch * Random.Range(0.95f, 1.05f);
            src.spatialBlend = spatial;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 6f;
            src.maxDistance = 140f;
            src.dopplerLevel = 0f;
            src.ignoreListenerPause = true;
            src.Play();
            Object.Destroy(go, clip.length / Mathf.Max(0.1f, src.pitch) + 0.2f);
            return src;
        }

        public static AudioClip Get(Id id)
        {
            if (!Cache.TryGetValue(id, out var clips) || clips == null || clips.Length == 0)
            {
                clips = Resources.LoadAll<AudioClip>("Audio/" + id);
                Cache[id] = clips;
            }
            if (clips.Length == 0) return null;
            if (clips.Length == 1) return clips[0];
            // losuj, ale nie ten sam wariant dwa razy z rzedu
            Last.TryGetValue(id, out int prev);
            int i = Random.Range(0, clips.Length - 1);
            if (i >= prev) i++;
            Last[id] = i;
            return clips[i];
        }
    }
}
