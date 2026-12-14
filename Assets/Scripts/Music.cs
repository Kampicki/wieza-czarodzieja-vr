using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Muzyka (menu / bitwa / boss) z plynnym przejsciem i tlo (ptaki, wiatr).
    /// Pliki CC0 z OpenGameArt w Assets/Resources/Audio/Music* i Amb*.
    /// </summary>
    public class Music : MonoBehaviour
    {
        public enum Track { None, Menu, Battle, Boss }

        public static Music I { get; private set; }

        /// <summary>Glosnosc muzyki z ustawien (0..1).</summary>
        public static float Volume = 0.6f;

        AudioSource a, b;
        AudioSource birds, wind;
        Track current = Track.None;
        float fadeA, fadeB, targetA, targetB;
        bool aActive;

        public static void Ensure(GameObject host)
        {
            if (I) return;
            host.AddComponent<Music>();
        }

        void Awake()
        {
            I = this;
            Volume = PlayerPrefs.GetFloat("music", 0.6f);
            a = MakeSource(true);
            b = MakeSource(true);
            birds = MakeSource(true);
            wind = MakeSource(true);
            birds.clip = Load("AmbBirds");
            wind.clip = Load("AmbWind");
            if (birds.clip) { birds.volume = 0.32f; birds.Play(); }
            if (wind.clip) { wind.volume = 0.22f; wind.Play(); }
        }

        AudioSource MakeSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = loop;
            s.spatialBlend = 0f;
            s.playOnAwake = false;
            s.ignoreListenerPause = true;
            s.priority = 0;
            return s;
        }

        static AudioClip Load(string id)
        {
            var clips = Resources.LoadAll<AudioClip>("Audio/" + id);
            return clips.Length > 0 ? clips[0] : null;
        }

        public static void Play(Track t)
        {
            if (I) I.Switch(t);
        }

        void Switch(Track t)
        {
            if (t == current) return;
            current = t;
            AudioClip clip = t switch
            {
                Track.Menu => Load("MusicMenu"),
                Track.Battle => Load("MusicBattle"),
                Track.Boss => Load("MusicBoss"),
                _ => null
            };
            // nowy utwor na wolnym zrodle, stary wycisza sie
            aActive = !aActive;
            var src = aActive ? a : b;
            if (clip)
            {
                src.clip = clip;
                src.time = 0f;
                src.volume = 0f;
                src.Play();
            }
            if (aActive) { targetA = clip ? 1f : 0f; targetB = 0f; fadeA = 0f; }
            else { targetB = clip ? 1f : 0f; targetA = 0f; fadeB = 0f; }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            fadeA = Mathf.MoveTowards(fadeA, targetA, dt / (targetA > fadeA ? 1.5f : 1.2f));
            fadeB = Mathf.MoveTowards(fadeB, targetB, dt / (targetB > fadeB ? 1.5f : 1.2f));
            a.volume = fadeA * Volume * 0.75f;
            b.volume = fadeB * Volume * 0.75f;
            if (fadeA <= 0f && a.isPlaying) a.Stop();
            if (fadeB <= 0f && b.isPlaying) b.Stop();
            // w bitwie ptaki ciszej
            float amb = current == Track.Battle || current == Track.Boss ? 0.55f : 1f;
            if (birds) birds.volume = Mathf.MoveTowards(birds.volume, 0.32f * amb * Sfx.Volume, dt * 0.2f);
            if (wind) wind.volume = Mathf.MoveTowards(wind.volume, 0.22f * Sfx.Volume, dt * 0.2f);
        }
    }
}
