using System.Collections.Generic;
using UnityEngine;

namespace WizardTower
{
    public enum UpgradeType
    {
        Damage, Radius, ChargeSpeed, Pierce, Headshot, Walls, Multishot, Chain, Burn, Frost, Meteor, Crit, Leech, Spirit
    }

    public class UpgradeDef
    {
        public UpgradeType type;
        public string name;
        public int max;
        public Color color;
        public System.Func<int, string> desc;   // opis poziomu, ktory dostaniesz
        public float weight = 1f;
        /// <summary>Cena pierwszego poziomu w sklepie (kazdy kolejny drozej).</summary>
        public int cost = 40;
    }

    /// <summary>Miejsce w sklepie miedzy falami: ulepszenie z cena, po kupieniu "sprzedane".</summary>
    public class ShopSlot
    {
        public UpgradeDef def;
        public int price;
        public bool sold;
    }

    /// <summary>
    /// Ulepszenia kupowane za monety w sklepie po kazdej fali. Trzyma poziomy i liczy z nich statystyki.
    /// </summary>
    public class Upgrades
    {
        public static readonly UpgradeDef[] All =
        {
            new UpgradeDef { type = UpgradeType.Damage, name = "Ostre Groty", max = 8, color = new Color(1f, 0.45f, 0.15f),
                desc = l => "Strzały zadają <b>+30%</b> obrażeń.\nRazem: +" + l * 30 + "%" },
            new UpgradeDef { type = UpgradeType.Radius, name = "Wybuchowe Groty", max = 3, color = new Color(1f, 0.7f, 0.2f),
                desc = l => "Strzały <b>wybuchają</b> przy trafieniu.\nPromień: " + BlastFor(l).ToString("0.0") + " m" },
            new UpgradeDef { type = UpgradeType.ChargeSpeed, name = "Szybki Naciąg", max = 3, color = new Color(1f, 0.9f, 0.35f),
                desc = l => "Naciągasz łuk <b>o 25% szybciej</b>,\nstrzały lecą szybciej." },
            new UpgradeDef { type = UpgradeType.Pierce, name = "Przebicie", max = 3, color = new Color(0.85f, 0.85f, 0.95f), weight = 1.2f,
                desc = l => "Strzała <b>przebija</b> " + l + (l == 1 ? " goblina" : " gobliny") + "\ni leci dalej." },
            new UpgradeDef { type = UpgradeType.Headshot, name = "Sokole Oko", max = 3, color = new Color(0.95f, 0.3f, 0.3f),
                desc = l => "Trafienie <b>w głowę</b> zadaje\nx" + HeadFor(l).ToString("0.##") + " obrażeń (zwykle x2)." },
            new UpgradeDef { type = UpgradeType.Walls, name = "Kamienne Mury", max = 6, color = new Color(0.75f, 0.72f, 0.65f), cost = 35,
                desc = l => "<b>Wzmacnia mury</b> wieży\ni naprawia uszkodzenia." },
            new UpgradeDef { type = UpgradeType.Multishot, name = "Salwa", max = 2, color = new Color(1f, 0.35f, 0.25f), weight = 1.3f, cost = 60,
                desc = l => "Wypuszczasz <b>" + (1 + 2 * l) + (l == 1 ? " strzały" : " strzał") + "</b> naraz\nciasnym wachlarzem (boczne słabsze)." },
            new UpgradeDef { type = UpgradeType.Chain, name = "Łańcuch Piorunów", max = 3, color = new Color(0.55f, 0.85f, 1f), weight = 1.3f, cost = 50,
                desc = l => "Trafienie przeskakuje piorunem\nna <b>" + (l + 1) + "</b> kolejne gobliny." },
            new UpgradeDef { type = UpgradeType.Burn, name = "Ogniste Strzały", max = 3, color = new Color(1f, 0.25f, 0.1f), weight = 1.2f,
                desc = l => "Trafione gobliny <b>płoną</b> przez 3 s\n(" + BurnDpsFor(l).ToString("0.0") + " obrażeń/s)." },
            new UpgradeDef { type = UpgradeType.Frost, name = "Lodowe Strzały", max = 3, color = new Color(0.6f, 0.9f, 1f), weight = 1.1f,
                desc = l => "Trafienie <b>spowalnia</b> gobliny\no " + Mathf.RoundToInt(FrostFor(l) * 100f) + "% na 3 s." },
            new UpgradeDef { type = UpgradeType.Meteor, name = "Katapulta", max = 3, color = new Color(1f, 0.55f, 0.1f), weight = 1.2f, cost = 50,
                desc = l => "Co <b>" + MeteorFor(l) + " s</b> płonący głaz\nspada na gobliny." },
            new UpgradeDef { type = UpgradeType.Crit, name = "Szczęśliwy Strzał", max = 4, color = new Color(1f, 0.85f, 0.3f),
                desc = l => "<b>" + l * 12 + "%</b> szans na trafienie\nkrytyczne (x2,5 obrażeń)." },
            new UpgradeDef { type = UpgradeType.Leech, name = "Wampiryzm", max = 3, color = new Color(0.9f, 0.15f, 0.3f), cost = 35,
                desc = l => "Każdy pokonany goblin\n<b>naprawia</b> trochę wieżę." },
            new UpgradeDef { type = UpgradeType.Spirit, name = "Ognisty Duch", max = 3, color = new Color(1f, 0.5f, 0.2f), weight = 1.2f, cost = 55,
                desc = l => l == 1 ? "Duch ognia krąży nad wieżą\ni <b>sam strzela</b> w gobliny." : "Duch strzela <b>częściej</b>\n(co " + SpiritFor(l).ToString("0.0") + " s)." },
        };

        public static UpgradeDef Def(UpgradeType t)
        {
            foreach (var d in All) if (d.type == t) return d;
            return null;
        }

        /// <summary>Cena w sklepie: pierwszy poziom = cost, kazdy kolejny o ~55% drozej (zaokraglone do 5).
        /// Wszystkiego nie da sie kupic - trzeba wybierac, a monety przydaja sie do ostatniej fali.</summary>
        public static int Price(UpgradeDef d, int haveLevel) => Mathf.RoundToInt(d.cost * Mathf.Pow(1.55f, haveLevel) / 5f) * 5;

        readonly int[] levels = new int[System.Enum.GetValues(typeof(UpgradeType)).Length];

        /// <summary>Rosnie przy kazdej zmianie - HUD wie, kiedy przebudowac ikonki.</summary>
        public int Version { get; private set; }

        public int Level(UpgradeType t) => levels[(int)t];
        public int Total { get { int s = 0; foreach (var l in levels) s += l; return s; } }

        public void Reset()
        {
            for (int i = 0; i < levels.Length; i++) levels[i] = 0;
            Version++;
        }

        public void Add(UpgradeType t)
        {
            var d = Def(t);
            if (levels[(int)t] < d.max) levels[(int)t]++;
            Version++;
        }

        public List<UpgradeDef> Owned()
        {
            var list = new List<UpgradeDef>();
            foreach (var d in All) if (Level(d.type) > 0) list.Add(d);
            return list;
        }

        /// <summary>Losuje n roznych ulepszen, ktore nie sa jeszcze na maksymalnym poziomie.</summary>
        public List<UpgradeDef> Roll(int n)
        {
            var pool = new List<UpgradeDef>();
            foreach (var d in All) if (Level(d.type) < d.max) pool.Add(d);
            var pick = new List<UpgradeDef>();
            while (pick.Count < n && pool.Count > 0)
            {
                float sum = 0f;
                foreach (var d in pool) sum += d.weight;
                float r = Random.value * sum;
                int idx = 0;
                for (; idx < pool.Count - 1; idx++)
                {
                    r -= pool[idx].weight;
                    if (r <= 0f) break;
                }
                pick.Add(pool[idx]);
                pool.RemoveAt(idx);
            }
            return pick;
        }

        // ---------------------------------------------------------------- statystyki
        public float DamageMul => 1f + 0.3f * Level(UpgradeType.Damage);
        public float RadiusMul => 1f + 0.2f * Level(UpgradeType.Radius);
        public float ChargeTimeMul => Mathf.Pow(0.75f, Level(UpgradeType.ChargeSpeed));
        public int Pierce => Level(UpgradeType.Pierce);
        public float HeadshotMul => HeadFor(Level(UpgradeType.Headshot));
        public float BlastRadius => BlastFor(Level(UpgradeType.Radius));
        public float ExtraHp => 25f * Level(UpgradeType.Walls);
        public int Shots => 1 + 2 * Level(UpgradeType.Multishot);
        public int ChainTargets => Level(UpgradeType.Chain) == 0 ? 0 : Level(UpgradeType.Chain) + 1;
        public float BurnDps => BurnDpsFor(Level(UpgradeType.Burn));
        public float FrostSlow => FrostFor(Level(UpgradeType.Frost));
        public float MeteorInterval => MeteorFor(Level(UpgradeType.Meteor));
        public float CritChance => 0.12f * Level(UpgradeType.Crit);
        public float LeechHp => Level(UpgradeType.Leech);
        public float SpiritInterval => SpiritFor(Level(UpgradeType.Spirit));

        static float HeadFor(int l) => 2f + 0.75f * l;
        static float BlastFor(int l) => l == 0 ? 0f : 1.6f + 0.6f * (l - 1);
        static float BurnDpsFor(int l) => l == 0 ? 0f : 0.6f + 0.4f * (l - 1);
        static float FrostFor(int l) => l == 0 ? 0f : 0.35f + 0.15f * (l - 1);
        static int MeteorFor(int l) => l == 0 ? 0 : l == 1 ? 14 : l == 2 ? 10 : 7;
        static float SpiritFor(int l) => l == 0 ? 0f : l == 1 ? 2.2f : l == 2 ? 1.6f : 1.1f;
    }
}
