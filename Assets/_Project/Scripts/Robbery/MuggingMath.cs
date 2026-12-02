using UnityEngine;

namespace GTAChiraq
{
    /// <summary>Lo que hace alguien al que atracas (2026-12-01).</summary>
    public enum MugReaction
    {
        /// <summary>Levanta las manos y lo da todo.</summary>
        Comply,
        /// <summary>Sale corriendo.</summary>
        Flee,
        /// <summary>Se enfrenta (con el arma si la lleva, si no a puñetazos).</summary>
        Resist,
        /// <summary>Grita pidiendo ayuda: los suyos vienen y los vecinos llaman a la policía.</summary>
        CallHelp,
    }

    /// <summary>Números del atraco a personas (lógica pura, tests en <c>EconomyTests</c>).</summary>
    public static class MuggingMath
    {
        /// <summary>Distancia a la que se puede atracar (m).</summary>
        public const float Reach = 2.2f;
        /// <summary>Si te alejas más, el atracado se va.</summary>
        public const float LeaveDistance = 8f;
        /// <summary>Lo que aguanta con las manos arriba sin que le apunten ni le metan prisa (s).</summary>
        public const float PatienceSeconds = 4f;

        /// <summary>
        /// Probabilidades de cada reacción (entregar, huir, resistirse, pedir ayuda), que suman 1. Con pistola obedecen
        /// mucho más; el miedo del barrio y tu respeto ayudan; los pandilleros, y más los armados, se resisten.
        /// </summary>
        public static (float comply, float flee, float resist, float help) Odds(NpcRole role, bool victimArmed, bool gun, float fear, float respect, float bravery)
        {
            float comply, flee, resist, help;
            if (role == NpcRole.Gang)
            {
                comply = gun ? 0.35f : 0.1f;
                resist = (victimArmed ? 0.4f : 0.2f) + (gun ? 0f : 0.3f);
                flee = 0.15f;
                help = 0.15f;
            }
            else
            {
                comply = gun ? 0.72f : 0.25f;
                flee = gun ? 0.14f : 0.45f;
                resist = gun ? 0.04f : 0.1f;
                help = gun ? 0.1f : 0.2f;
            }
            comply += 0.25f * Mathf.Clamp01(fear) + 0.15f * Mathf.Clamp(respect, -1f, 1f);
            resist *= Mathf.Lerp(0.6f, 1.5f, Mathf.Clamp01(bravery));
            comply = Mathf.Max(0.02f, comply);
            float sum = comply + flee + resist + help;
            return (comply / sum, flee / sum, resist / sum, help / sum);
        }

        public static MugReaction React(NpcRole role, bool victimArmed, bool gun, float fear, float respect, float bravery, float roll)
        {
            var (c, f, r, _) = Odds(role, victimArmed, gun, fear, respect, bravery);
            if (roll < c) return MugReaction.Comply;
            if (roll < c + f) return MugReaction.Flee;
            if (roll < c + f + r) return MugReaction.Resist;
            return MugReaction.CallHelp;
        }

        /// <summary>Lo que lleva encima para darte: dinero y algo de valor (los pandilleros, género y a veces su arma).</summary>
        public static Stash Loot(NpcRole role, bool armed, string weaponId, int rounds, System.Random rng)
        {
            var s = new Stash(6);
            bool P(double p) => rng.NextDouble() < p;
            int R(int a, int b) => a + rng.Next(b - a + 1);
            if (role == NpcRole.Gang)
            {
                s.AddMoney(R(30, 160));
                if (P(0.45)) s.Items.Add(ItemCatalog.Weed, R(2, 8));
                if (P(0.25)) s.Items.Add(ItemCatalog.Pills, R(1, 5));
                if (P(0.35)) s.Items.Add(ItemCatalog.Phone, 1);
                if (P(0.2)) s.Items.Add(ItemCatalog.Jewelry, 1);
                if (armed && weaponId != null && P(0.6))
                {
                    s.Items.Add(weaponId, 1);
                    var def = ItemCatalog.Get(weaponId);
                    if (def?.AmmoId != null && rounds > 0) s.Items.Add(def.AmmoId, rounds);
                }
            }
            else
            {
                s.AddMoney(R(8, 70));
                if (P(0.45)) s.Items.Add(ItemCatalog.Phone, 1);
                if (P(0.15)) s.Items.Add(ItemCatalog.Watch, 1);
                if (P(0.1)) s.Items.Add(ItemCatalog.Jewelry, 1);
                if (P(0.08)) s.Items.Add(ItemCatalog.Sneakers, 1);
            }
            return s;
        }
    }
}
