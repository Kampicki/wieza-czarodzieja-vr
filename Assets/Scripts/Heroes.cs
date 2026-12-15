using System.Collections.Generic;
using UnityEngine;

namespace WizardTower
{
    public enum HeroId { Hunter, Elf, Dwarf }

    /// <summary>Postac gracza: kazda ma inny luk (wyglad, naciag, predkosc i opadanie strzal) i jedna ceche.</summary>
    public class HeroDef
    {
        public HeroId id;
        public string name, bow, perk, lore, unlock;
        /// <summary>Ile fal trzeba przetrwac (dowolna postacia), zeby odblokowac. 0 = od poczatku.</summary>
        public int unlockWave;
        public Color color, trail;

        // wyglad luku: kolory czesci modelu (null = jak w modelu) i proporcje
        public Color? wood, woodDark, metal, grip;
        public float limb = 1f, thick = 1f;

        // luk
        public float damage = 1f, drawTime = 1f, speed = 1f, gravity = 1f;
        // cecha
        public float coinMul = 1f, blast;
        public int pierce;

        /// <summary>Paski na karcie postaci (1..5).</summary>
        public int pipDamage, pipDraw, pipSpeed;
    }

    /// <summary>
    /// Trzy postacie do wyboru. Lowca od poczatku, Elfka i Krasnolud odblokowuja sie,
    /// gdy przetrwasz odpowiednio duzo fal (rekord zapisany w PlayerPrefs).
    /// </summary>
    public static class Heroes
    {
        public static readonly HeroDef[] All =
        {
            new HeroDef
            {
                id = HeroId.Hunter, name = "Łowca", bow = "Łuk myśliwski",
                lore = "Pewny łuk na każdą okazję.",
                perk = "Łowca nagród: <b>+25% monet</b>\nza pokonane gobliny.",
                unlock = "", unlockWave = 0,
                color = new Color(1f, 0.78f, 0.35f), trail = new Color(1f, 0.86f, 0.55f),
                coinMul = 1.25f,
                pipDamage = 3, pipDraw = 3, pipSpeed = 3,
            },
            new HeroDef
            {
                id = HeroId.Elf, name = "Elfka", bow = "Długi łuk elfów",
                lore = "Lekki naciąg, szybkie i płaskie strzały.",
                perk = "Strzała <b>przebija</b> goblina\ni leci dalej.",
                unlock = "Przetrwaj 3 fale", unlockWave = 3,
                color = new Color(0.45f, 0.95f, 0.6f), trail = new Color(0.5f, 1f, 0.72f),
                wood = new Color(0.9f, 0.84f, 0.66f), woodDark = new Color(0.3f, 0.5f, 0.32f),
                metal = new Color(0.86f, 0.92f, 1f), grip = new Color(0.2f, 0.5f, 0.3f),
                limb = 1.24f, thick = 0.85f,
                damage = 0.8f, drawTime = 0.72f, speed = 1.3f, gravity = 0.6f, pierce = 1,
                pipDamage = 2, pipDraw = 5, pipSpeed = 5,
            },
            new HeroDef
            {
                id = HeroId.Dwarf, name = "Krasnolud", bow = "Ciężki łuk bojowy",
                lore = "Wolny naciąg, ogromne obrażenia, wysoki łuk lotu.",
                perk = "Grot <b>wybucha</b> przy trafieniu\ni rani gobliny obok.",
                unlock = "Pokonaj Wodza Ogrów (fala 5)", unlockWave = 5,
                color = new Color(1f, 0.52f, 0.25f), trail = new Color(1f, 0.55f, 0.22f),
                wood = new Color(0.42f, 0.26f, 0.16f), woodDark = new Color(0.2f, 0.13f, 0.09f),
                metal = new Color(0.95f, 0.56f, 0.28f), grip = new Color(0.62f, 0.14f, 0.1f),
                limb = 0.86f, thick = 1.4f,
                damage = 1.8f, drawTime = 1.45f, speed = 0.85f, gravity = 1.35f, blast = 1.3f,
                pipDamage = 5, pipDraw = 1, pipSpeed = 2,
            },
        };

        const string KeyHero = "wieza_hero", KeyBestWave = "wieza_best_wave";

        static HeroId current;
        static bool loaded;

        /// <summary>Wybor postaci sie zmienil (karty w menu przebudowuja sie).</summary>
        public static event System.Action Changed;

        public static HeroDef Get(HeroId id) => All[(int)id];

        public static HeroDef Current
        {
            get
            {
                Load();
                return All[(int)current];
            }
        }

        /// <summary>Rekord: najwiecej przetrwanych fal w jednej grze.</summary>
        public static int BestWave => PlayerPrefs.GetInt(KeyBestWave, 0);

        public static bool IsUnlocked(HeroDef h) => BestWave >= h.unlockWave;

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            int i = Mathf.Clamp(PlayerPrefs.GetInt(KeyHero, 0), 0, All.Length - 1);
            current = IsUnlocked(All[i]) ? (HeroId)i : HeroId.Hunter;
        }

        /// <param name="save">false = tylko na te sesje (testy)</param>
        public static bool Select(HeroId id, bool save = true)
        {
            var h = Get(id);
            if (!IsUnlocked(h)) return false;
            loaded = true;
            current = id;
            if (save)
            {
                PlayerPrefs.SetInt(KeyHero, (int)id);
                PlayerPrefs.Save();
            }
            ApplyToBows();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Wyglad luku wybranej postaci na wszystkich lukach w scenie (VR i PC).</summary>
        public static void ApplyToBows()
        {
            foreach (var b in Object.FindObjectsByType<Bow>(FindObjectsInactive.Include))
                b.ApplyHero(Current);
        }

        /// <summary>Po odpartej fali: zapisuje rekord i zwraca postacie, ktore wlasnie sie odblokowaly.</summary>
        public static List<HeroDef> RecordWave(int wavesCleared)
        {
            var fresh = new List<HeroDef>();
            int best = BestWave;
            if (wavesCleared <= best) return fresh;
            foreach (var h in All)
                if (h.unlockWave > best && h.unlockWave <= wavesCleared) fresh.Add(h);
            PlayerPrefs.SetInt(KeyBestWave, wavesCleared);
            PlayerPrefs.Save();
            if (fresh.Count > 0) Changed?.Invoke();
            return fresh;
        }

        /// <summary>Opis warunku odblokowania z postepem, np. "Przetrwaj 3 fale (masz 1)".</summary>
        public static string UnlockProgress(HeroDef h)
        {
            if (IsUnlocked(h)) return "";
            return h.unlock + "\nTwój rekord: " + BestWave + " / " + h.unlockWave;
        }
    }
}
