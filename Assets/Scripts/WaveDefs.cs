using System.Collections.Generic;
using UnityEngine;

namespace WizardTower
{
    public enum EnemyKind
    {
        Goblin, Brute, Bomber, Boss, Runner, Shield, Shaman, Climber, Archer, BossShaman, BossTroll, BossKing
    }

    /// <summary>Plan jednej fali: kto idzie, w jakiej kolejnosci, czy jest boss.</summary>
    public class WavePlan
    {
        public int wave;
        /// <summary>Motyw fali ("Tarczownicy") albo imie bossa; pusty = mieszana fala.</summary>
        public string title = "";
        public bool hasBoss;
        public EnemyKind bossKind;
        /// <summary>Typ, ktory pojawia sie w tej fali po raz pierwszy (gra wyswietla podpowiedz).</summary>
        public EnemyKind? newKind;
        public readonly List<EnemyKind> queue = new List<EnemyKind>();
        public float interval, hpMul, speedMul;
    }

    /// <summary>
    /// 30 fal w 4 aktach. Bossowie na falach 8, 15, 22 i 30 - kazdy inny; po pierwszych trzech z ziemi
    /// wynurza sie nowa jaskinia (1 na starcie, 4 pod koniec). Nowe rodzaje goblinow dochodza stopniowo,
    /// a kazda fala ma swoj motyw, zeby nie byly do siebie podobne.
    /// </summary>
    public static class WaveDefs
    {
        public const int Total = 30;
        public static readonly int[] BossWaves = { 8, 15, 22, 30 };
        static readonly EnemyKind[] Bosses = { EnemyKind.Boss, EnemyKind.BossShaman, EnemyKind.BossTroll, EnemyKind.BossKing };

        static readonly EnemyKind[] Regular =
        {
            EnemyKind.Goblin, EnemyKind.Bomber, EnemyKind.Runner, EnemyKind.Brute,
            EnemyKind.Shield, EnemyKind.Shaman, EnemyKind.Climber, EnemyKind.Archer
        };

        // motyw fali (Goblin = mieszana zgraja)
        static readonly EnemyKind[] Theme =
        {
            EnemyKind.Goblin, EnemyKind.Bomber, EnemyKind.Runner, EnemyKind.Brute, EnemyKind.Goblin, EnemyKind.Shield, EnemyKind.Runner, EnemyKind.Goblin,
            EnemyKind.Goblin, EnemyKind.Shaman, EnemyKind.Shield, EnemyKind.Climber, EnemyKind.Bomber, EnemyKind.Brute, EnemyKind.Goblin,
            EnemyKind.Goblin, EnemyKind.Archer, EnemyKind.Runner, EnemyKind.Climber, EnemyKind.Shield, EnemyKind.Shaman, EnemyKind.Goblin,
            EnemyKind.Goblin, EnemyKind.Archer, EnemyKind.Bomber, EnemyKind.Brute, EnemyKind.Climber, EnemyKind.Shield, EnemyKind.Goblin, EnemyKind.Goblin,
        };

        public static bool IsBoss(EnemyKind k) => k == EnemyKind.Boss || k == EnemyKind.BossShaman || k == EnemyKind.BossTroll || k == EnemyKind.BossKing;

        /// <summary>Pierwsza fala, w ktorej dany rodzaj sie pojawia.</summary>
        public static int FirstWave(EnemyKind k) => k switch
        {
            EnemyKind.Goblin => 1, EnemyKind.Bomber => 2, EnemyKind.Runner => 3, EnemyKind.Brute => 4,
            EnemyKind.Shield => 6, EnemyKind.Shaman => 10, EnemyKind.Climber => 12, EnemyKind.Archer => 17,
            _ => 99
        };

        static float Cost(EnemyKind k) => k switch
        {
            EnemyKind.Runner => 0.8f, EnemyKind.Bomber => 1.6f, EnemyKind.Shield => 2f, EnemyKind.Brute => 3f,
            EnemyKind.Shaman => 3.5f, EnemyKind.Climber => 2.2f, EnemyKind.Archer => 2.4f, _ => 1f
        };

        static float Weight(EnemyKind k) => k switch
        {
            EnemyKind.Goblin => 3f, EnemyKind.Runner => 1.4f, EnemyKind.Bomber => 1f, EnemyKind.Brute => 0.8f,
            EnemyKind.Shield => 1f, EnemyKind.Shaman => 0.4f, EnemyKind.Climber => 0.6f, EnemyKind.Archer => 0.6f, _ => 0f
        };

        static int MaxCount(EnemyKind k, int wave) => k switch
        {
            EnemyKind.Shaman => Mathf.Min(4, 1 + wave / 9),
            EnemyKind.Climber => 2 + wave / 6,
            EnemyKind.Archer => 2 + wave / 6,
            EnemyKind.Brute => 1 + wave / 3,
            EnemyKind.Bomber => 2 + wave / 3,
            EnemyKind.Shield => 2 + wave / 2,
            _ => 99
        };

        public static string Name(EnemyKind k) => k switch
        {
            EnemyKind.Goblin => "Goblin", EnemyKind.Brute => "Brutal", EnemyKind.Bomber => "Bombowiec",
            EnemyKind.Boss => "Wódz Ogrów", EnemyKind.Runner => "Zwiadowca", EnemyKind.Shield => "Tarczownik",
            EnemyKind.Shaman => "Szaman", EnemyKind.Climber => "Wspinacz", EnemyKind.Archer => "Łucznik",
            EnemyKind.BossShaman => "Arcyszaman", EnemyKind.BossTroll => "Kamienny Troll", EnemyKind.BossKing => "Król Goblinów",
            _ => k.ToString()
        };

        static string Plural(EnemyKind k) => k switch
        {
            EnemyKind.Brute => "Brutale", EnemyKind.Bomber => "Bombowce", EnemyKind.Runner => "Zwiadowcy",
            EnemyKind.Shield => "Tarczownicy", EnemyKind.Shaman => "Szamani", EnemyKind.Climber => "Wspinacze",
            EnemyKind.Archer => "Łucznicy", _ => "Gobliny"
        };

        /// <summary>Podpowiedz przy pierwszym spotkaniu.</summary>
        public static string Tip(EnemyKind k) => k switch
        {
            EnemyKind.Bomber => "Biegnie pod mur i wybucha - zestrzel go wcześniej.",
            EnemyKind.Runner => "Szybki i zwinny - biegnie zygzakiem.",
            EnemyKind.Brute => "Duży i wytrzymały, rzuca ciężkimi kamieniami.",
            EnemyKind.Shield => "Tarcza zatrzymuje strzały - celuj w głowę.",
            EnemyKind.Shaman => "Stoi z tyłu i leczy gobliny wokół siebie.",
            EnemyKind.Climber => "Wchodzi po drabinie na wieżę - zdejmij go z muru!",
            EnemyKind.Archer => "Strzela płonącymi strzałami z daleka.",
            EnemyKind.Boss => "Ogromny i wytrzymały - rzuca głazami.",
            EnemyKind.BossShaman => "Teleportuje się i wzywa zwiadowców.",
            EnemyKind.BossTroll => "Kamienna skóra - naprawdę boli tylko strzał w głowę.",
            EnemyKind.BossKing => "Ostatni boss! Gdy straci 1/3 życia, osłania się tarczą i wzywa posiłki.",
            _ => ""
        };

        public static WavePlan Make(int wave)
        {
            wave = Mathf.Clamp(wave, 1, Total);
            var plan = new WavePlan { wave = wave };
            int bi = System.Array.IndexOf(BossWaves, wave);
            plan.hasBoss = bi >= 0;
            if (plan.hasBoss) plan.bossKind = Bosses[bi];
            var theme = Theme[wave - 1];

            plan.hpMul = 1f + 0.075f * (wave - 1);
            plan.speedMul = 1f + Mathf.Min(0.45f, 0.022f * (wave - 1));
            plan.interval = Mathf.Max(0.35f, 1.9f - wave * 0.05f);

            var avail = new List<EnemyKind>();
            foreach (var k in Regular)
                if (FirstWave(k) <= wave)
                {
                    avail.Add(k);
                    if (FirstWave(k) == wave && k != EnemyKind.Goblin) plan.newKind = k;
                }
            if (plan.newKind.HasValue && !plan.hasBoss) theme = plan.newKind.Value;

            float budget = 6f + wave * 3.1f;
            if (plan.hasBoss) budget *= 0.55f;
            var counts = new Dictionary<EnemyKind, int>();
            foreach (var k in avail) counts[k] = 0;
            var picked = new List<EnemyKind>();

            bool Add(EnemyKind k)
            {
                if (counts[k] >= MaxCount(k, wave) || picked.Count >= 46) return false;
                counts[k]++;
                picked.Add(k);
                budget -= Cost(k);
                return true;
            }

            // motyw: ok. 45% budzetu na jeden rodzaj
            if (theme != EnemyKind.Goblin && counts.ContainsKey(theme))
            {
                float target = budget * 0.55f;
                while (budget > target && Add(theme)) { }
            }
            // reszta: losowo z wagami
            int guard = 0;
            while (budget > 0.5f && guard++ < 400)
            {
                float sum = 0f;
                foreach (var k in avail) if (counts[k] < MaxCount(k, wave)) sum += Weight(k);
                if (sum <= 0f) break;
                float r = Random.value * sum;
                var pick = avail[0];
                foreach (var k in avail)
                {
                    if (counts[k] >= MaxCount(k, wave)) continue;
                    r -= Weight(k);
                    if (r <= 0f) { pick = k; break; }
                }
                if (!Add(pick)) break;
            }

            // kolejnosc: na poczatek zwykle gobliny i zwiadowcy, reszta przemieszana
            for (int i = picked.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (picked[i], picked[j]) = (picked[j], picked[i]);
            }
            for (int front = 0, i = 0; front < 3 && i < picked.Count; i++)
                if (picked[i] == EnemyKind.Goblin || picked[i] == EnemyKind.Runner)
                {
                    (picked[front], picked[i]) = (picked[i], picked[front]);
                    front++;
                }
            plan.queue.AddRange(picked);

            plan.title = plan.hasBoss ? Name(plan.bossKind)
                : theme != EnemyKind.Goblin ? Plural(theme)
                : wave >= Total - 1 ? "Wielka horda" : "";
            return plan;
        }
    }
}
